// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features;

/// <summary>Shared by the slices of the account console: the user the request is signed in as.</summary>
public static class CurrentUser
{
    public static async Task<IdPUser?> FindAsync(HttpContext http, UserManager<IdPUser> users)
        => http.User.Identity?.IsAuthenticated == true ? await users.FindByIdAsync(http.User.GetSubjectId()) : null;
}
