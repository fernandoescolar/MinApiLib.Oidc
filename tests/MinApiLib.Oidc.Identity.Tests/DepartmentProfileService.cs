// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Identity.Tests;

/// <summary>
/// A profile service of an application: it adds the department and treats the "gone" department as inactive.
/// </summary>
public sealed class DepartmentProfileService(UserManager<TestUser> users, ILogger<IdentityProfileService<TestUser>> logger)
    : IdentityProfileService<TestUser>(users, logger)
{
    public override async Task<List<Claim>> GetClaimsAsync(TestUser user)
    {
        var claims = await base.GetClaimsAsync(user);
        if (user.Department != null)
        {
            claims.Add(new Claim("department", user.Department));
        }

        return claims;
    }

    public override Task<string?> GetDisplayNameAsync(TestUser user) => Task.FromResult<string?>(user.UserName.ToUpperInvariant());

    public override async Task<bool> IsUserActiveAsync(TestUser user)
        => user.Department != "gone" && await base.IsUserActiveAsync(user);
}
