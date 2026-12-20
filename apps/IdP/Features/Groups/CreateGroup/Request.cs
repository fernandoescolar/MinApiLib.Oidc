// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.CreateGroup;

public readonly record struct Request(
    HttpContext HttpContext,
    [FromBody] RequestBody Body,
    [FromServices] IdPMongoContext Db,
    [FromServices] IEventService Events);

public sealed record RequestBody(string? Name, string? Description, List<string>? Roles, Dictionary<string, string>? Attributes);

public sealed class RequestValidator : AbstractValidator<Request>
{
    public RequestValidator()
    {
        RuleFor(x => x.Body.Name).NotEmpty();
    }
}
