// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Identity;

/// <summary>
/// The creation of the first administrator. It is pending while no user has the <c>admin</c> role, and whoever has a
/// setup code can do it: the one in <c>IdP:Setup:Code</c>, or one generated and written to the log, which only who runs
/// the server can read.
/// </summary>
public sealed class AdminSetup(IIdPDatabase db, IOptions<IdPOptions> options, TimeProvider time, ILogger<AdminSetup> logger) : IDisposable
{
    private const int MinimumLength = 8;

    // Without the letters and digits that look alike (I, L, O, U, 0, 1).
    private const string Alphabet = "ABCDEFGHJKMNPQRSTVWXYZ23456789";

    private readonly SemaphoreSlim _announcing = new(1, 1);
    private DateTime _announcedUntil;
    private volatile bool _done;

    /// <summary>Whether there is no administrator yet. Once there is one, the database is not asked again.</summary>
    public async Task<bool> IsPendingAsync(CancellationToken cancellationToken)
    {
        if (!_done && await db.Users.AnyAsync(u => u.Roles.Contains(ApiAuth.AdminRole), cancellationToken))
        {
            _done = true;
        }

        return !_done;
    }

    /// <summary>Writes a new code to the log, unless the one this instance wrote still works or the configuration has one.</summary>
    public async Task AnnounceAsync(CancellationToken cancellationToken)
    {
        if (options.Value.Setup.Code is { Length: > 0 } configured)
        {
            if (configured.Trim().Length < MinimumLength)
            {
                throw new InvalidOperationException($"IdP:Setup:Code needs at least {MinimumLength} characters.");
            }

            logger.LogWarning("There is no administrator yet. Create it at {Path} with the code in IdP:Setup:Code", PageRoutes.Setup);
            return;
        }

        await _announcing.WaitAsync(cancellationToken);
        try
        {
            var now = time.GetUtcNow().UtcDateTime;
            if (_announcedUntil > now)
            {
                return;
            }

            await db.SetupCodes.DeleteAsync(c => c.ExpiresAt <= now, cancellationToken);
            var code = RandomNumberGenerator.GetString(Alphabet, 12);
            var expires = now.AddMinutes(Math.Max(options.Value.Setup.CodeLifetimeMinutes, 1));
            await db.SetupCodes.InsertAsync(new SetupCodeDocument { Hash = Convert.ToBase64String(Hash(code)), ExpiresAt = expires }, cancellationToken);
            _announcedUntil = expires;
            logger.LogWarning("There is no administrator yet. Create it at {Path} with the setup code {Code}, valid until {Expires:u}",
                PageRoutes.Setup, $"{code[..4]}-{code[4..8]}-{code[8..]}", expires);
        }
        finally
        {
            _announcing.Release();
        }
    }

    /// <summary>
    /// Creates the administrator if the code is right; null when it is not. A code works once: it is taken before the user
    /// is created, and given back if Identity refuses the user.
    /// </summary>
    public async Task<IdentityResult?> CreateAsync(string? code, IdPUser user, string password, UserManager<IdPUser> users, CancellationToken cancellationToken)
    {
        var (accepted, taken) = await TakeAsync(code, cancellationToken);
        if (!accepted)
        {
            return null;
        }

        var created = false;
        try
        {
            user.Roles = [ApiAuth.AdminRole];
            var result = await users.CreateAsync(user, password);
            created = result.Succeeded;
            return result;
        }
        finally
        {
            // Not cancellable: the code would be lost, or the others would still be there.
            if (created)
            {
                _done = true;
                await db.SetupCodes.DeleteAsync(c => c.Id != string.Empty, CancellationToken.None);
            }
            else if (taken != null)
            {
                await db.SetupCodes.InsertAsync(taken, CancellationToken.None);
            }
        }
    }

    private async Task<(bool Accepted, SetupCodeDocument? Taken)> TakeAsync(string? code, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return (false, null);
        }

        if (options.Value.Setup.Code is { Length: > 0 } configured)
        {
            return (CryptographicOperations.FixedTimeEquals(Hash(code.Trim()), Hash(configured.Trim())), null);
        }

        // As people type it: in lower case, with or without the dashes.
        var hash = Hash(new string(code.Where(char.IsAsciiLetterOrDigit).Select(char.ToUpperInvariant).ToArray()));
        var now = time.GetUtcNow().UtcDateTime;
        SetupCodeDocument? found = null;
        foreach (var candidate in await db.SetupCodes.ListAsync(codes => codes.Where(c => c.ExpiresAt > now), cancellationToken))
        {
            if (CryptographicOperations.FixedTimeEquals(hash, Convert.FromBase64String(candidate.Hash)))
            {
                found = candidate;
            }
        }

        // Of two requests with the same code, only one deletes it.
        return found != null && await db.SetupCodes.DeleteAsync(c => c.Id == found.Id, cancellationToken) == 1 ? (true, found) : (false, null);
    }

    public void Dispose() => _announcing.Dispose();

    private static byte[] Hash(string text) => SHA256.HashData(Encoding.UTF8.GetBytes(text));
}
