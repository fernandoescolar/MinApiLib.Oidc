// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Server.EntityFramework;

/// <summary>
/// The device codes, in the database.
/// </summary>
/// <typeparam name="TContext">The context with the tables of the server.</typeparam>
public class EfDeviceFlowStore<TContext> : IDeviceFlowStore
    where TContext : DbContext
{
    private readonly IDbContextFactory<TContext> _contexts;
    private readonly IPersistentGrantSerializer _serializer;

    /// <summary>
    /// Initializes a new instance of the <see cref="EfDeviceFlowStore{TContext}"/> class.
    /// </summary>
    public EfDeviceFlowStore(IDbContextFactory<TContext> contexts, IPersistentGrantSerializer serializer)
    {
        _contexts = contexts;
        _serializer = serializer;
    }

    /// <inheritdoc />
    public async Task StoreDeviceAuthorizationAsync(string deviceCode, string userCode, DeviceCode data)
    {
        ArgumentNullException.ThrowIfNull(deviceCode);
        ArgumentNullException.ThrowIfNull(userCode);
        ArgumentNullException.ThrowIfNull(data);

        await using var context = await _contexts.CreateDbContextAsync();
        context.Add(ToEntity(deviceCode, userCode, data));
        await context.SaveChangesAsync();
    }

    /// <inheritdoc />
    public async Task<DeviceCode?> FindByUserCodeAsync(string userCode)
    {
        ArgumentNullException.ThrowIfNull(userCode);
        await using var context = await _contexts.CreateDbContextAsync();
        return ToModel(await context.Set<DeviceFlowEntity>().AsNoTracking().FirstOrDefaultAsync(d => d.UserCode == userCode));
    }

    /// <inheritdoc />
    public async Task<DeviceCode?> FindByDeviceCodeAsync(string deviceCode)
    {
        ArgumentNullException.ThrowIfNull(deviceCode);
        await using var context = await _contexts.CreateDbContextAsync();
        return ToModel(await context.Set<DeviceFlowEntity>().AsNoTracking().FirstOrDefaultAsync(d => d.Id == deviceCode));
    }

    /// <inheritdoc />
    public async Task UpdateByUserCodeAsync(string userCode, DeviceCode data)
    {
        ArgumentNullException.ThrowIfNull(userCode);
        ArgumentNullException.ThrowIfNull(data);

        await using var context = await _contexts.CreateDbContextAsync();
        var existing = await context.Set<DeviceFlowEntity>().FirstOrDefaultAsync(d => d.UserCode == userCode)
            ?? throw new InvalidOperationException("No device code exists for this user code.");
        context.Entry(existing).CurrentValues.SetValues(ToEntity(existing.Id, userCode, data));
        await context.SaveChangesAsync();
    }

    /// <inheritdoc />
    public async Task RemoveByDeviceCodeAsync(string deviceCode)
    {
        ArgumentNullException.ThrowIfNull(deviceCode);
        await using var context = await _contexts.CreateDbContextAsync();
        await context.Set<DeviceFlowEntity>().Where(d => d.Id == deviceCode).ExecuteDeleteAsync();
    }

    private DeviceFlowEntity ToEntity(string deviceCode, string userCode, DeviceCode data) => new()
    {
        Id = deviceCode,
        UserCode = userCode,
        SubjectId = data.Subject?.FindFirst(JwtClaimTypes.Subject)?.Value,
        SessionId = data.SessionId,
        ClientId = data.ClientId,
        Description = data.Description,
        CreationTime = data.CreationTime,
        Expiration = data.CreationTime.AddSeconds(data.Lifetime),
        Data = _serializer.Serialize(data)
    };

    private DeviceCode? ToModel(DeviceFlowEntity? entity)
        => entity == null ? null : _serializer.Deserialize<DeviceCode>(entity.Data);
}
