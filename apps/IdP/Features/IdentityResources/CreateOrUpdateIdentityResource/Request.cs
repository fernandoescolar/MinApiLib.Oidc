// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.CreateOrUpdateIdentityResource;

/// <summary>The body is the identity resource model of the server, read as it is: the handler validates it.</summary>
public readonly record struct Request(
    HttpContext HttpContext,
    [FromRoute] string Name,
    [FromBody] JsonElement Body,
    [FromServices] OidcServerMongoContext Db,
    [FromServices] IEventService Events);

public sealed class RequestValidator : AbstractValidator<Request>
{
    public RequestValidator()
    {
        RuleFor(x => x.Name).Must(ResourceNames.IsValid).WithMessage(ResourceNames.Message);
    }
}
