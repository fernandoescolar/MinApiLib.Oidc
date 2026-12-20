// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

#nullable enable

namespace MinApiLib.Oidc.Server.IntegrationTests.Architecture;

/// <summary>
/// <c>Core</c> holds what the features share, so it must not use any feature, and a feature (one protocol area under
/// <c>Features</c>) must not use another: what two features need goes to <c>Core</c>. <c>LocalApi</c>, the authentication
/// handler for the host's own APIs, uses only <c>Core</c>. The registration API, outside them all, wires them together.
/// </summary>
public class LayerDependencyTests
{
    private const string Category = "Architecture";
    private const string CoreNamespace = "MinApiLib.Oidc.Server.Core";
    private const string FeaturesNamespace = "MinApiLib.Oidc.Server.Features";
    private const string LocalApiNamespace = "MinApiLib.Oidc.Server.LocalApi";

    private static readonly Type[] Types = typeof(OidcServerOptions).Assembly.GetTypes();

    [Fact]
    [Trait("Category", Category)]
    public void Core_does_not_use_the_features_or_the_local_api()
    {
        var violations = Types
            .Where(type => TypeReferences.IsIn(type, CoreNamespace))
            .SelectMany(type => TypeReferences.Of(type)
                .Where(used => TypeReferences.IsIn(used, FeaturesNamespace) || TypeReferences.IsIn(used, LocalApiNamespace))
                .Select(used => $"{type.FullName} uses {used.FullName}"))
            .Distinct()
            .Order(StringComparer.Ordinal)
            .ToList();

        Assert.True(violations.Count == 0, string.Join(Environment.NewLine, violations));
    }

    [Fact]
    [Trait("Category", Category)]
    public void Features_do_not_use_each_other()
    {
        var violations = Types
            .Where(type => Feature(type) is not null)
            .SelectMany(type => TypeReferences.Of(type)
                .Where(used => Feature(used) is { } feature && feature != Feature(type))
                .Select(used => $"{type.FullName} uses {used.FullName}"))
            .Distinct()
            .Order(StringComparer.Ordinal)
            .ToList();

        Assert.True(violations.Count == 0, string.Join(Environment.NewLine, violations));
    }

    [Fact]
    [Trait("Category", Category)]
    public void The_local_api_uses_no_feature()
    {
        var violations = Types
            .Where(type => TypeReferences.IsIn(type, LocalApiNamespace))
            .SelectMany(type => TypeReferences.Of(type)
                .Where(used => TypeReferences.IsIn(used, FeaturesNamespace))
                .Select(used => $"{type.FullName} uses {used.FullName}"))
            .Distinct()
            .Order(StringComparer.Ordinal)
            .ToList();

        Assert.True(violations.Count == 0, string.Join(Environment.NewLine, violations));
    }

    [Fact]
    [Trait("Category", Category)]
    public void Log_messages_are_declared_in_LoggerExtensions()
    {
        // One convention: each folder declares the messages it logs as ILogger extension methods of its own
        // LoggerExtensions class; Core.Logging keeps the ones that several folders log.
        var misplaced = Types
            .SelectMany(type => type.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
            .Where(method => method.IsDefined(typeof(LoggerMessageAttribute)))
            .Where(method => method.DeclaringType!.Name != "LoggerExtensions" || !method.IsDefined(typeof(ExtensionAttribute)))
            .Select(method => $"{method.DeclaringType!.FullName}.{method.Name}")
            .Order(StringComparer.Ordinal)
            .ToList();

        Assert.True(misplaced.Count == 0, string.Join(Environment.NewLine, misplaced));
    }

    [Fact]
    [Trait("Category", Category)]
    public void The_check_finds_references_in_method_bodies()
    {
        // The token endpoint creates the token issued events only inside its methods.
        var used = Types
            .Where(type => TypeReferences.IsIn(type, FeaturesNamespace + ".Tokens"))
            .SelectMany(TypeReferences.Of);

        Assert.Contains(typeof(TokenIssuedSuccessEvent), used);
    }

    [Fact]
    [Trait("Category", Category)]
    public void The_check_finds_log_messages()
    {
        var messages = Types
            .SelectMany(type => type.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
            .Count(method => method.IsDefined(typeof(LoggerMessageAttribute)));

        Assert.True(messages > 300, $"Found {messages} log messages.");
    }

    // The protocol area: Features.Tokens.Grants belongs to Features.Tokens.
    private static string? Feature(Type type)
        => type.Namespace is { } ns && ns.StartsWith(FeaturesNamespace + ".", StringComparison.Ordinal)
            ? ns[(FeaturesNamespace.Length + 1)..].Split('.')[0]
            : null;
}
