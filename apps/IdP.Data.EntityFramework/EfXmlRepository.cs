// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Data.EntityFramework;

/// <summary>The data protection keys, so cookies and protected secrets work in every instance and survive a restart.</summary>
internal sealed class EfXmlRepository(IDbContextFactory<IdPDbContext> contexts) : IXmlRepository
{
    public IReadOnlyCollection<XElement> GetAllElements()
    {
        using var context = contexts.CreateDbContext();
        return context.DataProtectionKeys.AsNoTracking().ToList().ConvertAll(k => XElement.Parse(k.Xml));
    }

    public void StoreElement(XElement element, string friendlyName)
    {
        using var context = contexts.CreateDbContext();
        var key = context.DataProtectionKeys.Find(friendlyName) ?? context.Add(new DataProtectionKeyDocument { Id = friendlyName, Created = DateTime.UtcNow }).Entity;
        key.Xml = element.ToString(SaveOptions.DisableFormatting);
        context.SaveChanges();
    }
}
