// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Server.EntityFramework;

/// <summary>
/// A signing key of automatic key management as stored in the database. The key id is the row id.
/// </summary>
public sealed class SigningKeyEntity
{
    /// <summary>The key id.</summary>
    public string Id { get; set; } = default!;

    /// <summary>The serialization version.</summary>
    public int Version { get; set; }

    /// <summary>When the key was created (UTC).</summary>
    public DateTime Created { get; set; }

    /// <summary>When the key stops signing (UTC), if it was rotated before its time.</summary>
    public DateTime? Retired { get; set; }

    /// <summary>The signing algorithm.</summary>
    public string Algorithm { get; set; } = default!;

    /// <summary>The serialized key.</summary>
    public string Data { get; set; } = default!;

    /// <summary>Whether <see cref="Data"/> is protected with ASP.NET Core Data Protection.</summary>
    public bool DataProtected { get; set; }

    internal static SigningKeyEntity From(SerializedKey key) => new()
    {
        Id = key.Id,
        Version = key.Version,
        Created = key.Created,
        Retired = key.Retired,
        Algorithm = key.Algorithm,
        Data = key.Data,
        DataProtected = key.DataProtected
    };

    internal SerializedKey ToModel() => new()
    {
        Id = Id,
        Version = Version,
        Created = Created,
        Retired = Retired,
        Algorithm = Algorithm,
        Data = Data,
        DataProtected = DataProtected
    };
}
