// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Scim.Protocol;

/// <summary>
/// A request the SCIM endpoints cannot serve, answered as a SCIM error with its status and <c>scimType</c>. The
/// endpoints throw it for protocol errors; a provider throws it for what its store rejects (a duplicate
/// <c>userName</c> is a 409 with <see cref="ScimTypes.Uniqueness"/>).
/// </summary>
public sealed class ScimException(int status, string detail, string? scimType = null) : Exception(detail)
{
    /// <summary>The HTTP status.</summary>
    public int Status { get; } = status;

    /// <summary>The <c>scimType</c>, one of <see cref="ScimTypes"/>, or null.</summary>
    public string? ScimType { get; } = scimType;

    /// <summary>A 400 with <see cref="ScimTypes.InvalidValue"/>.</summary>
    public static ScimException InvalidValue(string detail) => new(StatusCodes.Status400BadRequest, detail, ScimTypes.InvalidValue);

    /// <summary>A 409 with <see cref="ScimTypes.Uniqueness"/>.</summary>
    public static ScimException Conflict(string detail) => new(StatusCodes.Status409Conflict, detail, ScimTypes.Uniqueness);
}
