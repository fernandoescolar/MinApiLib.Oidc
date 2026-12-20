// Copyright (c) Brock Allen & Dominick Baier. All rights reserved.
// Modifications Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.
// Derived from IdentityServer4 4.1.2 (https://github.com/IdentityServer/IdentityServer4); modified for MinApiLib.Oidc.

namespace MinApiLib.Oidc.Server.Core.ClientAuthentication;

/// <summary>
/// Event for failed client authentication
/// </summary>
/// <seealso cref="MinApiLib.Oidc.Server.Core.Events.Event" />
public class ClientAuthenticationFailureEvent : Event
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ClientAuthenticationFailureEvent"/> class.
    /// </summary>
    /// <param name="clientId">The client identifier.</param>
    /// <param name="message">The message.</param>
    public ClientAuthenticationFailureEvent(string clientId, string message)
        : base(EventCategories.Authentication,
            "Client Authentication Failure",
            EventTypes.Failure,
            EventIds.ClientAuthenticationFailure,
            message)
    {
        ClientId = clientId;
    }

    /// <summary>
    /// Gets or sets the client identifier.
    /// </summary>
    /// <value>
    /// The client identifier.
    /// </value>
    public string ClientId { get; set; }
}
