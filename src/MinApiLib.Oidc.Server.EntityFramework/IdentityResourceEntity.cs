// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Server.EntityFramework;

/// <summary>
/// An identity resource.
/// </summary>
public sealed class IdentityResourceEntity
{
    /// <summary>The key.</summary>
    public string Name { get; set; } = default!;

    /// <summary>The <see cref="IdentityResource"/>, as JSON.</summary>
    public string Data { get; set; } = default!;

    /// <summary>The row of the model.</summary>
    public static IdentityResourceEntity From(IdentityResource model)
    {
        ArgumentNullException.ThrowIfNull(model);
        return new IdentityResourceEntity
        {
            Name = model.Name,
            Data = ModelJson.Write(model)
        };
    }

    /// <summary>The model of the row.</summary>
    public IdentityResource ToModel() => ModelJson.Read<IdentityResource>(Data);
}
