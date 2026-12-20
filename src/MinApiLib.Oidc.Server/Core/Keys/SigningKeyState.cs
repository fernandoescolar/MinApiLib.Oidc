// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Server.Core.Keys;

/// <summary>
/// What an automatically managed key is for now.
/// </summary>
public enum SigningKeyState
{
    /// <summary>Published, and does not sign yet.</summary>
    Next,

    /// <summary>Signs the tokens of its algorithm.</summary>
    Signing,

    /// <summary>Does not sign any more. It is published to validate the tokens it signed.</summary>
    Retired
}
