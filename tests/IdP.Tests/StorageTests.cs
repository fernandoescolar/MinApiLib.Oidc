// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests;

public sealed class StorageTests(IdPFixture fixture)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData(null, null, null, StorageProvider.Sqlite)]
    [InlineData(null, "mongodb://db", null, StorageProvider.MongoDB)]
    [InlineData(null, null, "Host=db", StorageProvider.PostgreSql)]
    [InlineData(null, "mongodb://db", "Host=db", StorageProvider.MongoDB)]
    [InlineData(StorageProvider.PostgreSql, "mongodb://db", "Host=db", StorageProvider.PostgreSql)]
    [InlineData(StorageProvider.InMemory, "mongodb://db", null, StorageProvider.InMemory)]
    public void The_provider_comes_from_the_setting_or_from_the_connection_strings(StorageProvider? setting, string? mongo, string? postgres, StorageProvider expected)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:Mongo"] = mongo, ["ConnectionStrings:Postgres"] = postgres })
            .Build();

        Assert.Equal(expected, StorageFactory.Provider(configuration, new IdPOptions { Storage = { Provider = setting } }));
    }

    [Fact]
    public void A_provider_without_its_connection_string_says_which_one_is_missing()
    {
        var error = Assert.Throws<InvalidOperationException>(
            () => StorageFactory.Create(new ConfigurationBuilder().Build(), new IdPOptions { Storage = { Provider = StorageProvider.PostgreSql } }, Path.GetTempPath()));

        Assert.Contains("ConnectionStrings:Postgres", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void The_fixture_runs_on_the_database_of_the_project()
        => Assert.Equal(IdPFixture.Storage == StorageProvider.MongoDB ? "MongoIdPDatabase" : "EfIdPDatabase", fixture.Db.GetType().Name);

    [Fact]
    public async Task The_migrations_have_every_change_of_the_model()
    {
        Assert.SkipWhen(IdPFixture.Storage == StorageProvider.MongoDB, "MongoDB has no migrations.");
        await using var context = await fixture.Factory.Services.GetRequiredService<IDbContextFactory<IdPDbContext>>().CreateDbContextAsync(Ct);

        Assert.False(context.Database.HasPendingModelChanges());
    }

    [Fact]
    public async Task Runs_in_memory_without_any_database()
    {
        Assert.SkipUnless(IdPFixture.Storage == StorageProvider.Sqlite, "Checked once, with SQLite.");
        await using var factory = fixture.Factory.WithWebHostBuilder(builder => builder.UseSetting("IdP:Storage:Provider", "InMemory"));
        using var browser = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        Assert.Equal(HttpStatusCode.OK, (await browser.Get("/health")).StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await Browser.SignInAsync(browser, IdPFixture.AdminUserName, IdPFixture.AdminPassword)).StatusCode);
        Assert.NotSame(fixture.Db, factory.Services.GetRequiredService<IIdPDatabase>());
    }

    [Fact]
    public async Task A_taken_name_is_a_duplicate_key()
    {
        var name = "group-" + Guid.NewGuid().ToString("N");
        await fixture.Db.Groups.InsertAsync(new IdPGroup { Name = name }, Ct);
        var other = new IdPGroup { Name = name + "-2" };
        await fixture.Db.Groups.InsertAsync(other, Ct);

        await Assert.ThrowsAsync<DuplicateKeyException>(() => fixture.Db.Groups.InsertAsync(new IdPGroup { Name = name }, Ct));
        other.Name = name;
        await Assert.ThrowsAsync<DuplicateKeyException>(() => fixture.Db.Groups.ReplaceAsync(other, Ct));
    }

    [Fact]
    public async Task Replacing_a_deleted_item_does_not_bring_it_back()
    {
        var group = new IdPGroup { Name = "group-" + Guid.NewGuid().ToString("N") };
        await fixture.Db.Groups.InsertAsync(group, Ct);
        Assert.Equal(1, await fixture.Db.Groups.DeleteAsync(g => g.Id == group.Id, Ct));

        await fixture.Db.Groups.ReplaceAsync(group, Ct);

        Assert.Null(await fixture.Db.Groups.FindAsync(g => g.Id == group.Id, Ct));
    }

    [Fact]
    public async Task Searches_ignore_the_case_of_any_letter_and_take_the_text_literally()
    {
        var unique = Guid.NewGuid().ToString("N")[..8];
        using var scope = fixture.Factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<IdPUser>>();
        Assert.True((await users.CreateAsync(new IdPUser { UserName = "alvaro-" + unique, FirstName = "Álvaro " + unique })).Succeeded);

        Assert.Single((await fixture.Db.Users.SearchAsync(new UserSearch("áLVARO " + unique), 0, 10, Ct)).Items);
        Assert.Empty((await fixture.Db.Users.SearchAsync(new UserSearch("%" + unique), 0, 10, Ct)).Items);
        Assert.Empty((await fixture.Db.Users.SearchAsync(new UserSearch(".*" + unique), 0, 10, Ct)).Items);
    }
}
