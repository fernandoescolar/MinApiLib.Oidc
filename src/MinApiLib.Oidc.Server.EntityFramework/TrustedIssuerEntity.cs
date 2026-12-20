// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Server.EntityFramework;

/// <summary>
/// An issuer whose JWTs are accepted as grants (RFC 7523).
/// </summary>
public sealed class TrustedIssuerEntity
{
    /// <summary>The key.</summary>
    public string Issuer { get; set; } = default!;

    /// <summary>The <see cref="TrustedIssuer"/>, as JSON.</summary>
    public string Data { get; set; } = default!;

    /// <summary>The row of the model.</summary>
    public static TrustedIssuerEntity From(TrustedIssuer model)
    {
        ArgumentNullException.ThrowIfNull(model);
        return new TrustedIssuerEntity
        {
            Issuer = model.Issuer,
            Data = ModelJson.Write(model)
        };
    }

    /// <summary>The model of the row.</summary>
    public TrustedIssuer ToModel() => ModelJson.Read<TrustedIssuer>(Data);
}
