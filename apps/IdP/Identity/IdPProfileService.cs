// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Identity;

/// <summary>
/// The claims of the identity provider's users: those of <see cref="IdentityProfileService{TUser}"/>, with the full
/// name, the roles of the user's groups, the groups and the profile attributes, which never take the place of another
/// claim. A disabled user is not active.
/// </summary>
public sealed class IdPProfileService(UserManager<IdPUser> users, IIdPDatabase db, ILogger<IdentityProfileService<IdPUser>> logger)
    : IdentityProfileService<IdPUser>(users, logger)
{
    public override async Task<bool> IsUserActiveAsync(IdPUser user)
        => user.Enabled && await base.IsUserActiveAsync(user);

    public override Task<string?> GetDisplayNameAsync(IdPUser user) => Task.FromResult<string?>(user.DisplayName);

    /// <summary>The effective roles: the user's and those of its groups.</summary>
    public override async Task<IEnumerable<string>> GetRolesAsync(IdPUser user)
        => user.EffectiveRoles(await db.GroupsOfAsync(user, CancellationToken.None));

    public override async Task<List<Claim>> GetClaimsAsync(IdPUser user)
    {
        var claims = await base.GetClaimsAsync(user);
        claims.Add(new Claim(JwtClaimTypes.UpdatedAt, new DateTimeOffset(user.UpdatedAt).ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture), ClaimValueTypes.Integer64));

        if (!string.IsNullOrWhiteSpace(user.FirstName))
        {
            claims.Add(new Claim(JwtClaimTypes.GivenName, user.FirstName));
        }

        if (!string.IsNullOrWhiteSpace(user.LastName))
        {
            claims.Add(new Claim(JwtClaimTypes.FamilyName, user.LastName));
        }

        foreach (var group in await db.GroupsOfAsync(user, CancellationToken.None))
        {
            claims.Add(new Claim(IdPClaimTypes.Groups, group.Name));
        }

        foreach (var (type, value) in user.Attributes.Where(a => !string.IsNullOrWhiteSpace(a.Value) && !ProfileAttributes.IsReserved(a.Key)))
        {
            claims.Add(new Claim(type, value));
        }

        return claims;
    }
}
