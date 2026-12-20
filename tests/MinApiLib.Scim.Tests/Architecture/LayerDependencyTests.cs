// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Scim.Tests.Architecture;

/// <summary>
/// The layers of the package, each allowed to use only the ones below it:
/// <c>Protocol</c> (RFC 7643/7644, no HTTP) &lt; <c>Abstractions</c> (what the host implements) &lt;
/// <c>Http</c> (the endpoint pipeline) &lt; <c>Features</c> (the endpoints) &lt; the registration API, in the root
/// namespace, which wires them together.
/// </summary>
public class LayerDependencyTests
{
    private const string Category = "Architecture";
    private const string Root = "MinApiLib.Scim";
    private const string Protocol = Root + ".Protocol";
    private const string Abstractions = Root + ".Abstractions";
    private const string Http = Root + ".Http";
    private const string Features = Root + ".Features";

    public static TheoryData<string, string[]> Layers => new()
    {
        { Protocol, [Abstractions, Http, Features, Root] },
        { Abstractions, [Http, Features, Root] },
        { Http, [Features, Root] },
        { Features, [Root] },
    };

    [Theory]
    [MemberData(nameof(Layers))]
    [Trait("Category", Category)]
    public void A_layer_does_not_use_the_layers_above_it(string layer, string[] above)
    {
        var violations = typeof(ScimServiceCollectionExtensions).Assembly.GetTypes()
            .Where(type => TypeReferences.IsIn(type, layer))
            .SelectMany(type => TypeReferences.Of(type)
                .Where(used => used.Assembly == type.Assembly && above.Any(ns => IsLayer(used, ns)))
                .Select(used => $"{type.FullName} uses {used.FullName}"))
            .Distinct()
            .Order(StringComparer.Ordinal)
            .ToList();

        Assert.Empty(violations);
    }

    [Fact]
    [Trait("Category", Category)]
    public void The_check_finds_references_in_method_bodies()
    {
        // The endpoint filter catches ScimException only inside its async method.
        var used = typeof(ScimServiceCollectionExtensions).Assembly.GetTypes()
            .Where(type => TypeReferences.IsIn(type, Http))
            .SelectMany(TypeReferences.Of);

        Assert.Contains(typeof(ScimException), used);
    }

    // The root namespace holds the registration API only; the other layers are namespaces below it.
    private static bool IsLayer(Type type, string ns) => ns == Root ? type.Namespace == Root : TypeReferences.IsIn(type, ns);
}
