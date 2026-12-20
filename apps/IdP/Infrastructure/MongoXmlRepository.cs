// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Infrastructure;

/// <summary>
/// Keeps the ASP.NET Core data protection keys in MongoDB, so cookies, antiforgery tokens, e-mail tokens and the
/// protected signing keys survive restarts and are shared by every instance.
/// </summary>
public sealed class MongoXmlRepository(IMongoCollection<DataProtectionKeyDocument> keys) : IXmlRepository
{
    public IReadOnlyCollection<XElement> GetAllElements()
        => keys.Find(FilterDefinition<DataProtectionKeyDocument>.Empty).ToList().Select(k => XElement.Parse(k.Xml)).ToList();

    public void StoreElement(XElement element, string friendlyName)
        => keys.ReplaceOne(
            k => k.Id == friendlyName,
            new DataProtectionKeyDocument { Id = friendlyName, Xml = element.ToString(SaveOptions.DisableFormatting), Created = DateTime.UtcNow },
            new ReplaceOptions { IsUpsert = true });
}
