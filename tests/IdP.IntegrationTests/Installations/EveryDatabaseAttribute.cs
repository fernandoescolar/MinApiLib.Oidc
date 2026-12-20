// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.IntegrationTests.Installations;

/// <summary>
/// Runs a test on an installation with each database, as the trait <c>Database</c>:
/// <c>--filter-trait Database=Sqlite</c> runs one of them. With values, each database gets every value.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class EveryDatabaseAttribute(params string[] values) : DataAttribute
{
    public IReadOnlyList<string> Values { get; } = values;

    public override ValueTask<IReadOnlyCollection<ITheoryDataRow>> GetData(MethodInfo testMethod, DisposalTracker disposalTracker)
    {
        var rows = new List<ITheoryDataRow>();
        foreach (var database in Enum.GetValues<Database>())
        {
            object[][] arguments = Values.Count == 0 ? [[database]] : [.. Values.Select(value => new object[] { database, value })];
            rows.AddRange(arguments.Select(a => new TheoryDataRow(a).WithTrait("Database", database.ToString())));
        }

        return new(rows);
    }

    public override bool SupportsDiscoveryEnumeration() => true;
}
