// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>Adds the LDAP server to a host.</summary>
public static class LdapServerServiceCollectionExtensions
{
    /// <summary>
    /// Adds the server, which starts and stops with the host on its own ports. Register the entries with
    /// <see cref="LdapServerBuilder.AddContainer{T}"/> and the clients with <see cref="LdapServerBuilder.AddAuthenticator{T}"/>.
    /// </summary>
    /// <param name="services">The services.</param>
    /// <param name="configure">Sets the options.</param>
    public static LdapServerBuilder AddLdapServer(this IServiceCollection services, Action<LdapServerOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddOptions<LdapServerOptions>();
        if (configure != null)
        {
            services.Configure(configure);
        }

        services.TryAddSingleton<LdapServer>();
        services.AddHostedService(sp => sp.GetRequiredService<LdapServer>());
        return new LdapServerBuilder(services);
    }
}
