// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Server.MongoDB;

/// <summary>
/// A persisted grant as stored in MongoDB. The key is the document id.
/// </summary>
public sealed class PersistedGrantDocument
{
    /// <summary>The grant key.</summary>
    public string Id { get; set; } = default!;

    /// <summary>The grant type.</summary>
    public string Type { get; set; } = default!;

    /// <summary>The subject.</summary>
    public string? SubjectId { get; set; }

    /// <summary>The session.</summary>
    public string? SessionId { get; set; }

    /// <summary>The client.</summary>
    public string ClientId { get; set; } = default!;

    /// <summary>The description given by the user.</summary>
    public string? Description { get; set; }

    /// <summary>When the grant was created (UTC).</summary>
    public DateTime CreationTime { get; set; }

    /// <summary>When the grant expires (UTC); a TTL index deletes it afterwards.</summary>
    public DateTime? Expiration { get; set; }

    /// <summary>When the grant was consumed (UTC).</summary>
    public DateTime? ConsumedTime { get; set; }

    /// <summary>The serialized grant.</summary>
    public string Data { get; set; } = default!;

    /// <summary>The document of the grant.</summary>
    public static PersistedGrantDocument From(PersistedGrant grant) => new()
    {
        Id = grant.Key,
        Type = grant.Type,
        SubjectId = grant.SubjectId,
        SessionId = grant.SessionId,
        ClientId = grant.ClientId,
        Description = grant.Description,
        CreationTime = grant.CreationTime,
        Expiration = grant.Expiration,
        ConsumedTime = grant.ConsumedTime,
        Data = grant.Data
    };

    /// <summary>The grant of the document.</summary>
    public PersistedGrant ToModel() => new()
    {
        Key = Id,
        Type = Type,
        SubjectId = SubjectId,
        SessionId = SessionId,
        ClientId = ClientId,
        Description = Description,
        CreationTime = CreationTime,
        Expiration = Expiration,
        ConsumedTime = ConsumedTime,
        Data = Data
    };
}
