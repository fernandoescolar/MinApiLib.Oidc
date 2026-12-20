// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Server.Core.Keys;

/// <summary>
/// Creates, rotates and retires signing keys. A key is published as soon as it exists, signs tokens once it is
/// older than <see cref="KeyManagementOptions.PropagationTime"/>, retires after
/// <see cref="KeyManagementOptions.RotationInterval"/> and is removed after <see cref="KeyManagementOptions.RetentionDuration"/>.
/// </summary>
[RegisterInIServiceCollection(typeof(ISigningKeyManager), ServiceLifetime.Singleton)]
internal sealed class AutomaticKeyManager : ISigningKeyManager, IDisposable
{
    private const string ProtectorPurpose = "MinApiLib.Oidc.Server.KeyManagement";

    private readonly KeyManagementOptions _options;
    private readonly ISigningKeyStore _store;
    private readonly IDataProtector _protector;
    private readonly TimeProvider _clock;
    private readonly ILogger _logger;
    private readonly SemaphoreSlim _lock = new(1, 1);

    private List<LoadedKey>? _cache;
    private DateTimeOffset _cacheExpiration;

    private sealed record LoadedKey(SerializedKey Stored, AsymmetricSecurityKey Key);

    public AutomaticKeyManager(OidcServerOptions options, ISigningKeyStore store, IDataProtectionProvider dataProtectionProvider, TimeProvider clock, ILogger<AutomaticKeyManager> logger)
    {
        _options = options.KeyManagement;
        _store = store;
        _protector = dataProtectionProvider.CreateProtector(ProtectorPurpose);
        _clock = clock;
        _logger = logger;
    }

    public bool IsEnabled => _options.Enabled;

    /// <summary>
    /// The credential that currently signs for each configured algorithm, in configuration order.
    /// </summary>
    public async Task<IReadOnlyList<SigningCredentials>> GetSigningCredentialsAsync()
    {
        if (!IsEnabled)
        {
            return [];
        }

        var keys = await GetKeysAsync();
        var now = _clock.GetUtcNow().UtcDateTime;
        var credentials = new List<SigningCredentials>();

        foreach (var algorithm in _options.SigningAlgorithms)
        {
            var active = SelectActiveKey(keys.Where(k => k.Stored.Algorithm == algorithm), now);
            if (active != null)
            {
                credentials.Add(new SigningCredentials(active.Key, algorithm));
            }
        }

        return credentials;
    }

    /// <summary>
    /// Every key that is announced, active or retired but still retained.
    /// </summary>
    public async Task<IReadOnlyList<SecurityKeyInfo>> GetValidationKeysAsync()
    {
        if (!IsEnabled)
        {
            return [];
        }

        var keys = await GetKeysAsync();
        return keys.Select(k => new SecurityKeyInfo { Key = k.Key, SigningAlgorithm = k.Stored.Algorithm }).ToList();
    }

    public async Task<IReadOnlyList<ManagedSigningKey>> GetManagedKeysAsync()
    {
        if (!IsEnabled)
        {
            return [];
        }

        var keys = await GetKeysAsync();
        var now = _clock.GetUtcNow().UtcDateTime;
        var managed = new List<ManagedSigningKey>();
        foreach (var group in keys.GroupBy(k => k.Stored.Algorithm))
        {
            // The keys of an algorithm that is no longer configured do not sign.
            var active = _options.SigningAlgorithms.Contains(group.Key) ? SelectActiveKey(group, now) : null;
            // Several, when instances that started at once created one each: the first one that is ready takes over.
            var next = active == null ? [] : group.Where(k => k.Stored.Retired == null && k.Stored.Created > active.Stored.Created).ToList();
            DateTime? handover = next.Count == 0 ? null : Earliest(next.Min(k => k.Stored.Created) + _options.PropagationTime, SigningEnd(active!.Stored));

            foreach (var key in group)
            {
                var end = SigningEnd(key.Stored);
                managed.Add(new ManagedSigningKey(
                    key.Stored.Id,
                    group.Key,
                    key == active ? SigningKeyState.Signing : next.Contains(key) ? SigningKeyState.Next : SigningKeyState.Retired,
                    next.Contains(key) ? handover : null,
                    key == active && handover != null ? handover.Value : end,
                    end + _options.RetentionDuration));
            }
        }

        return managed;
    }

    public async Task RotateAsync(string algorithm)
    {
        if (!IsEnabled || !_options.SigningAlgorithms.Contains(algorithm))
        {
            throw new ArgumentException($"The server does not create keys for {algorithm}.", nameof(algorithm));
        }

        await _lock.WaitAsync();
        try
        {
            var now = _clock.GetUtcNow();
            var keys = await LoadAndMaintainAsync(now.UtcDateTime);
            var current = keys.Where(k => k.Stored.Algorithm == algorithm && k.Stored.Retired == null).OrderByDescending(k => k.Stored.Created).ToList();
            var active = SelectActiveKey(keys.Where(k => k.Stored.Algorithm == algorithm), now.UtcDateTime);

            // The next key takes over when there is one: it is already published.
            var successor = current.FirstOrDefault();
            if (successor == null || successor == active)
            {
                successor = await CreateKeyAsync(algorithm, now.UtcDateTime);
                keys.Add(successor);
            }

            // The other instances read the keys again before that: they publish the new one before it signs.
            var handover = (now + _options.KeyCacheDuration).UtcDateTime;
            foreach (var key in current.Where(k => k != successor))
            {
                key.Stored.Retired = handover;
                await _store.StoreKeyAsync(key.Stored);
            }

            _logger.RotatedSigningKeys(algorithm, successor.Stored.Id, handover);
            SetCache(keys, now);
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<bool> RevokeAsync(string id)
    {
        ArgumentException.ThrowIfNullOrEmpty(id);
        if (!IsEnabled)
        {
            return false;
        }

        await _lock.WaitAsync();
        try
        {
            // In the store, and not in the keys loaded: one that this instance cannot read is revoked too.
            if (!(await _store.LoadKeysAsync()).Any(k => k.Id == id))
            {
                return false;
            }

            await _store.DeleteKeyAsync(id);
            _logger.RevokedSigningKey(id);

            var now = _clock.GetUtcNow();
            SetCache(null, now);
            SetCache(await LoadAndMaintainAsync(now.UtcDateTime), now);
            return true;
        }
        finally
        {
            _lock.Release();
        }
    }

    private void SetCache(List<LoadedKey>? keys, DateTimeOffset now)
    {
        _cache = keys;
        _cacheExpiration = now + _options.KeyCacheDuration;
    }

    private LoadedKey? SelectActiveKey(IEnumerable<LoadedKey> keys, DateTime now)
    {
        var current = keys.Where(k => now < SigningEnd(k.Stored)).OrderByDescending(k => k.Stored.Created).ToList();

        // Prefer the newest key that has been published long enough; at first start there is only an unpropagated one.
        return current.FirstOrDefault(k => Age(k, now) >= _options.PropagationTime) ?? current.LastOrDefault();
    }

    private DateTime SigningEnd(SerializedKey key)
    {
        var end = key.Created + _options.RotationInterval;
        return key.Retired is { } retired ? Earliest(retired, end) : end;
    }

    private bool IsExpired(SerializedKey key, DateTime now) => now >= SigningEnd(key) + _options.RetentionDuration;

    private static DateTime Earliest(DateTime a, DateTime b) => a < b ? a : b;

    private static TimeSpan Age(LoadedKey key, DateTime now) => now - key.Stored.Created;

    private async Task<List<LoadedKey>> GetKeysAsync()
    {
        var now = _clock.GetUtcNow();
        var cache = _cache;
        if (cache != null && now < _cacheExpiration && !NeedsMaintenance(cache, now.UtcDateTime))
        {
            return cache;
        }

        await _lock.WaitAsync();
        try
        {
            now = _clock.GetUtcNow();
            if (_cache != null && now < _cacheExpiration && !NeedsMaintenance(_cache, now.UtcDateTime))
            {
                return _cache;
            }

            var keys = await LoadAndMaintainAsync(now.UtcDateTime);
            SetCache(keys, now);
            return keys;
        }
        finally
        {
            _lock.Release();
        }
    }

    // A cached set needs maintenance when a key has expired or an algorithm needs its next key.
    private bool NeedsMaintenance(List<LoadedKey> keys, DateTime now)
        => keys.Any(k => IsExpired(k.Stored, now)) ||
           _options.SigningAlgorithms.Any(algorithm => NeedsNewKey(keys.Where(k => k.Stored.Algorithm == algorithm), now));

    private bool NeedsNewKey(IEnumerable<LoadedKey> keys, DateTime now)
    {
        var newest = keys.Where(k => k.Stored.Retired == null).OrderByDescending(k => k.Stored.Created).FirstOrDefault();
        return newest == null || Age(newest, now) >= _options.RotationInterval - _options.PropagationTime;
    }

    private async Task<List<LoadedKey>> LoadAndMaintainAsync(DateTime now)
    {
        var keys = new List<LoadedKey>();
        foreach (var stored in await _store.LoadKeysAsync())
        {
            if (IsExpired(stored, now))
            {
                if (_options.DeleteRetiredKeys)
                {
                    _logger.DeletingRetiredSigningKey(stored.Id);
                    await _store.DeleteKeyAsync(stored.Id);
                }

                continue;
            }

            var key = TryLoad(stored);
            if (key != null)
            {
                keys.Add(new LoadedKey(stored, key));
            }
        }

        foreach (var algorithm in _options.SigningAlgorithms)
        {
            if (NeedsNewKey(keys.Where(k => k.Stored.Algorithm == algorithm), now))
            {
                keys.Add(await CreateKeyAsync(algorithm, now));
            }
        }

        return keys;
    }

    private async Task<LoadedKey> CreateKeyAsync(string algorithm, DateTime now)
    {
        var id = CryptoRandom.CreateUniqueId(16, CryptoRandom.OutputFormat.Hex);
        byte[] privateKey;
        AsymmetricSecurityKey key;

        if (CryptoHelper.IsPostQuantum(algorithm))
        {
            var mldsa = MLDsa.GenerateKey(CryptoHelper.GetMLDsaAlgorithm(algorithm));
            privateKey = mldsa.ExportMLDsaPrivateSeed();
            key = new MlDsaSecurityKey(mldsa) { KeyId = id };
        }
        else if (algorithm.StartsWith("ES", StringComparison.Ordinal))
        {
            var ecdsa = ECDsa.Create(algorithm switch
            {
                SecurityAlgorithms.EcdsaSha384 => ECCurve.NamedCurves.nistP384,
                SecurityAlgorithms.EcdsaSha512 => ECCurve.NamedCurves.nistP521,
                _ => ECCurve.NamedCurves.nistP256
            });
            privateKey = ecdsa.ExportPkcs8PrivateKey();
            key = new ECDsaSecurityKey(ecdsa) { KeyId = id };
        }
        else
        {
            var rsa = RSA.Create(2048);
            privateKey = rsa.ExportPkcs8PrivateKey();
            key = new RsaSecurityKey(rsa) { KeyId = id };
        }

        var data = Convert.ToBase64String(privateKey);
        var stored = new SerializedKey
        {
            Id = id,
            Created = now,
            Algorithm = algorithm,
            Data = _options.DataProtectKeys ? _protector.Protect(data) : data,
            DataProtected = _options.DataProtectKeys
        };

        await _store.StoreKeyAsync(stored);
        _logger.CreatedSigningKey(id, algorithm);

        return new LoadedKey(stored, key);
    }

    private AsymmetricSecurityKey? TryLoad(SerializedKey stored)
    {
        try
        {
            var data = stored.DataProtected ? _protector.Unprotect(stored.Data) : stored.Data;
            var privateKey = Convert.FromBase64String(data);

            if (CryptoHelper.IsPostQuantum(stored.Algorithm))
            {
                // The seed of FIPS 204; the other keys are in PKCS#8.
                return new MlDsaSecurityKey(MLDsa.ImportMLDsaPrivateSeed(CryptoHelper.GetMLDsaAlgorithm(stored.Algorithm), privateKey)) { KeyId = stored.Id };
            }

            if (stored.Algorithm.StartsWith("ES", StringComparison.Ordinal))
            {
                var ecdsa = ECDsa.Create();
                ecdsa.ImportPkcs8PrivateKey(privateKey, out _);
                return new ECDsaSecurityKey(ecdsa) { KeyId = stored.Id };
            }

            var rsa = RSA.Create();
            rsa.ImportPkcs8PrivateKey(privateKey, out _);
            return new RsaSecurityKey(rsa) { KeyId = stored.Id };
        }
        catch (Exception ex) when (ex is CryptographicException or FormatException or PlatformNotSupportedException)
        {
            // Typically a key protected by another data protection key ring: the instances do not share one. Or an ML-DSA
            // key of an instance on a platform that has it.
            _logger.SigningKeyLoadFailed(ex, stored.Id);
            return null;
        }
    }

    public void Dispose() => _lock.Dispose();
}
