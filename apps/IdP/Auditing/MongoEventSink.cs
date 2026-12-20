// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Auditing;

/// <summary>
/// Writes the server's events (sign-ins, tokens, consents, errors) to the <c>events</c> collection, where the
/// administration console reads them. They are also logged, as the default sink does.
/// </summary>
public sealed class MongoEventSink(IdPMongoContext context, ILogger<MongoEventSink> logger) : IEventSink
{
    private static readonly string[] SubjectProperties = ["SubjectId"];
    private static readonly string[] ClientProperties = ["ClientId"];
    private static readonly string[] UsernameProperties = ["Username", "ClientName", "DisplayName"];

    public async Task PersistAsync(Event evt)
    {
        ArgumentNullException.ThrowIfNull(evt);
        logger.LogInformation("{@Event}", evt);

        BsonDocument details;
        try
        {
            details = BsonDocument.Parse(evt.ToString());
        }
        catch (FormatException)
        {
            details = new BsonDocument("message", evt.Message ?? string.Empty);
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
            Details = details
        };

        try
        {
            // No cancellation token on purpose: an audit record is stored even if the request that raised it is aborted.
            await context.Events.InsertOneAsync(document);
        }
        catch (MongoException ex)
        {
            logger.LogError(ex, "The event {Name} could not be stored", evt.Name);
        }
    }

    private static string? First(BsonDocument details, string[] names)
    {
        foreach (var name in names)
        {
            if (details.TryGetValue(name, out var value) && value.IsString && !string.IsNullOrEmpty(value.AsString))
            {
                return value.AsString;
            }
        }

        return null;
    }
}
