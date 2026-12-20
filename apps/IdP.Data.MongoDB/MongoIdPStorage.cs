// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Data.MongoDB;

/// <summary>Everything in one MongoDB database.</summary>
public sealed class MongoIdPStorage(MongoStorageOptions options) : IdPStorage
{
    public override void AddDatabase(IServiceCollection services)
    {
        services.AddSingleton(options);
        services.AddSingleton<IMongoClient>(new MongoClient(options.ConnectionString));
        services.AddSingleton(sp => new IdPMongoContext(sp.GetRequiredService<IMongoClient>().GetDatabase(options.Database)));
        services.AddSingleton<IIdPDatabase, MongoIdPDatabase>();
        services.AddSingleton<IScimDirectory, MongoScimDirectory>();
        services.AddSingleton<IXmlRepository>(sp => new MongoXmlRepository(sp.GetRequiredService<IdPMongoContext>().DataProtectionKeys));
    }

    public override void AddServerStores(IOidcServerBuilder builder)
        => builder.AddMongoStores(stores =>
        {
            stores.DatabaseName = options.Database;
            // Refresh tokens and consents go to MongoDB in bulk writes, at most a second later. Codes and reference
            // tokens, which another instance may read at once, are written as usual.
            stores.GrantWriteBatching.Enabled = true;
        });

    public override void AddIdentityStores(IdentityBuilder builder)
        => builder.AddMongoStores<IdPUser, IdPRole>(stores =>
        {
            stores.DatabaseName = options.Database;
            stores.AuthenticatorKeyProtectionPurpose = AuthenticatorKeyPurpose;
        });
}
