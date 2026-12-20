// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Server.EntityFramework;

/// <summary>
/// A device authorization as stored in the database. The device code is the row id.
/// </summary>
public sealed class DeviceFlowEntity
{
    /// <summary>The device code.</summary>
    public string Id { get; set; } = default!;

    /// <summary>The user code, unique.</summary>
    public string UserCode { get; set; } = default!;

    /// <summary>The subject, once the user authorized the device.</summary>
    public string? SubjectId { get; set; }

    /// <summary>The session, once the user authorized the device.</summary>
    public string? SessionId { get; set; }

    /// <summary>The client.</summary>
    public string ClientId { get; set; } = default!;

    /// <summary>The description given by the user.</summary>
    public string? Description { get; set; }

    /// <summary>When the device code was created (UTC).</summary>
    public DateTime CreationTime { get; set; }

    /// <summary>When the device code expires (UTC); the cleanup service deletes it afterwards.</summary>
    public DateTime Expiration { get; set; }

    /// <summary>The serialized <see cref="DeviceCode"/>.</summary>
    public string Data { get; set; } = default!;
}
