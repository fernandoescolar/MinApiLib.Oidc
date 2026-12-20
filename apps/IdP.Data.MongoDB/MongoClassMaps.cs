// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Data.MongoDB;

/// <summary>How the models are stored: fields written by a newer version are ignored.</summary>
internal static class MongoClassMaps
{
    private static readonly Lock Registration = new();

    public static void Register()
    {
        lock (Registration)
        {
            MongoIdentityClassMaps.Register();
            Map<IdPGroup>();
            Map<ScimTokenDocument>();
            Map<LdapAccountDocument>(map => map.MapIdMember(a => a.Name));
            Map<SamlApplicationDocument>(map => map.MapIdMember(a => a.ClientId));
            Map<SamlCertificateDocument>();
            Map<SetupCodeDocument>();
            Map<DataProtectionKeyDocument>();
            Map<IdentityProviderDocument>(map => map.MapIdMember(p => p.Alias));
            Map<DirectoryDocument>(map => map.MapIdMember(d => d.Alias));
            Map<DirectorySyncDocument>(map => map.MapIdMember(s => s.Alias));
            Map<EventDocument>(map =>
            {
                map.MapIdMember(e => e.Id).SetSerializer(new StringSerializer(BsonType.ObjectId)).SetIdGenerator(StringObjectIdGenerator.Instance);
                map.MapMember(e => e.Details).SetSerializer(new JsonTextSerializer());
            });
        }
    }

    private static void Map<T>(Action<BsonClassMap<T>>? configure = null)
        => BsonClassMap.TryRegisterClassMap<T>(map =>
        {
            map.AutoMap();
            map.SetIgnoreExtraElements(true);
            configure?.Invoke(map);
        });
}
