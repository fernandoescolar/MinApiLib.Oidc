// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Identity.MongoDB;

/// <summary>
/// Maps the Identity models: unknown fields are ignored, so documents written by a newer version still load.
/// </summary>
public static class MongoIdentityClassMaps
{
    private static readonly Lock Registration = new();

    /// <summary>
    /// Registers the maps once. <see cref="MongoIdentityCollections{TUser, TRole}"/> calls it; call it yourself when you
    /// read the collections before.
    /// </summary>
    public static void Register()
    {
        lock (Registration)
        {
            TryRegister<OidcIdentityUser>();
            TryRegister<OidcIdentityRole>();
            TryRegister<OidcUserPasskey>();
            TryRegister<OidcUserLogin>();
            TryRegister<OidcUserClaim>();
        }
    }

    private static void TryRegister<T>()
        => BsonClassMap.TryRegisterClassMap<T>(map =>
        {
            map.AutoMap();
            map.SetIgnoreExtraElements(true);
            map.SetIgnoreExtraElementsIsInherited(true);
        });
}
