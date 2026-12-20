// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace Samples.Server;

/// <summary>
/// The antiforgery token of a page's forms, in its model: the frontend writes it as a hidden field, and the form-bound
/// endpoints check it.
/// </summary>
public sealed record AntiforgeryModel(string FieldName, string Token)
{
    public static AntiforgeryModel For(HttpContext http, IAntiforgery antiforgery)
    {
        var tokens = antiforgery.GetAndStoreTokens(http);
        return new AntiforgeryModel(tokens.FormFieldName, tokens.RequestToken!);
    }
}
