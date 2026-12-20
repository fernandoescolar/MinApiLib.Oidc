// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.IntegrationTests.Protocol;

/// <summary>The answer of a protocol endpoint.</summary>
public sealed record OAuthResponse(HttpStatusCode Status, JsonElement Body, string Text, string? Challenge)
{
    public string? AccessToken => Value("access_token");

    public string? IdToken => Value("id_token");

    public string? RefreshToken => Value("refresh_token");

    public string? Error => Value("error");

    public static async Task<OAuthResponse> ReadAsync(HttpResponseMessage response)
    {
        var text = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        var json = response.Content.Headers.ContentType?.MediaType?.EndsWith("json", StringComparison.Ordinal) == true;
        return new(response.StatusCode, json ? JsonElement.Parse(text) : default, text, response.Headers.WwwAuthenticate.ToString());
    }

    public string? Value(string name) => Body.ValueKind == JsonValueKind.Object && Body.TryGetProperty(name, out var value) ? value.ToString() : null;

    public OAuthResponse Succeeded()
    {
        Assert.True((int)Status is >= 200 and < 300, $"{(int)Status}: {Text}");
        return this;
    }

    public void Failed(string error, HttpStatusCode status = HttpStatusCode.BadRequest) => Assert.Equal((status, error), (Status, Error));
}
