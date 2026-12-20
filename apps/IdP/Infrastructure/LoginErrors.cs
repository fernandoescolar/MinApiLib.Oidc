// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Infrastructure;

/// <summary>
/// The errors that a redirect can show on the login page. They travel in the address, which anybody can write: only
/// these are shown, so a link cannot put the text of somebody else on the page.
/// </summary>
public static class LoginErrors
{
    /// <summary>One answer for every wrong sign-in, so it does not tell which accounts exist or are locked.</summary>
    public const string Invalid = "Invalid user name or password. After several failed attempts, the account is locked for a few minutes.";

    public const string Locked = "Too many failed attempts. The account is locked for a few minutes.";
    public const string ExternalFailed = "The external sign-in failed.";
    public const string ExternalUnidentified = "The external provider did not identify the user.";
    public const string ExternalNotLinked = "No account is linked to that identity. Sign in and link it from your account.";
    public const string ExternalNotCreated = "The account could not be created.";
    public const string CannotSignIn = "This account cannot sign in right now.";
    public const string UnknownProvider = "Unknown identity provider.";

    private static readonly string[] All = [Invalid, Locked, ExternalFailed, ExternalUnidentified, ExternalNotLinked, ExternalNotCreated, CannotSignIn, UnknownProvider];

    /// <summary>The error, when it is one of these.</summary>
    public static string? Known(string? error) => All.Contains(error, StringComparer.Ordinal) ? error : null;
}
