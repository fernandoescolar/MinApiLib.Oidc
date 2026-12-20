// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Server.EntityFramework;

/// <summary>
/// An API resource. <see cref="Scopes"/> is what it is searched by; the whole model is in <see cref="Data"/>.
/// </summary>
public sealed class ApiResourceEntity
{
    /// <summary>The key.</summary>
    public string Name { get; set; } = default!;

    /// <summary>The scopes of the API.</summary>
    public List<string> Scopes { get; set; } = [];

    /// <summary>The <see cref="ApiResource"/>, as JSON.</summary>
    public string Data { get; set; } = default!;

    /// <summary>The row of the model.</summary>
    public static ApiResourceEntity From(ApiResource model)
    {
        ArgumentNullException.ThrowIfNull(model);
        return new ApiResourceEntity
        {
            Name = model.Name,
            Scopes = [.. model.Scopes],
            Data = ModelJson.Write(model)
        };
    }

    /// <summary>The model of the row.</summary>
    public ApiResource ToModel() => ModelJson.Read<ApiResource>(Data);
}
