// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Data.EntityFramework;

internal static class EfQueries
{
    public static async Task<PagedResult<T>> PageAsync<T>(this IQueryable<T> query, int skip, int take, CancellationToken cancellationToken)
    {
        var total = await query.LongCountAsync(cancellationToken);
        var items = take == 0 ? [] : await query.Skip(skip).Take(take).ToListAsync(cancellationToken);
        return new PagedResult<T>(items, total);
    }

    /// <summary>Saves, with a broken unique index as <see cref="DuplicateKeyException"/>.</summary>
    public static async Task SaveAsync(this IdPDbContext context, CancellationToken cancellationToken)
    {
        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (IsDuplicateKey(ex.InnerException))
        {
            throw new DuplicateKeyException(ex.InnerException!.Message, ex);
        }
    }

    // SQLITE_CONSTRAINT_PRIMARYKEY and SQLITE_CONSTRAINT_UNIQUE.
    private static bool IsDuplicateKey(Exception? exception)
        => exception is SqliteException { SqliteExtendedErrorCode: 1555 or 2067 } or PostgresException { SqlState: PostgresErrorCodes.UniqueViolation };
}
