// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Data.EntityFramework;

/// <summary>Translates the SCIM filters into SQL. The attributes of each map are the ones a filter or a sort can use.</summary>
internal sealed class EfScimDirectory(IDbContextFactory<IdPDbContext> contexts) : IScimDirectory
{
    private static readonly ScimQueryFilter<IdPUser> Users = new(new ScimAttributeMap<IdPUser>()
        .Identifier("id", u => u.Id)
        .Identifier("externalId", u => u.ExternalId)
        .Text("userName", u => u.UserName, u => u.NormalizedUserName)
        .Text("emails", u => u.Email, u => u.NormalizedEmail)
        .Text("emails.value", u => u.Email, u => u.NormalizedEmail)
        .Implicit("emails.type")
        .Implicit("emails.primary")
        .Text("phoneNumbers", u => u.PhoneNumber)
        .Text("phoneNumbers.value", u => u.PhoneNumber)
        .Implicit("phoneNumbers.type")
        .Implicit("phoneNumbers.primary")
        .Text("name.givenName", u => u.FirstName)
        .Text("name.familyName", u => u.LastName)
        .Boolean("active", u => u.Enabled)
        .IdentifierList("groups", u => u.Groups)
        .IdentifierList("groups.value", u => u.Groups)
        .TextList("roles", u => u.Roles)
        .TextList("roles.value", u => u.Roles)
        .DateTime("meta.created", u => u.CreatedAt)
        .DateTime("meta.lastModified", u => u.UpdatedAt)
        .Text("nickName", u => IdPDbContext.Attribute(u.Attributes, "nickname"))
        .Text("profileUrl", u => IdPDbContext.Attribute(u.Attributes, "profile"))
        .Text("title", u => IdPDbContext.Attribute(u.Attributes, "title"))
        .Text("userType", u => IdPDbContext.Attribute(u.Attributes, "userType"))
        .Text("preferredLanguage", u => IdPDbContext.Attribute(u.Attributes, "preferredLanguage"))
        .Text("locale", u => IdPDbContext.Attribute(u.Attributes, "locale"))
        .Text("timezone", u => IdPDbContext.Attribute(u.Attributes, "zoneinfo"))
        .Text("employeeNumber", u => IdPDbContext.Attribute(u.Attributes, "employeeNumber"))
        .Text("costCenter", u => IdPDbContext.Attribute(u.Attributes, "costCenter"))
        .Text("organization", u => IdPDbContext.Attribute(u.Attributes, "organization"))
        .Text("division", u => IdPDbContext.Attribute(u.Attributes, "division"))
        .Text("department", u => IdPDbContext.Attribute(u.Attributes, "department"))
        .Identifier("manager", u => IdPDbContext.Attribute(u.Attributes, "manager"))
        .Identifier("manager.value", u => IdPDbContext.Attribute(u.Attributes, "manager")));

    private readonly ScimQueryFilter<IdPGroup> _groups = new(new ScimAttributeMap<IdPGroup>()
        .Identifier("id", g => g.Id)
        .Identifier("externalId", g => g.ExternalId)
        .Text("displayName", g => g.Name)
        .DateTime("meta.created", g => g.CreatedAt)
        .DateTime("meta.lastModified", g => g.UpdatedAt)
        .Resolved("members", (comparison, ct) => MembersAsync(contexts, comparison, ct))
        .Resolved("members.value", (comparison, ct) => MembersAsync(contexts, comparison, ct))
        .Implicit("members.type")
        .Implicit("members.display"));

    public async Task<PagedResult<IdPUser>> SearchUsersAsync(ScimQuery query, CancellationToken cancellationToken)
    {
        await using var context = await contexts.CreateDbContextAsync(cancellationToken);
        var users = await Users.ApplyAsync(context.Users.AsNoTracking().AsSplitQuery(), query, cancellationToken);
        return await Users.Sort(users, query, u => u.NormalizedUserName).ThenBy(u => u.Id).PageAsync(query.Skip, query.Count, cancellationToken);
    }

    public async Task<PagedResult<IdPGroup>> SearchGroupsAsync(ScimQuery query, CancellationToken cancellationToken)
    {
        await using var context = await contexts.CreateDbContextAsync(cancellationToken);
        var groups = await _groups.ApplyAsync(context.Groups.AsNoTracking(), query, cancellationToken);
        return await _groups.Sort(groups, query, g => g.Name).ThenBy(g => g.Id).PageAsync(query.Skip, query.Count, cancellationToken);
    }

    /// <summary><c>members eq "userId"</c>: the groups of that user.</summary>
    private static async Task<Expression<Func<IdPGroup, bool>>> MembersAsync(IDbContextFactory<IdPDbContext> contexts, ScimComparison comparison, CancellationToken cancellationToken)
    {
        if (!comparison.Operator.Equals(ScimOperators.Equal, StringComparison.OrdinalIgnoreCase) || comparison.Value is not JsonValue value || !value.TryGetValue<string>(out var userId))
        {
            throw new ScimException(StatusCodes.Status400BadRequest, "members can only be compared with eq and a user id.", ScimTypes.InvalidFilter);
        }

        await using var context = await contexts.CreateDbContextAsync(cancellationToken);
        var groups = await context.Users.Where(u => u.Id == userId).Select(u => u.Groups).SingleOrDefaultAsync(cancellationToken) ?? [];
        return group => groups.Contains(group.Id);
    }
}
