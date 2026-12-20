// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Server.EntityFramework;

/// <summary>The configuration models as JSON: enums are strings, and unknown members are ignored.</summary>
internal static class ModelJson
{
    private static readonly JsonSerializerOptions Options = new()
    {
        Converters = { new JsonStringEnumConverter() },
        IgnoreReadOnlyProperties = true,
        // Fills the collections the models create, which validate and compare as each model needs.
        PreferredObjectCreationHandling = JsonObjectCreationHandling.Populate
    };

    public static string Write<T>(T model) => JsonSerializer.Serialize(model, Options);

    public static T Read<T>(string json)
        => JsonSerializer.Deserialize<T>(json, Options) ?? throw new JsonException($"The stored {typeof(T).Name} is empty.");
}
