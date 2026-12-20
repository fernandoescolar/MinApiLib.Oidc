// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Data;

/// <summary>An address of an application that receives assertions.</summary>
/// <param name="Url">The address.</param>
/// <param name="Index">Its number, for the requests that say it instead of the address.</param>
public sealed record SamlConsumerService(string Url, int Index = 0);
