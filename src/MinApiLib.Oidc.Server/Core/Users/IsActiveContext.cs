// Copyright (c) Brock Allen & Dominick Baier. All rights reserved.
// Modifications Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.
// Derived from IdentityServer4 4.1.2 (https://github.com/IdentityServer/IdentityServer4); modified for MinApiLib.Oidc.

namespace MinApiLib.Oidc.Server.Core.Users;

/// <summary>
/// Context describing the is-active check
/// </summary>
public class IsActiveContext
{
    /// <summary>
    /// Initializes a new instance of the <see cref="IsActiveContext"/> class.
    /// </summary>
    public IsActiveContext(ClaimsPrincipal subject, Client client, string caller)
    {
        ArgumentNullException.ThrowIfNull(subject);
        ArgumentNullException.ThrowIfNull(client);
        if (caller.IsMissing()) throw new ArgumentNullException(nameof(caller));

        Subject = subject;
        Client = client;
        Caller = caller;

        IsActive = true;
    }

    /// <summary>
    /// Gets or sets the subject.
    /// </summary>
    /// <value>
    /// The subject.
    /// </value>
    public ClaimsPrincipal Subject { get; set; }

    /// <summary>
    /// Gets or sets the client.
    /// </summary>
    /// <value>
    /// The client.
    /// </value>
    public Client Client { get; set; }

    /// <summary>
    /// Gets or sets the caller.
    /// </summary>
    /// <value>
    /// The caller.
    /// </value>
    public string Caller { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the subject is active and can recieve tokens.
    /// </summary>
    /// <value>
    ///   <c>true</c> if the subject is active; otherwise, <c>false</c>.
    /// </value>
    public bool IsActive { get; set; }
}
