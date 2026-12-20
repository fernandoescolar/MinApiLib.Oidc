// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Directories;

/// <summary>How a sign-in with the password of a directory ended.</summary>
public enum DirectoryOutcome
{
    /// <summary>No directory has that user.</summary>
    NotFound,

    /// <summary>The password is right.</summary>
    Success,

    /// <summary>The password is wrong, or the user is no longer in its directory.</summary>
    WrongPassword,

    /// <summary>The user has an account here: its password is checked as the one of that account.</summary>
    KnownUser,

    /// <summary>There were too many wrong passwords.</summary>
    TooManyAttempts,

    /// <summary>The password is right, but the account cannot be saved, for example because its name is taken.</summary>
    Refused,

    /// <summary>The directory did not answer, or its configuration is wrong.</summary>
    Unavailable
}
