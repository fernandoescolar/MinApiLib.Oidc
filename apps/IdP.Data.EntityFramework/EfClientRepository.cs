// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Data.EntityFramework;

internal sealed class EfClientRepository(IDbContextFactory<IdPDbContext> contexts)
    : EfConfigurationRepository<Client, ClientEntity>(contexts, id => c => c.ClientId == id, c => c.ClientId, c => c.ToModel(), (db, client, ct) => db.UpsertAsync(client, ct)), IClientRepository
{
    public async Task<PagedResult<Client>> SearchAsync(string? text, int skip, int take, CancellationToken cancellationToken)
    {
        await using var context = await Contexts.CreateDbContextAsync(cancellationToken);
        var clients = context.Set<ClientEntity>().AsNoTracking();
        if (!string.IsNullOrWhiteSpace(text))
        {
            var upper = text.Trim().ToUpperInvariant();
            clients = clients.Where(c => c.ClientId.ToUpper().Contains(upper) || c.ClientName!.ToUpper().Contains(upper));
        }

        var page = await clients.OrderBy(c => c.ClientId).PageAsync(skip, take, cancellationToken);
        return new PagedResult<Client>(page.Items.Select(c => c.ToModel()).ToList(), page.Total);
    }

    public async Task<Dictionary<string, string?>> NamesAsync(IReadOnlyCollection<string> ids, CancellationToken cancellationToken)
    {
        await using var context = await Contexts.CreateDbContextAsync(cancellationToken);
        return await context.Set<ClientEntity>().Where(c => ids.Contains(c.ClientId)).ToDictionaryAsync(c => c.ClientId, c => c.ClientName, StringComparer.Ordinal, cancellationToken);
    }

    public async Task<long> CountAsync(bool? enabled, CancellationToken cancellationToken)
    {
        await using var context = await Contexts.CreateDbContextAsync(cancellationToken);
        return await context.Set<ClientEntity>().LongCountAsync(c => enabled == null || c.Enabled == enabled, cancellationToken);
    }
}
