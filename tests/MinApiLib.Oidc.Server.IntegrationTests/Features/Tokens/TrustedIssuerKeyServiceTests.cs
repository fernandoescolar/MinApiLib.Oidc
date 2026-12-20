// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

#nullable enable

namespace MinApiLib.Oidc.Server.IntegrationTests.Features.Tokens;

public sealed class TrustedIssuerKeyServiceTests : IDisposable
{
    private static readonly TrustedIssuer Issuer = new() { Issuer = "https://partner.example", JwksUri = "https://partner.example/keys" };

    private readonly Server _server = new();
    private readonly Clock _clock = new();
    private readonly DefaultTrustedIssuerKeyService _keys;

    public TrustedIssuerKeyServiceTests() => _keys = new(_server, new OidcServerOptions(), _clock);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Published_keys_are_read_again_after_an_hour()
    {
        Assert.Equal("partner-1", Assert.Single(await _keys.GetKeysAsync(Issuer, cancellationToken: Ct)).KeyId);

        _clock.Now += TimeSpan.FromMinutes(59);
        await _keys.GetKeysAsync(Issuer, cancellationToken: Ct);
        Assert.Equal(1, _server.Requests);

        _clock.Now += TimeSpan.FromMinutes(2);
        await _keys.GetKeysAsync(Issuer, cancellationToken: Ct);
        Assert.Equal(2, _server.Requests);
    }

    [Fact]
    public async Task An_unknown_key_reads_them_again_at_most_once_a_minute()
    {
        await _keys.GetKeysAsync(Issuer, cancellationToken: Ct);

        await _keys.GetKeysAsync(Issuer, refresh: true, Ct);
        Assert.Equal(1, _server.Requests);

        _clock.Now += TimeSpan.FromMinutes(1);
        await _keys.GetKeysAsync(Issuer, refresh: true, Ct);
        await _keys.GetKeysAsync(Issuer, refresh: true, Ct);
        Assert.Equal(2, _server.Requests);
    }

    [Fact]
    public async Task A_failure_is_not_remembered()
    {
        _server.Status = HttpStatusCode.InternalServerError;
        await Assert.ThrowsAsync<HttpRequestException>(() => _keys.GetKeysAsync(Issuer, cancellationToken: Ct));

        _server.Status = HttpStatusCode.OK;
        Assert.Single(await _keys.GetKeysAsync(Issuer, cancellationToken: Ct));
    }

    [Fact]
    public async Task Symmetric_and_encryption_keys_are_left_out()
    {
        _server.Body = """{"keys":[{"kty":"oct","kid":"a","k":"c2VjcmV0"},{"kty":"EC","kid":"b","use":"enc","crv":"P-256","x":"AA","y":"AA"}]}""";

        Assert.Empty(await _keys.GetKeysAsync(Issuer, cancellationToken: Ct));
    }

    [Fact]
    public Task A_key_set_that_is_too_long_is_refused()
    {
        _server.Body = TrustedIssuers.KeySet() + new string(' ', new OidcServerOptions().InputLengthRestrictions.Jwt);

        return Assert.ThrowsAsync<InvalidOperationException>(() => _keys.GetKeysAsync(Issuer, cancellationToken: Ct));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("keys")]
    [InlineData("http://partner.example/keys")]
    public async Task Keys_are_only_read_over_HTTPS(string? uri)
    {
        await Assert.ThrowsAsync<InvalidOperationException>(() => _keys.GetKeysAsync(new TrustedIssuer { Issuer = "https://partner.example", JwksUri = uri }, cancellationToken: Ct));

        Assert.Equal(0, _server.Requests);
    }

    public void Dispose() => _server.Dispose();

    private sealed class Clock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() => Now;
    }

    private sealed class Server : HttpMessageHandler, IHttpClientFactory
    {
        public int Requests { get; private set; }

        public HttpStatusCode Status { get; set; } = HttpStatusCode.OK;

        public string Body { get; set; } = TrustedIssuers.KeySet();

        public HttpClient CreateClient(string name) => new(this, disposeHandler: false);

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests++;
            return Task.FromResult(new HttpResponseMessage(Status) { Content = new StringContent(Body) });
        }
    }
}
