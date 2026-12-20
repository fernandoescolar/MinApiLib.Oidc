// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.JwtBearer;

/// <summary>Why a request's DPoP did not pass, with the OAuth error of the challenge.</summary>
internal sealed class DPoPValidationException(string error, string description) : Exception(description)
{
    public string Error { get; } = error;
}
