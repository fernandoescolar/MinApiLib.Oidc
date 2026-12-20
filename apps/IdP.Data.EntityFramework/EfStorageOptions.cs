// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Data.EntityFramework;

/// <param name="ConnectionString">The connection string of the database.</param>
/// <param name="EventsRetention">How long the audit events are kept.</param>
public sealed record EfStorageOptions(string ConnectionString, TimeSpan EventsRetention);
