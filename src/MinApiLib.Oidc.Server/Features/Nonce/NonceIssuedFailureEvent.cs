// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Server.Features.Nonce;

public class NonceIssuedFailureEvent : Event
{
    protected NonceIssuedFailureEvent()
        : base(EventCategories.Nonce,
            "Nonce Issued Failure",
            EventTypes.Failure,
            EventIds.NonceIssuedFailure)
    {
    }

    public NonceIssuedFailureEvent(NonceRequestValidationResult result)
        : this()
    {
        if (result != null)
        {
            ClientId = result.TokenValidationResult?.Client?.ClientId;
            ClientName = result.TokenValidationResult?.Client?.ClientName;
            SubjectId = result.Subject?.GetSubjectId();
            SessionId = result.SessionId;
        }
    }

    public string? ClientId { get; private set; }
    public string? ClientName { get; private set; }
    public string? SubjectId { get; private set; }
    public string? SessionId { get; private set; }
}
