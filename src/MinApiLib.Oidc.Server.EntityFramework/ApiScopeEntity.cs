// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Server.EntityFramework;

/// <summary>
/// An API scope.
/// </summary>
public sealed class ApiScopeEntity
{
    /// <summary>The key.</summary>
    public string Name { get; set; } = default!;

    /// <summary>The <see cref="ApiScope"/>, as JSON.</summary>
    public string Data { get; set; } = default!;

    /// <summary>The row of the model.</summary>
    public static ApiScopeEntity From(ApiScope model)
    {
        ArgumentNullException.ThrowIfNull(model);
        return new ApiScopeEntity
        {
            Name = model.Name,
            Data = ModelJson.Write(model)
        };
    }

    /// <summary>The model of the row.</summary>
    public ApiScope ToModel() => ModelJson.Read<ApiScope>(Data);
}
