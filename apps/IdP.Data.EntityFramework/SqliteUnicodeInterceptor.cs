// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Data.EntityFramework;

/// <summary>
/// The <c>upper</c> of SQLite only changes ASCII letters, so a search for "ÁLVARO" would not find "Álvaro". This replaces
/// it in every connection.
/// </summary>
internal sealed class SqliteUnicodeInterceptor : DbConnectionInterceptor
{
    public override void ConnectionOpened(System.Data.Common.DbConnection connection, ConnectionEndEventData eventData) => Replace(connection);

    public override Task ConnectionOpenedAsync(System.Data.Common.DbConnection connection, ConnectionEndEventData eventData, CancellationToken cancellationToken = default)
    {
        Replace(connection);
        return Task.CompletedTask;
    }

    private static void Replace(System.Data.Common.DbConnection connection)
        => ((SqliteConnection)connection).CreateFunction("upper", (string? text) => text?.ToUpperInvariant(), isDeterministic: true);
}
