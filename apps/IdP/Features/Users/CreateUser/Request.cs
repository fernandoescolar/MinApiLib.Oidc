// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.CreateUser;

public readonly record struct Request(
    HttpContext HttpContext,
    [FromBody] RequestBody Body,
    [FromServices] UserManager<IdPUser> Users,
    [FromServices] IdPMongoContext Db,
    [FromServices] AccountEmails Emails,
    [FromServices] IEventService Events);

/// <summary>Without a password the user signs in another way, or sets one from the invitation e-mail.</summary>
public sealed record RequestBody(string? UserName, string? Email, bool? EmailConfirmed, string? FirstName, string? LastName, string? PhoneNumber, bool? Enabled,
    List<string>? Roles, List<string>? Groups, List<MongoUserClaim>? Claims, Dictionary<string, string>? Attributes, string? Password, bool? SendInvitation);

public sealed class RequestValidator : AbstractValidator<Request>
{
    public RequestValidator()
    {
        RuleFor(x => x.Body.UserName).NotEmpty();
    }
}
