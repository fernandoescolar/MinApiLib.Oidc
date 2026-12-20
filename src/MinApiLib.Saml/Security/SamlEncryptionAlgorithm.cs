// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Saml.Security;

/// <summary>How the assertions are encrypted.</summary>
public enum SamlEncryptionAlgorithm
{
    /// <summary>AES-256-GCM, which also notices changes.</summary>
    Aes256Gcm,

    /// <summary>AES-256-CBC, for applications that do not know GCM. Sign the response too, so nobody can change it.</summary>
    Aes256Cbc
}
