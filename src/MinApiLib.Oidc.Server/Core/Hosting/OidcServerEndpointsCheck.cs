// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Server.Core.Hosting;

/// <summary>
/// Fails the start of a host that calls <c>UseOidcServer()</c> without <c>MapOidcServer()</c>. It runs once the
/// pipeline is built, after both calls, whether the host uses <c>WebApplication</c> or a <c>Startup</c> class.
/// </summary>
internal sealed class OidcServerEndpointsCheck : IStartupFilter
{
    private readonly OidcServerEndpointsMarker _marker;

    public OidcServerEndpointsCheck(OidcServerEndpointsMarker marker) => _marker = marker;

    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
    {
        next(app);

        if (_marker.Used)
        {
            _marker.EnsureMapped();
        }
    };
}
