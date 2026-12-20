// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Registers the ASP.NET Core Identity integration of the OpenID Connect server.
/// </summary>
public static class OidcServerBuilderIdentityExtensions
{
    /// <summary>
    /// Uses the users of ASP.NET Core Identity: their claims in the tokens, sessions that end when the security stamp
    /// changes, and the resource owner password grant.
    /// </summary>
    /// <typeparam name="TUser">The user type registered with <c>AddIdentityCore</c>.</typeparam>
    /// <param name="builder">The builder.</param>
    /// <param name="configure">Configures the integration.</param>
    /// <returns>The builder.</returns>
    public static IOidcServerBuilder AddAspNetIdentity<TUser>(this IOidcServerBuilder builder, Action<OidcIdentityOptions>? configure = null)
        where TUser : class
        => builder.AddAspNetIdentity<TUser, IdentityProfileService<TUser>>(configure);

    /// <summary>
    /// Uses the users of ASP.NET Core Identity, with a profile service of the application derived from
    /// <see cref="IdentityProfileService{TUser}"/>.
    /// </summary>
    /// <typeparam name="TUser">The user type registered with <c>AddIdentityCore</c>.</typeparam>
    /// <typeparam name="TProfileService">The profile service.</typeparam>
    /// <param name="builder">The builder.</param>
    /// <param name="configure">Configures the integration.</param>
    /// <returns>The builder.</returns>
    /// <example>
    /// <code>
    /// builder.Services.AddIdentityCore&lt;AppUser&gt;().AddMongoStores&lt;AppUser, MongoIdentityRole&gt;();
    /// builder.Services.AddOidcServer().AddAspNetIdentity&lt;AppUser, AppProfileService&gt;();
    /// </code>
    /// </example>
    public static IOidcServerBuilder AddAspNetIdentity<TUser, TProfileService>(this IOidcServerBuilder builder, Action<OidcIdentityOptions>? configure = null)
        where TUser : class
        where TProfileService : IdentityProfileService<TUser>
    {
        ArgumentNullException.ThrowIfNull(builder);

        var options = new OidcIdentityOptions();
        configure?.Invoke(options);

        var services = builder.Services;
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton(options);

        // One profile service per scope, whichever type asks for it: the tokens and the cookie agree on "active".
        services.Replace(ServiceDescriptor.Scoped<TProfileService, TProfileService>());
        if (typeof(TProfileService) != typeof(IdentityProfileService<TUser>))
        {
            services.Replace(ServiceDescriptor.Scoped<IdentityProfileService<TUser>>(sp => sp.GetRequiredService<TProfileService>()));
        }

        services.Replace(ServiceDescriptor.Scoped<IProfileService>(sp => sp.GetRequiredService<TProfileService>()));

        services.TryAddScoped<IdentitySessionUserFactory<TUser>>();
        services.TryAddScoped<IdentitySessionValidator<TUser>>();
        builder.AddResourceOwnerValidator<IdentityResourceOwnerPasswordValidator<TUser>>();
        builder.AddJwtBearerSubjectResolver<IdentityJwtBearerSubjectResolver<TUser>>();

        if (options.ValidateSessionCookie)
        {
            services.PostConfigure<CookieAuthenticationOptions>(OidcServerConstants.DefaultCookieAuthenticationScheme, cookie =>
            {
                var previous = cookie.Events.OnValidatePrincipal;
                cookie.Events.OnValidatePrincipal = async context =>
                {
                    await previous(context).ConfigureAwait(false);
                    if (context.Principal != null)
                    {
                        await context.HttpContext.RequestServices.GetRequiredService<IdentitySessionValidator<TUser>>().ValidateAsync(context).ConfigureAwait(false);
                    }
                };
            });
        }

        return builder;
    }
}
