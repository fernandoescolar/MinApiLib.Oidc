// Copyright (c) Brock Allen & Dominick Baier. All rights reserved.
// Modifications Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.
// Derived from IdentityServer4 4.1.2 (https://github.com/IdentityServer/IdentityServer4); modified for MinApiLib.Oidc.

namespace MinApiLib.Oidc.Server.Core.Configuration;

/// <summary>
/// Configures which endpoints are enabled or disabled.
/// </summary>
public class EndpointsOptions
{
    /// <summary>
    /// Gets or sets a value indicating whether the authorize endpoint is enabled.
    /// </summary>
    /// <value>
    /// <c>true</c> if the authorize endpoint is enabled; otherwise, <c>false</c>.
    /// </value>
    public bool EnableAuthorizeEndpoint { get; set; } = true;

    /// <summary>
    /// Gets or sets if JWT request_uri processing is enabled on the authorize endpoint.
    /// </summary>
    public bool EnableJwtRequestUri { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the token endpoint is enabled.
    /// </summary>
    /// <value>
    /// <c>true</c> if the token endpoint is enabled; otherwise, <c>false</c>.
    /// </value>
    public bool EnableTokenEndpoint { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether the user info endpoint is enabled.
    /// </summary>
    /// <value>
    /// <c>true</c> if the user info endpoint is enabled; otherwise, <c>false</c>.
    /// </value>
    public bool EnableUserInfoEndpoint { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether the discovery document endpoint is enabled.
    /// </summary>
    /// <value>
    /// <c>true</c> if the disdovery document endpoint is enabled; otherwise, <c>false</c>.
    /// </value>
    public bool EnableDiscoveryEndpoint { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether the end session endpoint is enabled.
    /// </summary>
    /// <value>
    /// <c>true</c> if the end session endpoint is enabled; otherwise, <c>false</c>.
    /// </value>
    public bool EnableEndSessionEndpoint { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether OpenID Connect Session Management is enabled: the check session
    /// endpoint, its <c>check_session_iframe</c> entry in discovery, the check session cookie and the
    /// <c>session_state</c> parameter of authorize responses.
    /// </summary>
    /// <remarks>
    /// Off by default. The check session iframe reads the server's cookie from the client's site, as a third-party
    /// cookie, which current browsers block or partition. Prefer back-channel logout.
    /// </remarks>
    /// <value>
    /// <c>true</c> if the check session endpoint is enabled; otherwise, <c>false</c>. Defaults to <c>false</c>.
    /// </value>
    public bool EnableCheckSessionEndpoint { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the token revocation endpoint is enabled.
    /// </summary>
    /// <value>
    /// <c>true</c> if the token revocation endpoint is enabled; otherwise, <c>false</c>.
    /// </value>
    public bool EnableTokenRevocationEndpoint { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether the introspection endpoint is enabled.
    /// </summary>
    /// <value>
    /// <c>true</c> if the introspection endpoint is enabled; otherwise, <c>false</c>.
    /// </value>
    public bool EnableIntrospectionEndpoint { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether the device authorization endpoint is enabled.
    /// </summary>
    /// <value>
    /// <c>true</c> if the device authorization endpoint is enabled; otherwise, <c>false</c>.
    /// </value>
    public bool EnableDeviceAuthorizationEndpoint { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether the nonce creator for nonce authorization pattern endpoint is enabled.
    /// </summary>
    public bool EnableNonceEndpoint { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether the pushed authorization request endpoint (RFC 9126) is enabled.
    /// </summary>
    public bool EnablePushedAuthorizationEndpoint { get; set; } = true;
}
