// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Data.MongoDB;

/// <param name="ConnectionString">The connection string of the server.</param>
/// <param name="Database">The database, shared by the stores of the server and the identity provider.</param>
/// <param name="EventsRetention">How long the audit events are kept.</param>
public sealed record MongoStorageOptions(string ConnectionString, string Database, TimeSpan EventsRetention);
