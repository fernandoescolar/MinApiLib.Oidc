// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Scim;

/// <summary>Registers the SCIM services: <c>AddScim()</c>, then the providers and the authenticator.</summary>
public static class ScimServiceCollectionExtensions
{
    /// <summary>
    /// Adds the SCIM options. Register the stores with <see cref="ScimBuilder.AddUserProvider{T}"/> and
    /// <see cref="ScimBuilder.AddGroupProvider{T}"/>, and how requests are authenticated with
    /// <see cref="ScimBuilder.AddAuthenticator{T}"/>; then map the endpoints with <c>app.MapScim()</c>.
    /// </summary>
    public static ScimBuilder AddScim(this IServiceCollection services, Action<ScimOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddOptions<ScimOptions>();
        if (configure != null)
        {
            services.Configure(configure);
        }

        services.TryAddSingleton<ScimMarker>();
        return new ScimBuilder(services);
    }

    /// <summary>Maps the SCIM endpoints at <c>/scim/v2</c>: discovery, <c>/Users</c> and <c>/Groups</c> for the providers registered.</summary>
    /// <returns>A builder to add conventions to every SCIM endpoint, such as rate limiting.</returns>
    [RequiresUnreferencedCode("MinApiLib's MapEndpoints finds the endpoint records by reflection.")]
    public static IEndpointConventionBuilder MapScim(this IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);
        // Checks the registrations without resolving them: the authenticator is scoped, and resolving it from the root
        // provider fails where scopes are validated (Development).
        var registered = endpoints.ServiceProvider.GetRequiredService<IServiceProviderIsService>();
        if (!registered.IsService(typeof(ScimMarker)))
        {
            throw new InvalidOperationException("The SCIM services are not registered. Call services.AddScim() first.");
        }

        if (!registered.IsService(typeof(IScimAuthenticator)))
        {
            throw new InvalidOperationException("No IScimAuthenticator is registered. Call AddScim().AddAuthenticator<T>() with how the provisioning systems authenticate.");
        }

        return endpoints.MapEndpoints(typeof(ScimServiceCollectionExtensions).Assembly);
    }

    internal sealed class ScimMarker;
}
