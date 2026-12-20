// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.SamlCertificates;

/// <summary>The certificates as the console sees them. The tests that change them use a server of their own.</summary>
internal static class SamlCertificatesTestData
{
    public const string Path = "/api/admin/saml/certificates";

    public static async Task<List<JsonElement>> ListAsync(HttpClient admin) => [.. (await admin.GetJson("/api/admin/saml")).GetProperty("certificates").EnumerateArray()];

    public static string Id(this JsonElement certificate) => certificate.GetProperty("id").GetString()!;

    public static async Task<string> CreateAsync(HttpClient admin)
    {
        var created = await admin.PostRawJson(Path, "{}");
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        return (await created.Json()).Id();
    }
}
