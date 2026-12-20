// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Scim.Http;

/// <summary>Responses with the <c>application/scim+json</c> media type, and the error shape of RFC 7644 section 3.12.</summary>
internal static class ScimResults
{
    /// <summary>The JSON options of the responses: camelCase, UTF-8.</summary>
    public static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    /// <summary>A SCIM JSON response, with a <c>Location</c> header when given.</summary>
    public static IResult Json(JsonNode body, int statusCode = StatusCodes.Status200OK, string? location = null) => new ScimJsonResult(body, statusCode, location);

    /// <summary>A SCIM error.</summary>
    public static IResult Error(int status, string detail, string? scimType = null)
    {
        var body = new JsonObject
        {
            ["schemas"] = new JsonArray(ScimConstants.Schemas.Error),
            ["status"] = status.ToString(CultureInfo.InvariantCulture),
            ["detail"] = detail
        };
        if (scimType != null)
        {
            body["scimType"] = scimType;
        }

        return new ScimJsonResult(body, status, null);
    }

    public static IResult BadRequest(string detail, string? scimType = null) => Error(StatusCodes.Status400BadRequest, detail, scimType);

    public static IResult NotFound(string resourceType, string id) => Error(StatusCodes.Status404NotFound, $"{resourceType} {id} not found.");

    public static IResult Conflict(string detail) => Error(StatusCodes.Status409Conflict, detail, ScimTypes.Uniqueness);

    /// <summary>Reads the JSON object of the request body; <c>application/scim+json</c> and <c>application/json</c> are both accepted.</summary>
    /// <exception cref="ScimException">The body is not JSON, or not an object.</exception>
    public static async Task<JsonObject> ReadBodyAsync(HttpContext http, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(http);

        var contentType = http.Request.ContentType;
        if (!string.IsNullOrEmpty(contentType) && !contentType.Contains("json", StringComparison.OrdinalIgnoreCase))
        {
            throw new ScimException(StatusCodes.Status415UnsupportedMediaType, $"The body must be {ScimConstants.MediaType}.");
        }

        JsonNode? node;
        try
        {
            node = await JsonNode.ParseAsync(http.Request.Body, cancellationToken: cancellationToken);
        }
        catch (JsonException ex)
        {
            throw new ScimException(StatusCodes.Status400BadRequest, "The body is not valid JSON: " + ex.Message, ScimTypes.InvalidSyntax);
        }

        return node as JsonObject ?? throw new ScimException(StatusCodes.Status400BadRequest, "The body must be a JSON object.", ScimTypes.InvalidSyntax);
    }

    private sealed class ScimJsonResult(JsonNode body, int statusCode, string? location) : IResult
    {
        public async Task ExecuteAsync(HttpContext httpContext)
        {
            httpContext.Response.StatusCode = statusCode;
            httpContext.Response.ContentType = ScimConstants.MediaType + "; charset=utf-8";
            if (location != null)
            {
                httpContext.Response.Headers.Location = location;
            }

            await using var writer = new Utf8JsonWriter(httpContext.Response.BodyWriter);
            body.WriteTo(writer, JsonOptions);
            await writer.FlushAsync(httpContext.RequestAborted);
        }
    }
}
