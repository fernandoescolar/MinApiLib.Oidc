// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Server.Features.Tokens.Grants;

/// <summary>
/// Reads the keys from <see cref="TrustedIssuer.JsonWebKeySet"/> or from <see cref="TrustedIssuer.JwksUri"/>, over HTTPS
/// and without following redirects. Published keys are cached; a refresh is limited to one every
/// <see cref="MinimumRefreshInterval"/>, so assertions with made-up keys cannot make the server flood the issuer.
/// </summary>
[RegisterInIServiceCollection(typeof(ITrustedIssuerKeyService), ServiceLifetime.Singleton)]
public class DefaultTrustedIssuerKeyService : ITrustedIssuerKeyService
{
    private static readonly TimeSpan CacheDuration = TimeSpan.FromHours(1);
    private static readonly TimeSpan MinimumRefreshInterval = TimeSpan.FromMinutes(1);

    private readonly ConcurrentDictionary<string, Entry> _cache = new(StringComparer.Ordinal);
    private readonly IHttpClientFactory _http;
    private readonly OidcServerOptions _options;
    private readonly TimeProvider _clock;

    /// <summary>
    /// Initializes a new instance of the <see cref="DefaultTrustedIssuerKeyService"/> class.
    /// </summary>
    public DefaultTrustedIssuerKeyService(IHttpClientFactory http, OidcServerOptions options, TimeProvider clock)
    {
        _http = http;
        _options = options;
        _clock = clock;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyCollection<SecurityKey>> GetKeysAsync(TrustedIssuer issuer, bool refresh = false, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(issuer);

        if (issuer.JsonWebKeySet.IsPresent())
        {
            return ReadKeys(issuer.JsonWebKeySet);
        }

        if (!Uri.TryCreate(issuer.JwksUri, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps)
        {
            throw new InvalidOperationException($"Trusted issuer '{issuer.Issuer}' has neither keys nor an HTTPS jwks_uri.");
        }

        var now = _clock.GetUtcNow();
        if (_cache.TryGetValue(uri.AbsoluteUri, out var entry) && now - entry.ReadAt < (refresh ? MinimumRefreshInterval : CacheDuration))
        {
            return entry.Keys;
        }

        var keys = ReadKeys(await DownloadAsync(uri, cancellationToken));
        _cache[uri.AbsoluteUri] = new Entry(keys, now);
        return keys;
    }

    private async Task<string> DownloadAsync(Uri uri, CancellationToken cancellationToken)
    {
        using var client = _http.CreateClient(OidcServerConstants.HttpClients.TrustedIssuerKeysHttpClient);
        using var response = await client.GetAsync(uri, cancellationToken);
        response.EnsureSuccessStatusCode();
        if (response.Content.Headers.ContentLength > _options.InputLengthRestrictions.Jwt)
        {
            throw new InvalidOperationException($"The key set at '{uri}' is too long.");
        }

        return await response.Content.ReadAsStringAsync(cancellationToken);
    }

    // Signing keys only, and never symmetric ones: whoever can read the key set could sign with them.
    private static List<SecurityKey> ReadKeys(string json)
        => new Microsoft.IdentityModel.Tokens.JsonWebKeySet(json).Keys
            .Where(k => k.Kty != JsonWebAlgorithmsKeyTypes.Octet && (string.IsNullOrEmpty(k.Use) || k.Use == JsonWebKeyUseNames.Sig))
            .Cast<SecurityKey>()
            .ToList();

    private sealed record Entry(IReadOnlyCollection<SecurityKey> Keys, DateTimeOffset ReadAt);
}
