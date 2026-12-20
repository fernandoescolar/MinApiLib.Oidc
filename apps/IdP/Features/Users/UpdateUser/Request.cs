// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.UpdateUser;

public readonly record struct Request(
    HttpContext HttpContext,
    [FromRoute] string Id,
    [FromBody] RequestBody Body,
    [FromServices] UserManager<IdPUser> Users,
    [FromServices] IIdPDatabase Db,
    [FromServices] UserTokens Tokens,
    [FromServices] IEventService Events);

/// <summary>Every member is optional: what is left out keeps its current value.</summary>
public sealed record RequestBody(string? UserName, string? Email, bool? EmailConfirmed, string? FirstName, string? LastName, string? PhoneNumber, bool? Enabled,
    List<string>? Roles, List<string>? Groups, List<OidcUserClaim>? Claims, Dictionary<string, string>? Attributes);
