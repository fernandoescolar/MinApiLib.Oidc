// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

[assembly: AssemblyFixture(typeof(IdP.Tests.IdPFixture))]

namespace IdP.Tests;

/// <summary>Reads the pages the server renders: which app they mount and their model.</summary>
public static class Pages
{
    private static readonly Regex AppId = new("app-id=\"([^\"]+)\"", RegexOptions.Compiled);
    private static readonly Regex AppModel = new("app-model=\"([^\"]*)\"", RegexOptions.Compiled);

    public static async Task<(string AppId, JsonElement Model)> ReadAsync(HttpResponseMessage response)
    {
        var html = await response.Text();
        var appId = AppId.Match(html).Groups[1].Value;
        var model = JsonDocument.Parse(Convert.FromBase64String(AppModel.Match(html).Groups[1].Value)).RootElement;
        return (appId, model);
    }

    public static (string FieldName, string HeaderName, string Token) Antiforgery(JsonElement model)
    {
        var antiforgery = model.GetProperty("antiforgery");
        return (antiforgery.GetProperty("fieldName").GetString()!, antiforgery.GetProperty("headerName").GetString()!, antiforgery.GetProperty("token").GetString()!);
    }
}
