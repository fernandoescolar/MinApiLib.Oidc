// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features;

/// <summary>
/// The configuration models (clients, resources) travel through the administration API as they are, serialized by
/// System.Text.Json, except their secrets: those are never read back, and only their fingerprints are shown.
/// Shared by the client, identity resource, API scope and API resource slices.
/// </summary>
public static class AdminJson
{
    public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
        TypeInfoResolver = new DefaultJsonTypeInfoResolver { Modifiers = { HideSecrets } }
    };

    private static void HideSecrets(JsonTypeInfo info)
    {
        if (info.Type != typeof(Client) && info.Type != typeof(ApiResource))
        {
            return;
        }

        foreach (var property in info.Properties.Where(p => p.PropertyType == typeof(ICollection<Secret>)))
        {
            property.ShouldSerialize = (_, _) => false;
            property.Set = null;
        }
    }

    /// <summary>The model as a JSON object, with its secrets listed by fingerprint.</summary>
    public static JsonObject With(object model, ICollection<Secret> secrets, string property = "secrets")
    {
        var node = JsonSerializer.SerializeToNode(model, Options)!.AsObject();
        node[property] = new JsonArray(secrets.Select(s => (JsonNode)JsonSerializer.SerializeToNode(SecretSummary.From(s), Options)!).ToArray());
        return node;
    }

    public static T? Read<T>(JsonElement body)
    {
        try
        {
            return body.Deserialize<T>(Options);
        }
        catch (JsonException)
        {
            return default;
        }
    }
}
