// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Server.IntegrationTests.Features.Discovery;

public sealed class SigningKeyRotationTests : IDisposable
{
    private sealed class MutableClock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = DateTimeOffset.UtcNow;

        public override DateTimeOffset GetUtcNow() => Now;
    }

    private const string RS256 = SecurityAlgorithms.RsaSha256;

    private readonly MutableClock _clock = new();
    private readonly InMemorySigningKeyStore _store = new();
    private readonly List<OidcServerPipeline> _pipelines = [];
    private readonly ISigningKeyManager _keys;

    public SigningKeyRotationTests() => _keys = NewInstance();

    public void Dispose() => _pipelines.ForEach(p => p.Dispose());

    /// <summary>A server that shares the store and the time with the others.</summary>
    private ISigningKeyManager NewInstance()
    {
        var pipeline = new OidcServerPipeline();
        _pipelines.Add(pipeline);
        pipeline.OnPostConfigureServices += services => services.AddSingleton<ISigningKeyStore>(_store).AddSingleton<TimeProvider>(_clock);
        pipeline.Initialize();
        pipeline.Options.KeyManagement.Enabled = true;
        pipeline.Options.KeyManagement.DataProtectKeys = false;
        return pipeline.Server.Services.GetRequiredService<ISigningKeyManager>();
    }

    private static async Task<string> SignerAsync(ISigningKeyManager keys) => Assert.Single(await keys.GetSigningCredentialsAsync()).Key.KeyId;

    private static async Task<List<string>> PublishedAsync(ISigningKeyManager keys) => (await keys.GetValidationKeysAsync()).Select(k => k.Key.KeyId).ToList();

    private async Task<ManagedSigningKey> ManagedAsync(string id) => Assert.Single(await _keys.GetManagedKeysAsync(), k => k.Id == id);

    [Fact]
    public async Task A_key_is_replaced_on_its_own_when_its_time_comes()
    {
        var start = _clock.Now.UtcDateTime;
        var first = await SignerAsync(_keys);
        Assert.Equal(new ManagedSigningKey(first, RS256, SigningKeyState.Signing, null, start.AddDays(90), start.AddDays(104)), await ManagedAsync(first));

        _clock.Now = _clock.Now.AddDays(76);
        Assert.Equal(first, await SignerAsync(_keys));
        var next = Assert.Single(await PublishedAsync(_keys), k => k != first);
        Assert.Equal(new ManagedSigningKey(next, RS256, SigningKeyState.Next, start.AddDays(90), start.AddDays(166), start.AddDays(180)), await ManagedAsync(next));

        _clock.Now = _clock.Now.AddDays(14);
        Assert.Equal(next, await SignerAsync(_keys));
        Assert.Equal(SigningKeyState.Retired, (await ManagedAsync(first)).State);

        _clock.Now = _clock.Now.AddDays(14);
        Assert.Equal([next], await PublishedAsync(_keys));
        Assert.Single(await _store.LoadKeysAsync());
    }

    [Fact]
    public async Task A_rotated_key_stops_signing_when_every_instance_publishes_the_new_one()
    {
        var other = NewInstance();
        var old = await SignerAsync(_keys);
        Assert.Equal(old, await SignerAsync(other));
        _clock.Now = _clock.Now.AddMinutes(10);

        await _keys.RotateAsync(RS256);

        // The other instance has not read the new key yet, so nobody signs with it.
        var successor = Assert.Single(await PublishedAsync(_keys), k => k != old);
        Assert.Equal(old, await SignerAsync(_keys));
        Assert.Equal([old], await PublishedAsync(other));
        var handover = _clock.Now.UtcDateTime.AddHours(1);
        Assert.Equal(handover, (await ManagedAsync(old)).SigningUntil);
        Assert.Equal(handover, (await ManagedAsync(successor)).SigningFrom);

        _clock.Now = _clock.Now.AddHours(1);
        foreach (var instance in new[] { _keys, other })
        {
            Assert.Equal(successor, await SignerAsync(instance));
            Assert.Equal([old, successor], (await PublishedAsync(instance)).OrderBy(k => k == successor));
        }

        _clock.Now = _clock.Now.AddDays(14);
        Assert.Equal([successor], await PublishedAsync(_keys));
        Assert.Equal([successor], await PublishedAsync(other));
        Assert.Equal(successor, await SignerAsync(_keys));
    }

    [Fact]
    public async Task Rotating_uses_the_next_key_when_it_is_already_published()
    {
        await SignerAsync(_keys);
        _clock.Now = _clock.Now.AddDays(80);
        var old = await SignerAsync(_keys);
        var next = Assert.Single(await PublishedAsync(_keys), k => k != old);

        await _keys.RotateAsync(RS256);
        await _keys.RotateAsync(RS256);

        Assert.Equal(2, (await _store.LoadKeysAsync()).Count());
        _clock.Now = _clock.Now.AddHours(1);
        Assert.Equal(next, await SignerAsync(_keys));
    }

    [Fact]
    public async Task Rotating_one_algorithm_leaves_the_others()
    {
        _pipelines[0].Options.KeyManagement.SigningAlgorithms = [RS256, SecurityAlgorithms.EcdsaSha256];
        var before = (await _keys.GetSigningCredentialsAsync()).Select(c => c.Key.KeyId).ToList();

        await _keys.RotateAsync(SecurityAlgorithms.EcdsaSha256);
        _clock.Now = _clock.Now.AddHours(1);

        var after = (await _keys.GetSigningCredentialsAsync()).Select(c => c.Key.KeyId).ToList();
        Assert.Equal(before[0], after[0]);
        Assert.NotEqual(before[1], after[1]);
    }

    [Fact]
    public async Task An_algorithm_the_server_does_not_sign_with_cannot_be_rotated()
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _keys.RotateAsync("ES256"));

        Assert.Empty(await _store.LoadKeysAsync());
    }

    [Fact]
    public async Task A_revoked_key_is_not_published_and_another_one_signs_at_once()
    {
        var other = NewInstance();
        var stolen = await SignerAsync(_keys);
        await SignerAsync(other);

        Assert.True(await _keys.RevokeAsync(stolen));

        var signer = await SignerAsync(_keys);
        Assert.NotEqual(stolen, signer);
        Assert.Equal([signer], await PublishedAsync(_keys));
        Assert.DoesNotContain(await _store.LoadKeysAsync(), k => k.Id == stolen);
        Assert.False(await _keys.RevokeAsync(stolen));

        // The other instances stop within the time they keep the keys for.
        _clock.Now = _clock.Now.AddHours(1);
        Assert.Equal(signer, await SignerAsync(other));
        Assert.Equal([signer], await PublishedAsync(other));
    }

    [Fact]
    public async Task Revoking_the_signing_key_during_a_rotation_hands_over_at_once()
    {
        var old = await SignerAsync(_keys);
        _clock.Now = _clock.Now.AddMinutes(10);
        await _keys.RotateAsync(RS256);
        var successor = Assert.Single(await PublishedAsync(_keys), k => k != old);

        Assert.True(await _keys.RevokeAsync(old));

        Assert.Equal(successor, await SignerAsync(_keys));
        Assert.Equal([successor], await PublishedAsync(_keys));
    }

    [Fact]
    public async Task A_key_this_instance_cannot_read_can_be_revoked()
    {
        await _store.StoreKeyAsync(new SerializedKey { Id = "abc", Created = _clock.Now.UtcDateTime, Algorithm = RS256, Data = "unreadable", DataProtected = true });
        Assert.DoesNotContain(await _keys.GetManagedKeysAsync(), k => k.Id == "abc");

        Assert.True(await _keys.RevokeAsync("abc"));

        Assert.DoesNotContain(await _store.LoadKeysAsync(), k => k.Id == "abc");
    }
}
