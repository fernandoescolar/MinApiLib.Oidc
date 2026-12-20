// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Scim.EntityFramework.Tests;

public sealed class ScimQueryFilterTests(PostgreSqlFixture postgres)
{
    private static readonly ScimQueryFilter<UserEntity> Filter = new(new ScimAttributeMap<UserEntity>()
        .Identifier("id", u => u.Id)
        .Identifier("externalId", u => u.ExternalId)
        .Text("userName", u => u.UserName, u => u.NormalizedUserName)
        .Text("emails", u => u.Email)
        .Text("emails.value", u => u.Email)
        .Implicit("emails.type")
        .Boolean("active", u => u.Enabled)
        .DateTime("meta.created", u => u.CreatedAt)
        .IdentifierList("groups", u => u.Groups)
        .TextList("roles", u => u.Roles)
        .Resolved("members", (_, _) => Task.FromResult<Expression<Func<UserEntity, bool>>>(u => u.Id == "3")));

    private static readonly UserEntity[] Users =
    [
        new() { Id = "1", UserName = "bjensen", NormalizedUserName = "BJENSEN", Email = "b.jensen@example.com", ExternalId = "abc", Enabled = true, CreatedAt = new(2024, 1, 2, 3, 4, 5, DateTimeKind.Utc), Groups = ["g1", "g2"] },
        new() { Id = "2", UserName = "jdoe", NormalizedUserName = "JDOE", Email = "jdoe@example.com", ExternalId = "def", CreatedAt = new(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc), Groups = ["g1"], Roles = ["Admin"] },
        new() { Id = "3", UserName = "Ken", NormalizedUserName = "KEN", Enabled = true }
    ];

    [Theory]
    [InlineData(DatabaseProvider.Sqlite, "userName eq \"BJensen\"", "1")]
    [InlineData(DatabaseProvider.Sqlite, "userName ne \"BJENSEN\"", "2,3")]
    [InlineData(DatabaseProvider.Sqlite, "externalId eq \"abc\"", "1")]
    [InlineData(DatabaseProvider.Sqlite, "externalId eq \"ABC\"", "")]
    [InlineData(DatabaseProvider.Sqlite, "externalId ne \"abc\"", "2,3")]
    [InlineData(DatabaseProvider.Sqlite, "id eq \"2\"", "2")]
    [InlineData(DatabaseProvider.Sqlite, "emails eq \"B.Jensen@Example.com\"", "1")]
    [InlineData(DatabaseProvider.Sqlite, "emails ne \"b.jensen@example.com\"", "2,3")]
    [InlineData(DatabaseProvider.Sqlite, "emails.value co \"EXAMPLE\"", "1,2")]
    [InlineData(DatabaseProvider.Sqlite, "not (emails co \"example\")", "3")]
    [InlineData(DatabaseProvider.Sqlite, "userName sw \"J\"", "2")]
    [InlineData(DatabaseProvider.Sqlite, "userName ew \"n\"", "1,3")]
    [InlineData(DatabaseProvider.Sqlite, "active eq true", "1,3")]
    [InlineData(DatabaseProvider.Sqlite, "active eq \"False\"", "2")]
    [InlineData(DatabaseProvider.Sqlite, "active pr", "1,2,3")]
    [InlineData(DatabaseProvider.Sqlite, "emails pr", "1,2")]
    [InlineData(DatabaseProvider.Sqlite, "meta.created gt \"2024-01-02T03:04:05Z\"", "2")]
    [InlineData(DatabaseProvider.Sqlite, "meta.created le \"2024-01-02T03:04:05Z\"", "1")]
    [InlineData(DatabaseProvider.Sqlite, "meta.created pr", "1,2")]
    [InlineData(DatabaseProvider.Sqlite, "groups eq \"g1\"", "1,2")]
    [InlineData(DatabaseProvider.Sqlite, "groups ne \"g1\"", "3")]
    [InlineData(DatabaseProvider.Sqlite, "roles eq \"ADMIN\"", "2")]
    [InlineData(DatabaseProvider.Sqlite, "members eq \"u1\"", "3")]
    [InlineData(DatabaseProvider.Sqlite, "emails[type eq \"work\" and value co \"jensen\"]", "1")]
    [InlineData(DatabaseProvider.Sqlite, "userName gt \"carl\"", "2,3")]
    [InlineData(DatabaseProvider.Sqlite, "userName eq \"bjensen\" and active eq true", "1")]
    [InlineData(DatabaseProvider.Sqlite, "userName eq \"jdoe\" or externalId eq \"abc\"", "1,2")]
    [InlineData(DatabaseProvider.Sqlite, "not (active eq true)", "2")]
    [InlineData(DatabaseProvider.PostgreSql, "userName eq \"BJensen\"", "1")]
    [InlineData(DatabaseProvider.PostgreSql, "userName ne \"BJENSEN\"", "2,3")]
    [InlineData(DatabaseProvider.PostgreSql, "externalId eq \"abc\"", "1")]
    [InlineData(DatabaseProvider.PostgreSql, "externalId eq \"ABC\"", "")]
    [InlineData(DatabaseProvider.PostgreSql, "externalId ne \"abc\"", "2,3")]
    [InlineData(DatabaseProvider.PostgreSql, "id eq \"2\"", "2")]
    [InlineData(DatabaseProvider.PostgreSql, "emails eq \"B.Jensen@Example.com\"", "1")]
    [InlineData(DatabaseProvider.PostgreSql, "emails ne \"b.jensen@example.com\"", "2,3")]
    [InlineData(DatabaseProvider.PostgreSql, "emails.value co \"EXAMPLE\"", "1,2")]
    [InlineData(DatabaseProvider.PostgreSql, "not (emails co \"example\")", "3")]
    [InlineData(DatabaseProvider.PostgreSql, "userName sw \"J\"", "2")]
    [InlineData(DatabaseProvider.PostgreSql, "userName ew \"n\"", "1,3")]
    [InlineData(DatabaseProvider.PostgreSql, "active eq true", "1,3")]
    [InlineData(DatabaseProvider.PostgreSql, "active eq \"False\"", "2")]
    [InlineData(DatabaseProvider.PostgreSql, "active pr", "1,2,3")]
    [InlineData(DatabaseProvider.PostgreSql, "emails pr", "1,2")]
    [InlineData(DatabaseProvider.PostgreSql, "meta.created gt \"2024-01-02T03:04:05Z\"", "2")]
    [InlineData(DatabaseProvider.PostgreSql, "meta.created le \"2024-01-02T03:04:05Z\"", "1")]
    [InlineData(DatabaseProvider.PostgreSql, "meta.created pr", "1,2")]
    [InlineData(DatabaseProvider.PostgreSql, "groups eq \"g1\"", "1,2")]
    [InlineData(DatabaseProvider.PostgreSql, "groups ne \"g1\"", "3")]
    [InlineData(DatabaseProvider.PostgreSql, "roles eq \"ADMIN\"", "2")]
    [InlineData(DatabaseProvider.PostgreSql, "members eq \"u1\"", "3")]
    [InlineData(DatabaseProvider.PostgreSql, "emails[type eq \"work\" and value co \"jensen\"]", "1")]
    [InlineData(DatabaseProvider.PostgreSql, "userName gt \"carl\"", "2,3")]
    [InlineData(DatabaseProvider.PostgreSql, "userName eq \"bjensen\" and active eq true", "1")]
    [InlineData(DatabaseProvider.PostgreSql, "userName eq \"jdoe\" or externalId eq \"abc\"", "1,2")]
    [InlineData(DatabaseProvider.PostgreSql, "not (active eq true)", "2")]
    public async Task Filters_in_the_database(DatabaseProvider provider, string filter, string expected)
    {
        await using var database = await SeedAsync(provider);
        await using var context = database.CreateDbContext();
        var query = new ScimQuery(ScimFilter.Parse(filter), 1, 10, null, false, ScimAttributeSelection.All);

        var found = await Filter.Sort(await Filter.ApplyAsync(context.Users, query, Cancellation), query, u => u.Id).Select(u => u.Id).ToListAsync(Cancellation);

        Assert.Equal(expected, string.Join(',', found));
    }

    [Theory]
    [InlineData("title eq \"x\"")]
    [InlineData("active co \"tr\"")]
    [InlineData("active gt true")]
    [InlineData("active eq \"maybe\"")]
    [InlineData("meta.created gt \"yesterday\"")]
    public async Task Rejects_unknown_attributes_and_operators_that_do_not_apply(string filter)
    {
        var error = await Assert.ThrowsAsync<ScimException>(() => Filter.TranslateAsync(ScimFilter.Parse(filter), Cancellation));

        Assert.Equal(400, error.Status);
        Assert.Equal(ScimTypes.InvalidFilter, error.ScimType);
    }

    [Theory]
    [InlineData(DatabaseProvider.Sqlite)]
    [InlineData(DatabaseProvider.PostgreSql)]
    public async Task Sorts_by_the_mapped_property_or_rejects_the_attribute(DatabaseProvider provider)
    {
        await using var database = await SeedAsync(provider);
        await using var context = database.CreateDbContext();

        Assert.Equal(["3", "2", "1"], await Filter.Sort(context.Users, Sort("userName", descending: true), u => u.Id).Select(u => u.Id).ToListAsync(Cancellation));
        Assert.Equal(["1", "2", "3"], await Filter.Sort(context.Users, Sort(null, descending: false), u => u.Id).Select(u => u.Id).ToListAsync(Cancellation));
        foreach (var attribute in new[] { "title", "emails.type", "groups", "members" })
        {
            Assert.Equal(ScimTypes.InvalidValue, Assert.Throws<ScimException>(() => Filter.Sort(context.Users, Sort(attribute, false), u => u.Id)).ScimType);
        }
    }

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    private static ScimQuery Sort(string? sortBy, bool descending) => new(null, 1, 10, sortBy, descending, ScimAttributeSelection.All);

    private async Task<TestDatabase<ScimTestContext>> SeedAsync(DatabaseProvider provider)
    {
        var database = await postgres.CreateAsync<ScimTestContext>(provider);
        await using var context = database.CreateDbContext();
        context.AddRange(Users);
        await context.SaveChangesAsync(Cancellation);
        return database;
    }
}
