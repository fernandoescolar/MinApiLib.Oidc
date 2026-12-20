// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Scim;

/// <summary>Registers the pieces of a SCIM host.</summary>
public sealed class ScimBuilder(IServiceCollection services)
{
    /// <summary>The services.</summary>
    public IServiceCollection Services { get; } = services;

    /// <summary>The store of <c>/Users</c>, as a scoped service.</summary>
    public ScimBuilder AddUserProvider<T>() where T : class, IScimUserProvider
    {
        Services.TryAddScoped<IScimUserProvider, T>();
        return this;
    }

    /// <summary>The store of <c>/Groups</c>, as a scoped service.</summary>
    public ScimBuilder AddGroupProvider<T>() where T : class, IScimGroupProvider
    {
        Services.TryAddScoped<IScimGroupProvider, T>();
        return this;
    }

    /// <summary>How the requests are authenticated, as a scoped service.</summary>
    public ScimBuilder AddAuthenticator<T>() where T : class, IScimAuthenticator
    {
        Services.TryAddScoped<IScimAuthenticator, T>();
        return this;
    }
}
