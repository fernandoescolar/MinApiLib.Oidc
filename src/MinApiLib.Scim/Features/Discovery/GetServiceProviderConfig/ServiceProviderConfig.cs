// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Scim.Features.GetServiceProviderConfig;

internal static class ServiceProviderConfig
{
    /// <summary>The <c>ServiceProviderConfig</c>: PATCH, filters, sorting; no bulk, no ETags, no password change endpoint.</summary>
    public static JsonObject Create(string baseUrl, ScimOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        var config = new JsonObject
        {
            ["schemas"] = new JsonArray(ScimConstants.Schemas.ServiceProviderConfig),
            ["patch"] = new JsonObject { ["supported"] = true },
            ["bulk"] = new JsonObject { ["supported"] = false, ["maxOperations"] = 0, ["maxPayloadSize"] = 0 },
            ["filter"] = new JsonObject { ["supported"] = true, ["maxResults"] = options.MaxResults },
            ["changePassword"] = new JsonObject { ["supported"] = false },
            ["sort"] = new JsonObject { ["supported"] = true },
            ["etag"] = new JsonObject { ["supported"] = false },
            ["authenticationSchemes"] = new JsonArray(new JsonObject
            {
                ["type"] = "oauthbearertoken",
                ["name"] = "OAuth Bearer Token",
                ["description"] = options.AuthenticationDescription,
                ["specUri"] = "https://www.rfc-editor.org/info/rfc6750",
                ["primary"] = true
            }),
            ["meta"] = new JsonObject { ["resourceType"] = "ServiceProviderConfig", ["location"] = baseUrl + "/ServiceProviderConfig" }
        };
        if (options.DocumentationUri != null)
        {
            config["documentationUri"] = options.DocumentationUri;
        }

        options.ConfigureServiceProviderConfig?.Invoke(config);
        return config;
    }
}
