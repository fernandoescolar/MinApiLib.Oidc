// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Saml.Metadata;

/// <summary>An address of an application.</summary>
/// <param name="Url">The address.</param>
/// <param name="Binding">How it receives the messages.</param>
/// <param name="Index">Its number, for the addresses that receive assertions.</param>
/// <param name="IsDefault">Whether it is the one to use when the request does not say any.</param>
/// <param name="ResponseUrl">Where the answers go, when it is another address.</param>
public sealed record SamlEndpoint(string Url, SamlBinding Binding, int Index = 0, bool IsDefault = false, string? ResponseUrl = null);
