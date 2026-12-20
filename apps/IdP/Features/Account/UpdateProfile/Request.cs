// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.UpdateProfile;

public readonly record struct Request(
    HttpContext HttpContext,
    [FromBody] RequestBody Body,
    [FromServices] UserManager<IdPUser> Users,
    [FromServices] IIdPDatabase Db,
    [FromServices] IOptions<IdPOptions> Options,
    [FromServices] AccountEmails Emails,
    [FromServices] IEventService Events);

/// <summary>The names and the phone are replaced by what is given; an attribute with an empty value is removed.
/// The attributes that are not in the profile's <c>editableAttributes</c> are ignored.</summary>
public sealed record RequestBody(string? FirstName, string? LastName, string? PhoneNumber, string? Email, Dictionary<string, string>? Attributes);
