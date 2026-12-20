// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Registers the Entity Framework Core stores.
/// </summary>
public static class OidcServerBuilderEfExtensions
{
    /// <summary>
    /// Stores the configuration, the grants and the signing keys of the server in the database of
    /// <typeparamref name="TContext"/>, whose model has the tables of
    /// <see cref="OidcServerModelBuilderExtensions.ConfigureOidcServer"/>.
    /// </summary>
    /// <remarks>
    /// Register the context with <c>AddDbContextFactory</c>. Trusted issuers are stored too, but the JWT bearer grant stays
    /// off until <c>OidcServerOptions.JwtBearerGrant.Enabled</c> is set.
    /// </remarks>
    public static IOidcServerBuilder AddEntityFrameworkStores<TContext>(this IOidcServerBuilder builder, Action<EfStoreOptions>? configure = null)
        where TContext : DbContext
    {
        ArgumentNullException.ThrowIfNull(builder);

        var options = new EfStoreOptions();
        configure?.Invoke(options);
        builder.Services.AddSingleton(options);

        if (options.UseForConfiguration)
        {
            builder.AddClientStore<EfClientStore<TContext>>();
            builder.AddResourceStore<EfResourceStore<TContext>>();
            builder.AddCorsPolicyService<EfCorsPolicyService<TContext>>();
            builder.Services.AddTransient<ITrustedIssuerStore, EfTrustedIssuerStore<TContext>>();
        }

        if (options.UseForOperationalData)
        {
            builder.AddPersistedGrantStore<EfPersistedGrantStore<TContext>>();
            builder.AddDeviceFlowStore<EfDeviceFlowStore<TContext>>();
            if (options.CleanupInterval > TimeSpan.Zero)
            {
                builder.Services.TryAddSingleton(TimeProvider.System);
                builder.Services.AddHostedService<ExpiredGrantCleanup<TContext>>();
            }
        }

        if (options.UseForSigningKeys)
        {
            builder.Services.AddSingleton<ISigningKeyStore, EfSigningKeyStore<TContext>>();
        }

        return builder;
    }
}
