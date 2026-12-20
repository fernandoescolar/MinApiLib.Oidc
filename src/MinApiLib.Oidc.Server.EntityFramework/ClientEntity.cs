// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Server.EntityFramework;

/// <summary>
/// A client. The columns are what it is searched by; the whole model is in <see cref="Data"/>.
/// </summary>
public sealed class ClientEntity
{
    /// <summary>The key.</summary>
    public string ClientId { get; set; } = default!;

    /// <summary>The display name.</summary>
    public string? ClientName { get; set; }

    /// <summary>Whether the client is enabled.</summary>
    public bool Enabled { get; set; }

    /// <summary>The allowed CORS origins, in lower case.</summary>
    public List<string> AllowedCorsOrigins { get; set; } = [];

    /// <summary>The <see cref="Client"/>, as JSON.</summary>
    public string Data { get; set; } = default!;

    /// <summary>The row of the model.</summary>
    public static ClientEntity From(Client model)
    {
        ArgumentNullException.ThrowIfNull(model);
        return new ClientEntity
        {
            ClientId = model.ClientId,
            ClientName = model.ClientName,
            Enabled = model.Enabled,
            AllowedCorsOrigins = [.. model.AllowedCorsOrigins.Select(o => o.ToLowerInvariant())],
            Data = ModelJson.Write(model)
        };
    }

    /// <summary>The model of the row.</summary>
    public Client ToModel() => ModelJson.Read<Client>(Data);
}
