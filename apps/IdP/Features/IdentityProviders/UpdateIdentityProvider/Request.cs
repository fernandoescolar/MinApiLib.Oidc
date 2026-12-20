// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.UpdateIdentityProvider;

public readonly record struct Request(
    HttpContext HttpContext,
    [FromRoute] string Alias,
    [FromBody] RequestBody Body,
    [FromServices] IdPMongoContext Db,
    [FromServices] DynamicSchemeManager Schemes,
    [FromServices] IEventService Events);

/// <summary>Every member is optional: what is left out keeps its current value, and an empty secret keeps the stored one.</summary>
public sealed record RequestBody(string? DisplayName, bool? Enabled, string? Authority, string? ClientId, string? ClientSecret, List<string>? Scopes,
    bool? GetClaimsFromUserInfoEndpoint, bool? UsePkce, bool? AutoProvision, bool? TrustEmail, bool? ShowOnLoginPage, int? Order);
