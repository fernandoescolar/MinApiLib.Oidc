// Copyright (c) Brock Allen & Dominick Baier. All rights reserved.
// Modifications Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.
// Derived from IdentityServer4 4.1.2 (https://github.com/IdentityServer/IdentityServer4); modified for MinApiLib.Oidc.

namespace MinApiLib.Oidc.Server.Core.ClientAuthentication;

/// <summary>
/// Event for failed API authentication
/// </summary>
/// <seealso cref="MinApiLib.Oidc.Server.Core.Events.Event" />
public class ApiAuthenticationFailureEvent : Event
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ApiAuthenticationFailureEvent"/> class.
    /// </summary>
    /// <param name="apiName">Name of the API.</param>
    /// <param name="message">The message.</param>
    public ApiAuthenticationFailureEvent(string apiName, string message)
        : base(EventCategories.Authentication,
            "API Authentication Failure",
            EventTypes.Failure,
            EventIds.ApiAuthenticationFailure,
            message)
    {
        ApiName = apiName;
    }

    /// <summary>
    /// Gets or sets the name of the API.
    /// </summary>
    /// <value>
    /// The name of the API.
    /// </value>
    public string ApiName { get; set; }
}
