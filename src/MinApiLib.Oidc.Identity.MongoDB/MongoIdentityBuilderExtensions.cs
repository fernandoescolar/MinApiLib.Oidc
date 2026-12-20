// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Registers the MongoDB stores of ASP.NET Core Identity.
/// </summary>
public static class MongoIdentityBuilderExtensions
{
    /// <summary>
    /// Stores the users and the roles in MongoDB.
    /// </summary>
    /// <typeparam name="TUser">The user type: <see cref="MongoIdentityUser"/> or a type derived from it.</typeparam>
    /// <typeparam name="TRole">The role type: <see cref="MongoIdentityRole"/> or a type derived from it.</typeparam>
    /// <param name="builder">The Identity builder.</param>
    /// <param name="configure">Configures the connection, the database and the collections.</param>
    /// <returns>The builder.</returns>
    /// <example>
    /// <code>
    /// builder.Services.AddIdentityCore&lt;MongoIdentityUser&gt;()
    ///     .AddRoles&lt;MongoIdentityRole&gt;()
    ///     .AddMongoStores&lt;MongoIdentityUser, MongoIdentityRole&gt;(options =&gt;
    ///     {
    ///         options.ConnectionString = builder.Configuration.GetConnectionString("Mongo");
    ///         options.DatabaseName = "login";
    ///     });
    /// </code>
    /// </example>
    public static IdentityBuilder AddMongoStores<TUser, TRole>(this IdentityBuilder builder, Action<MongoIdentityOptions>? configure = null)
        where TUser : MongoIdentityUser
        where TRole : MongoIdentityRole
    {
        ArgumentNullException.ThrowIfNull(builder);

        var options = new MongoIdentityOptions();
        configure?.Invoke(options);

        var services = builder.Services;
        if (!string.IsNullOrWhiteSpace(options.ConnectionString))
        {
            services.TryAddSingleton<IMongoClient>(new MongoClient(options.ConnectionString));
        }

        services.AddDataProtection();
        services.TryAddSingleton(options);
        services.TryAddSingleton(sp =>
        {
            var client = sp.GetService<IMongoClient>()
                ?? throw new InvalidOperationException("No MongoDB connection: set MongoIdentityOptions.ConnectionString or register an IMongoClient.");
            return new MongoIdentityCollections<TUser, TRole>(client.GetDatabase(options.DatabaseName), options);
        });

        builder.AddUserStore<MongoUserStore<TUser, TRole>>();
        services.TryAddScoped<IRoleStore<TRole>>(sp => new MongoRoleStore<TRole>(sp.GetRequiredService<MongoIdentityCollections<TUser, TRole>>().Roles));

        if (options.CreateIndexes)
        {
            services.AddHostedService<MongoIdentityIndexInitializer<TUser, TRole>>();
        }

        return builder;
    }
}
