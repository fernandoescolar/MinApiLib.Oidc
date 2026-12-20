// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.RevokeGrants;

public readonly record struct Request(
    HttpContext HttpContext,
    [FromQuery] string? SubjectId,
    [FromQuery] string? ClientId,
    [FromQuery] string? SessionId,
    [FromServices] IPersistedGrantStore Grants,
    [FromServices] IEventService Events);

public sealed class RequestValidator : AbstractValidator<Request>
{
    public RequestValidator()
    {
        // Without a filter it would revoke every grant of the server.
        RuleFor(x => x)
            .Must(x => !string.IsNullOrEmpty(x.SubjectId) || !string.IsNullOrEmpty(x.ClientId) || !string.IsNullOrEmpty(x.SessionId))
            .WithName("filter")
            .WithMessage("Give a subjectId, a clientId or a sessionId.");
    }
}
