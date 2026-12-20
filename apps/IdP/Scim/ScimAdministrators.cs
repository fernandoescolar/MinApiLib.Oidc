// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Scim;

/// <summary>
/// Keeps the administrators out of the reach of the SCIM tokens. A token is in the configuration of another system: if
/// it leaks, it must not be a way to become an administrator. <c>IdP:Scim:AllowAdministrators</c> lifts it, and the access
/// token of an administrator can do what the administrator can.
/// </summary>
public sealed class ScimAdministrators(AdminAccess access, IOptions<IdPOptions> options)
{
    /// <summary>Refuses to change or delete a user that is an administrator, directly or through a group.</summary>
    public async Task CheckAsync(ScimContext context, IdPUser user, CancellationToken cancellationToken)
    {
        if (IsLimited(context) && await access.IsAdminAsync(user, cancellationToken))
        {
            throw Refused();
        }
    }

    /// <summary>Refuses the role itself, for a user or a group.</summary>
    public void Check(ScimContext context, IEnumerable<string> roles)
    {
        if (IsLimited(context) && roles.Contains(ApiAuth.AdminRole, StringComparer.OrdinalIgnoreCase))
        {
            throw Refused();
        }
    }

    private bool IsLimited(ScimContext context)
        => !options.Value.Scim.AllowAdministrators && context.Http.User.Identity?.AuthenticationType == ScimTokenAuthenticator.Scheme;

    private static ScimException Refused()
        => new(StatusCodes.Status403Forbidden, "A SCIM token cannot manage administrators. Set IdP:Scim:AllowAdministrators to allow it.");
}
