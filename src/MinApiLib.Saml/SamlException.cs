// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Saml;

/// <summary>A message or metadata that is not valid. Its text says why, with nothing secret.</summary>
public sealed class SamlException : Exception
{
    /// <summary>Creates the exception.</summary>
    public SamlException(string message) : base(message)
    {
    }

    /// <summary>Creates the exception with its cause.</summary>
    public SamlException(string message, Exception innerException) : base(message, innerException)
    {
    }
}
