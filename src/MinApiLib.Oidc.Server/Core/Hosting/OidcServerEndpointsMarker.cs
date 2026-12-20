// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Server.Core.Hosting;

/// <summary>
/// Records whether <c>UseOidcServer()</c> and <c>MapOidcServer()</c> were called, so a host that forgets
/// <c>MapOidcServer()</c> fails to start with a clear error instead of answering 404 on every protocol endpoint.
/// </summary>
[RegisterInIServiceCollection(ServiceLifetime = ServiceLifetime.Singleton)]
internal sealed class OidcServerEndpointsMarker
{
    public bool Used { get; set; }

    public bool Mapped { get; set; }

    public void EnsureMapped()
    {
        if (!Mapped)
        {
            throw new InvalidOperationException(
                "The OidcServer endpoints are not mapped. Call app.MapOidcServer() after app.UseOidcServer().");
        }
    }
}
