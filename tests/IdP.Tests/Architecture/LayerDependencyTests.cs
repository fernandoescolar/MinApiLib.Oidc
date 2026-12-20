// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Architecture;

/// <summary>
/// <c>Features</c> holds the slices, one endpoint each, and the few types they share (in <c>IdP.Features</c> itself).
/// The rest of the application is below them: <c>Data</c> (the documents) is used by everything and uses nothing;
/// <c>Identity</c>, <c>Auditing</c>, <c>Scim</c> and <c>Infrastructure</c> do not use the features. <c>Program</c>
/// wires everything together.
/// </summary>
public class LayerDependencyTests
{
    private const string Category = "Architecture";
    private const string Features = "IdP.Features";

    private static readonly Type[] Types = typeof(IdPOptions).Assembly.GetTypes();

    public static TheoryData<string, string[]> Layers => new()
    {
        { "IdP.Data", ["IdP.Identity", "IdP.Auditing", "IdP.Scim", "IdP.Infrastructure", Features] },
        { "IdP.Identity", [Features] },
        { "IdP.Auditing", [Features] },
        { "IdP.Scim", [Features] },
        { "IdP.Infrastructure", [Features] },
    };

    [Theory]
    [MemberData(nameof(Layers))]
    [Trait("Category", Category)]
    public void A_layer_does_not_use_the_layers_above_it(string layer, string[] above)
    {
        var violations = Types
            .Where(type => TypeReferences.IsIn(type, layer))
            .SelectMany(type => TypeReferences.Of(type)
                .Where(used => above.Any(ns => TypeReferences.IsIn(used, ns)))
                .Select(used => $"{type.FullName} uses {used.FullName}"))
            .Distinct()
            .Order(StringComparer.Ordinal)
            .ToList();

        Assert.True(violations.Count == 0, string.Join(Environment.NewLine, violations));
    }

    [Fact]
    [Trait("Category", Category)]
    public void Slices_do_not_use_each_other()
    {
        var violations = Types
            .Where(type => Slice(type) != null)
            .SelectMany(type => TypeReferences.Of(type)
                .Where(used => Slice(used) is { } other && other != Slice(type))
                .Select(used => $"{type.FullName} uses {used.FullName}"))
            .Distinct()
            .Order(StringComparer.Ordinal)
            .ToList();

        Assert.True(violations.Count == 0, string.Join(Environment.NewLine, violations));
    }

    [Fact]
    [Trait("Category", Category)]
    public void Every_slice_has_a_handler()
    {
        var slices = Types.Select(Slice).OfType<string>().Distinct().ToList();
        var withoutHandler = slices.Where(slice => !Types.Any(type => type.FullName == $"{slice}.Handler")).ToList();

        Assert.NotEmpty(slices);
        Assert.True(withoutHandler.Count == 0, string.Join(Environment.NewLine, withoutHandler));
    }

    // The slice of a type: its namespace one level below IdP.Features, or null for a shared type or one outside.
    private static string? Slice(Type type)
    {
        var ns = type.Namespace;
        if (ns == null || !ns.StartsWith(Features + ".", StringComparison.Ordinal))
        {
            return null;
        }

        var dot = ns.IndexOf('.', Features.Length + 1);
        return dot < 0 ? ns : ns[..dot];
    }
}
