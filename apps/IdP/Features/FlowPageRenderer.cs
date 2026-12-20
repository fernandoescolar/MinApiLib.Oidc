// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features;

/// <summary>
/// Renders the flow pages: sign-in, registration, password reset, consent, device and the messages between them.
/// Every page model carries the product (name and version) besides its own fields, and a page with a form also
/// carries the antiforgery token.
/// </summary>
public sealed class FlowPageRenderer(SpaPages spa, IAntiforgery antiforgery, IOptions<IdPOptions> options)
{
    public IdPOptions Options => options.Value;

    /// <summary>A page with a form: its model gets the antiforgery token of this request.</summary>
    public IResult Render(HttpContext http, string page, string title, object model)
    {
        var node = ToJson(model);
        node["antiforgery"] = JsonSerializer.SerializeToNode(AntiforgeryModel.For(http, antiforgery), Json.Options);
        return spa.Render(page, title, node);
    }

    /// <summary>A page without a form.</summary>
    public IResult Render(string page, string title, object model) => spa.Render(page, title, ToJson(model));

    /// <summary>A page with a title, a text and a link: "check your e-mail", "password changed", "device authorized"...</summary>
    public IResult Message(string title, string text, string? linkHref = null, string? linkText = null, bool error = false)
        => Render("message", title, new { title, text, linkHref, linkText, error });

    private JsonObject ToJson(object model)
    {
        var node = JsonSerializer.SerializeToNode(model, Json.Options)?.AsObject() ?? [];
        node["product"] = JsonSerializer.SerializeToNode(FlowPages.Product(options.Value), Json.Options);
        return node;
    }
}
