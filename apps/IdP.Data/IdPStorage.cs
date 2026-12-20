// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Data;

/// <summary>A database the identity provider can run on, and what it registers.</summary>
public abstract class IdPStorage
{
    /// <summary>
    /// The purpose the TOTP secrets are protected with. It is the one of the first versions, so the stored secrets
    /// still work.
    /// </summary>
    protected const string AuthenticatorKeyPurpose = "IdP.Users.AuthenticatorKey";

    /// <summary>
    /// Registers <see cref="IIdPDatabase"/>, <see cref="IScimDirectory"/> and the <c>IXmlRepository</c> with the data
    /// protection keys.
    /// </summary>
    public abstract void AddDatabase(IServiceCollection services);

    /// <summary>Registers the stores of the server.</summary>
    public abstract void AddServerStores(IOidcServerBuilder builder);

    /// <summary>Registers the stores of ASP.NET Core Identity.</summary>
    public abstract void AddIdentityStores(IdentityBuilder builder);
}
