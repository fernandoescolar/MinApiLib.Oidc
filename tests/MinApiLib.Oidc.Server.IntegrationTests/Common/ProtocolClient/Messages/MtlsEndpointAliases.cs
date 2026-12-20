// Derived from IdentityModel 7.0.0 (https://github.com/IdentityModel/IdentityModel), Copyright (c) Brock Allen & Dominick Baier,
// Apache-2.0: test-only protocol client.
// Modifications Copyright (c) Fernando Escolar.

#nullable enable


namespace MinApiLib.Oidc.Server.IntegrationTests.ProtocolClient;

/// <summary>
/// MTLS endpoint aliases
/// </summary>
public class MtlsEndpointAliases
{
    /// <summary>
    /// The raw JSON
    /// </summary>
    public JsonElement? Json { get; }

    /// <summary>
    /// ctor
    /// </summary>
    /// <param name="json"></param>
    public MtlsEndpointAliases(JsonElement? json)
    {
        Json = json;
    }

    /// <summary>
    /// Returns the token endpoint address
    /// </summary>
    public string? TokenEndpoint => Json?.TryGetString(OidcConstants.Discovery.TokenEndpoint);
        
    /// <summary>
    /// Returns the revocation endpoint address
    /// </summary>
    public string? RevocationEndpoint => Json?.TryGetString(OidcConstants.Discovery.RevocationEndpoint);
        
    /// <summary>
    /// Returns the device authorization endpoint address
    /// </summary>
    public string? DeviceAuthorizationEndpoint => Json?.TryGetString(OidcConstants.Discovery.DeviceAuthorizationEndpoint);
        
    /// <summary>
    /// Returns the introspection endpoint address
    /// </summary>
    public string? IntrospectionEndpoint => Json?.TryGetString(OidcConstants.Discovery.IntrospectionEndpoint);
        
}