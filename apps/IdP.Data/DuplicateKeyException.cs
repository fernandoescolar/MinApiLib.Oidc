// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Data;

/// <summary>The database already has an item with that key or unique name.</summary>
public sealed class DuplicateKeyException(string message, Exception? innerException = null) : Exception(message, innerException);
