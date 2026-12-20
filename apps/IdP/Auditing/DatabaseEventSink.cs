// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Auditing;

/// <summary>
/// Writes the server's events (sign-ins, tokens, consents, errors) to the <c>events</c> collection, where the
/// administration console reads them. They are also logged, as the default sink does.
/// </summary>
public sealed class DatabaseEventSink(IIdPDatabase context, ILogger<DatabaseEventSink> logger) : IEventSink
{
    private static readonly string[] SubjectProperties = ["SubjectId"];
    private static readonly string[] ClientProperties = ["ClientId"];
    private static readonly string[] UsernameProperties = ["Username", "ClientName", "DisplayName"];

    public async Task PersistAsync(Event evt)
    {
        ArgumentNullException.ThrowIfNull(evt);
        logger.LogInformation("{@Event}", evt);

        JsonObject details;
        try
        {
            details = JsonNode.Parse(evt.ToString())!.AsObject();
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException)
        {
            details = new JsonObject { ["message"] = evt.Message };
        }

        var document = new EventDocument
        {
            Category = evt.Category,
            Name = evt.Name,
            EventType = evt.EventType.ToString(),
            EventId = evt.Id,
            Message = evt.Message,
            TimeStamp = evt.TimeStamp == default ? DateTime.UtcNow : evt.TimeStamp,
            ActivityId = evt.ActivityId,
            RemoteIpAddress = evt.RemoteIpAddress,
            SubjectId = First(details, SubjectProperties),
            ClientId = First(details, ClientProperties),
            Username = First(details, UsernameProperties),
            Details = details.ToJsonString()
        };

        try
        {
            // No cancellation token on purpose: an audit record is stored even if the request that raised it is aborted.
            await context.Events.InsertAsync(document, CancellationToken.None);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "The event {Name} could not be stored", evt.Name);
        }
    }

    private static string? First(JsonObject details, string[] names)
    {
        foreach (var name in names)
        {
            if (details[name] is JsonValue value && value.TryGetValue<string>(out var text) && text.Length > 0)
            {
                return text;
            }
        }

        return null;
    }
}
