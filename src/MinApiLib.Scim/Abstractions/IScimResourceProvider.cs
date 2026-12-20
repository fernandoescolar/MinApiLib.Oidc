// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Scim.Abstractions;

/// <summary>
/// A store of one resource type, as SCIM JSON. The endpoints parse the requests, apply PATCH operations to the JSON
/// the provider returns and project the attributes; the provider maps the JSON to its documents and back, and throws
/// <see cref="ScimException"/> for what the store rejects.
/// </summary>
public interface IScimResourceProvider
{
    /// <summary>Searches the store.</summary>
    Task<ScimPage> SearchAsync(ScimContext context, ScimQuery query, CancellationToken cancellationToken);

    /// <summary>One resource, or null when there is none with that id. The attributes say what the response needs, which a PATCH extends to every attribute.</summary>
    Task<JsonObject?> GetAsync(ScimContext context, string id, ScimAttributeSelection attributes, CancellationToken cancellationToken);

    /// <summary>Creates the resource and returns it as stored, with its <c>id</c> and <c>meta</c>.</summary>
    Task<JsonObject> CreateAsync(ScimContext context, JsonObject resource, CancellationToken cancellationToken);

    /// <summary>Replaces the resource and returns it as stored, or null when there is none with that id. A PATCH arrives here too, with the patched resource.</summary>
    Task<JsonObject?> ReplaceAsync(ScimContext context, string id, JsonObject resource, CancellationToken cancellationToken);

    /// <summary>Deletes the resource; false when there is none with that id.</summary>
    Task<bool> DeleteAsync(ScimContext context, string id, CancellationToken cancellationToken);
}
