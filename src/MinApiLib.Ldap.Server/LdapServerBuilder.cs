// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Ldap.Server;

/// <summary>Registers what the host implements.</summary>
/// <param name="services">The services.</param>
public sealed class LdapServerBuilder(IServiceCollection services)
{
    /// <summary>The services.</summary>
    public IServiceCollection Services { get; } = services;

    /// <summary>Adds a kind of entries, as a scoped service.</summary>
    /// <typeparam name="T">The container.</typeparam>
    public LdapServerBuilder AddContainer<T>()
        where T : class, ILdapContainer
    {
        Services.TryAddEnumerable(ServiceDescriptor.Scoped<ILdapContainer, T>());
        return this;
    }

    /// <summary>How the clients authenticate, as a scoped service.</summary>
    /// <typeparam name="T">The authenticator.</typeparam>
    public LdapServerBuilder AddAuthenticator<T>()
        where T : class, ILdapAuthenticator
    {
        Services.TryAddScoped<ILdapAuthenticator, T>();
        return this;
    }
}
