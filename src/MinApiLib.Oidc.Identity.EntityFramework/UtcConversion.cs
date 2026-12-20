// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Identity.EntityFramework;

/// <summary>
/// Dates are UTC in the models. SQLite returns them without a kind and PostgreSQL only takes UTC ones.
/// </summary>
internal static class UtcConversion
{
    private static readonly ValueConverter<DateTime, DateTime> Date = new(
        v => v.Kind == DateTimeKind.Local ? v.ToUniversalTime() : DateTime.SpecifyKind(v, DateTimeKind.Utc),
        v => DateTime.SpecifyKind(v, DateTimeKind.Utc));

    private static readonly ValueConverter<DateTimeOffset, DateTimeOffset> Offset = new(v => v.ToUniversalTime(), v => v);

    /// <summary>Applies it to every date of the entity.</summary>
    public static void Apply(IMutableEntityType entity)
    {
        foreach (var property in entity.GetProperties())
        {
            var type = Nullable.GetUnderlyingType(property.ClrType) ?? property.ClrType;
            if (type == typeof(DateTime))
            {
                property.SetValueConverter(Date);
            }
            else if (type == typeof(DateTimeOffset))
            {
                property.SetValueConverter(Offset);
            }
        }
    }
}
