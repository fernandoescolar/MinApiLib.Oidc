// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Identity;

/// <summary>
/// Finds the user that an assertion of a trusted issuer names (RFC 7523) with the <see cref="UserManager{TUser}"/>: by
/// subject id, user name or external login, as <see cref="TrustedIssuer.SubjectType"/> says.
/// </summary>
/// <typeparam name="TUser">The user type.</typeparam>
public class IdentityJwtBearerSubjectResolver<TUser> : IJwtBearerSubjectResolver
    where TUser : class
{
    /// <summary>
    /// Initializes a new instance of the <see cref="IdentityJwtBearerSubjectResolver{TUser}"/> class.
    /// </summary>
    public IdentityJwtBearerSubjectResolver(UserManager<TUser> users)
    {
        ArgumentNullException.ThrowIfNull(users);
        Users = users;
    }

    /// <summary>
    /// The user manager.
    /// </summary>
    protected UserManager<TUser> Users { get; }

    /// <inheritdoc />
    public virtual async Task<string?> ResolveAsync(TrustedIssuer issuer, string subject, IReadOnlyCollection<Claim> claims, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(issuer);
        ArgumentException.ThrowIfNullOrEmpty(subject);

        var user = issuer.SubjectType switch
        {
            TrustedIssuerSubjectType.SubjectId => await Users.FindByIdAsync(subject).ConfigureAwait(false),
            TrustedIssuerSubjectType.UserName => await Users.FindByNameAsync(subject).ConfigureAwait(false),
            TrustedIssuerSubjectType.ExternalLogin when !string.IsNullOrEmpty(issuer.ExternalLoginProvider)
                => await Users.FindByLoginAsync(issuer.ExternalLoginProvider, subject).ConfigureAwait(false),
            _ => null
        };

        return user == null ? null : await Users.GetUserIdAsync(user).ConfigureAwait(false);
    }
}
