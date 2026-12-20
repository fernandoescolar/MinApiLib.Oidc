// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Ldap;

/// <summary>
/// Who can bind to the LDAP server: the applications that have an account, and the users when
/// <see cref="IdPOptions.LdapOptions.AllowUsers"/> says so.
/// </summary>
public sealed class LdapAccountAuthenticator(IIdPDatabase db, UserManager<IdPUser> users, DirectoryUsers directories, LdapNames names, IEventService events, IOptions<IdPOptions> options)
    : ILdapAuthenticator
{
    /// <summary>The prefix of the generated passwords, so they are recognizable in configuration.</summary>
    public const string Prefix = "ldap_";

    public static string Generate() => Prefix + Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));

    public static string Hash(string password) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(password)));

    public async ValueTask<LdapIdentity?> AuthenticateAsync(LdapCredentials credentials, CancellationToken cancellationToken)
    {
        if (names.ServiceOf(credentials.Dn) is { } service)
        {
            return await AuthenticateServiceAsync(service, credentials.Password, cancellationToken);
        }

        return options.Value.Ldap.AllowUsers && names.UserOf(credentials.Dn) is { } userName
            ? await AuthenticateUserAsync(userName, credentials, cancellationToken)
            : null;
    }

    public async ValueTask<bool> IsValidAsync(LdapIdentity identity, CancellationToken cancellationToken)
    {
        var dn = DistinguishedName.Parse(identity.Dn);
        if (names.ServiceOf(dn) is { } service)
        {
            return await db.LdapAccounts.FindAsync(a => a.Name == service, cancellationToken) is { IsExpired: false };
        }

        return names.UserOf(dn) is { } userName && await users.FindByNameAsync(userName) is { Enabled: true, TwoFactorEnabled: false };
    }

    private async Task<LdapIdentity?> AuthenticateServiceAsync(string service, string password, CancellationToken cancellationToken)
    {
        var name = service.ToLowerInvariant();
        var account = await db.LdapAccounts.FindAsync(a => a.Name == name, cancellationToken);
        if (account == null || account.IsExpired || !CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(Hash(password)), Encoding.ASCII.GetBytes(account.Hash)))
        {
            return null;
        }

        var now = DateTime.UtcNow;
        if (account.LastUsedAt == null || now - account.LastUsedAt > TimeSpan.FromMinutes(1))
        {
            account.LastUsedAt = now;
            await db.LdapAccounts.ReplaceAsync(account, cancellationToken);
        }

        return new LdapIdentity(names.Service(account.Name));
    }

    // The rules of the login page, and its lockout: guessing here locks the account there.
    private async Task<LdapIdentity?> AuthenticateUserAsync(string userName, LdapCredentials credentials, CancellationToken cancellationToken)
    {
        var user = await users.FindByNameAsync(userName);
        var refusal = user switch
        {
            null => "invalid credentials",
            { Enabled: false } => "account disabled",
            { TwoFactorEnabled: true } => "second factor needed",
            { EmailConfirmed: false } when options.Value.Registration.RequireEmailVerification => "e-mail not verified",
            _ when await users.IsLockedOutAsync(user) => "locked out",
            _ => null
        };
        if (refusal == null)
        {
            var outcome = user!.Directory != null
                ? await directories.SignInAsync(user, credentials.Password, cancellationToken)
                : await users.CheckPasswordAsync(user, credentials.Password) ? DirectoryOutcome.Success : DirectoryOutcome.WrongPassword;
            switch (outcome)
            {
                case DirectoryOutcome.Success:
                    if (user.AccessFailedCount > 0)
                    {
                        await users.ResetAccessFailedCountAsync(user);
                    }

                    return new LdapIdentity(names.User(user.UserName), OnlyOwnEntry: true);
                case DirectoryOutcome.WrongPassword:
                    await users.AccessFailedAsync(user);
                    refusal = "invalid credentials";
                    break;
                case DirectoryOutcome.Unavailable:
                    throw new LdapException(LdapResultCode.Unavailable);
                default:
                    refusal = "directory user refused";
                    break;
            }
        }

        // The client always gets the same answer: the reason is for the administrator.
        await events.RaiseAsync(new UserLoginFailureEvent(userName, $"LDAP from {credentials.RemoteAddress}: {refusal}"));
        return null;
    }
}
