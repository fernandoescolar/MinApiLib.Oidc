// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Data.MongoDB;

/// <summary>Translates the SCIM filters into MongoDB queries. The attributes of each map are the ones a filter or a sort can use.</summary>
internal sealed class MongoScimDirectory(IdPMongoContext db) : IScimDirectory
{
    private static readonly ScimMongoFilter<IdPUser> Users = new(new Dictionary<string, ScimAttributeMap<IdPUser>>(StringComparer.OrdinalIgnoreCase)
    {
        ["id"] = new("_id", ScimAttributeKind.Identifier),
        ["externalId"] = new("ExternalId", ScimAttributeKind.Identifier),
        ["userName"] = new("UserName", ScimAttributeKind.Text, "NormalizedUserName"),
        ["emails"] = new("Email", ScimAttributeKind.Text, "NormalizedEmail"),
        ["emails.value"] = new("Email", ScimAttributeKind.Text, "NormalizedEmail"),
        ["emails.type"] = new("Email", ScimAttributeKind.Implicit),
        ["emails.primary"] = new("Email", ScimAttributeKind.Implicit),
        ["phoneNumbers"] = new("PhoneNumber", ScimAttributeKind.Text),
        ["phoneNumbers.value"] = new("PhoneNumber", ScimAttributeKind.Text),
        ["phoneNumbers.type"] = new("PhoneNumber", ScimAttributeKind.Implicit),
        ["phoneNumbers.primary"] = new("PhoneNumber", ScimAttributeKind.Implicit),
        ["name.givenName"] = new("FirstName", ScimAttributeKind.Text),
        ["name.familyName"] = new("LastName", ScimAttributeKind.Text),
        ["active"] = new("Enabled", ScimAttributeKind.Boolean),
        ["groups"] = new("Groups", ScimAttributeKind.Identifier),
        ["groups.value"] = new("Groups", ScimAttributeKind.Identifier),
        ["roles"] = new("Roles", ScimAttributeKind.Text),
        ["roles.value"] = new("Roles", ScimAttributeKind.Text),
        ["meta.created"] = new("CreatedAt", ScimAttributeKind.DateTime),
        ["meta.lastModified"] = new("UpdatedAt", ScimAttributeKind.DateTime),
        ["nickName"] = new("Attributes.nickname", ScimAttributeKind.Text),
        ["profileUrl"] = new("Attributes.profile", ScimAttributeKind.Text),
        ["title"] = new("Attributes.title", ScimAttributeKind.Text),
        ["userType"] = new("Attributes.userType", ScimAttributeKind.Text),
        ["preferredLanguage"] = new("Attributes.preferredLanguage", ScimAttributeKind.Text),
        ["locale"] = new("Attributes.locale", ScimAttributeKind.Text),
        ["timezone"] = new("Attributes.zoneinfo", ScimAttributeKind.Text),
        ["employeeNumber"] = new("Attributes.employeeNumber", ScimAttributeKind.Text),
        ["costCenter"] = new("Attributes.costCenter", ScimAttributeKind.Text),
        ["organization"] = new("Attributes.organization", ScimAttributeKind.Text),
        ["division"] = new("Attributes.division", ScimAttributeKind.Text),
        ["department"] = new("Attributes.department", ScimAttributeKind.Text),
        ["manager"] = new("Attributes.manager", ScimAttributeKind.Identifier),
        ["manager.value"] = new("Attributes.manager", ScimAttributeKind.Identifier)
    });

    private readonly ScimMongoFilter<IdPGroup> _groups = new(new Dictionary<string, ScimAttributeMap<IdPGroup>>(StringComparer.OrdinalIgnoreCase)
    {
        ["id"] = new("_id", ScimAttributeKind.Identifier),
        ["externalId"] = new("ExternalId", ScimAttributeKind.Identifier),
        ["displayName"] = new("Name", ScimAttributeKind.Text),
        ["meta.created"] = new("CreatedAt", ScimAttributeKind.DateTime),
        ["meta.lastModified"] = new("UpdatedAt", ScimAttributeKind.DateTime),
        ["members"] = new("Members", ScimAttributeKind.Identifier, Resolve: (comparison, ct) => MembersAsync(db, comparison, ct)),
        ["members.value"] = new("Members", ScimAttributeKind.Identifier, Resolve: (comparison, ct) => MembersAsync(db, comparison, ct)),
        ["members.type"] = new("Members", ScimAttributeKind.Implicit),
        ["members.display"] = new("Members", ScimAttributeKind.Implicit)
    });

    /// <summary><c>members eq "userId"</c>: the groups of that user.</summary>
    private static async Task<FilterDefinition<IdPGroup>> MembersAsync(IdPMongoContext db, ScimComparison comparison, CancellationToken cancellationToken)
    {
        if (!comparison.Operator.Equals(ScimOperators.Equal, StringComparison.OrdinalIgnoreCase) || comparison.Value is not JsonValue value || !value.TryGetValue<string>(out var userId))
        {
            throw new ScimException(StatusCodes.Status400BadRequest, "members can only be compared with eq and a user id.", ScimTypes.InvalidFilter);
        }

        var groups = await db.Users.Find(u => u.Id == userId).Project(u => u.Groups).FirstOrDefaultAsync(cancellationToken) ?? [];
        return Builders<IdPGroup>.Filter.In(g => g.Id, groups);
    }

    public async Task<PagedResult<IdPUser>> SearchUsersAsync(ScimQuery query, CancellationToken cancellationToken)
        => await db.Users.PageAsync(await Users.TranslateAsync(query, cancellationToken), Users.Sort(query, "NormalizedUserName"), query.Skip, query.Count, cancellationToken);

    public async Task<PagedResult<IdPGroup>> SearchGroupsAsync(ScimQuery query, CancellationToken cancellationToken)
        => await db.Groups.PageAsync(await _groups.TranslateAsync(query, cancellationToken), _groups.Sort(query, "Name"), query.Skip, query.Count, cancellationToken);
}
