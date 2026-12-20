// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Scim.MongoDB;

/// <summary>
/// Translates SCIM filters and sorts into MongoDB queries over the documents of <typeparamref name="T"/>, through a
/// map of the supported attributes: the SCIM attribute path (<c>userName</c>, <c>name.givenName</c>,
/// <c>emails.value</c>, case-insensitive) to the document's field and how it compares.
/// </summary>
public sealed class ScimMongoFilter<T>(IReadOnlyDictionary<string, ScimAttributeMap<T>> attributes)
{
    private static readonly FilterDefinitionBuilder<T> F = Builders<T>.Filter;

    /// <summary>The MongoDB filter of a query: every document when it has no filter.</summary>
    public Task<FilterDefinition<T>> TranslateAsync(ScimQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        return query.Filter == null ? Task.FromResult(F.Empty) : TranslateAsync(query.Filter, cancellationToken);
    }

    /// <summary>The MongoDB filter of a SCIM filter.</summary>
    /// <exception cref="ScimException">An attribute is not in the map, or the operator does not apply to it (<see cref="ScimTypes.InvalidFilter"/>).</exception>
    public async Task<FilterDefinition<T>> TranslateAsync(ScimFilter filter, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(filter);
        switch (filter)
        {
            case ScimLogical logical:
                var left = await TranslateAsync(logical.Left, cancellationToken);
                var right = await TranslateAsync(logical.Right, cancellationToken);
                return logical.And ? F.And(left, right) : F.Or(left, right);
            case ScimNot not:
                return F.Not(await TranslateAsync(not.Inner, cancellationToken));
            case ScimValuePath valuePath:
                return await TranslateAsync(Prefix(valuePath.Filter, valuePath.Path), cancellationToken);
            case ScimComparison comparison:
                return await ComparisonAsync(comparison, cancellationToken);
            default:
                throw new ScimException(StatusCodes.Status400BadRequest, "Unsupported filter.", ScimTypes.InvalidFilter);
        }
    }

    /// <summary>The field a <c>sortBy</c> attribute sorts on, or null when it is not sortable.</summary>
    public string? SortField(string sortBy)
    {
        var path = ScimPath.Parse(sortBy);
        return attributes.TryGetValue(path.Name, out var attribute) && attribute.Kind != ScimAttributeKind.Implicit && attribute.Resolve == null
            ? attribute.NormalizedField ?? attribute.Field
            : null;
    }

    /// <summary>The sort of a query: by its <c>sortBy</c> attribute, or by the default field.</summary>
    /// <exception cref="ScimException">The attribute is not sortable (<see cref="ScimTypes.InvalidValue"/>).</exception>
    public SortDefinition<T> Sort(ScimQuery query, string defaultField)
    {
        ArgumentNullException.ThrowIfNull(query);
        var field = query.SortBy == null ? defaultField
            : SortField(query.SortBy) ?? throw new ScimException(StatusCodes.Status400BadRequest, $"Sorting by {query.SortBy} is not supported.", ScimTypes.InvalidValue);
        return query.Descending ? Builders<T>.Sort.Descending(field) : Builders<T>.Sort.Ascending(field);
    }

    /// <summary><c>emails[type eq "work" and value co "x"]</c> becomes <c>emails.type eq "work" and emails.value co "x"</c>.</summary>
    private static ScimFilter Prefix(ScimFilter inner, ScimPath parent)
        => inner switch
        {
            ScimLogical logical => new ScimLogical(logical.And, Prefix(logical.Left, parent), Prefix(logical.Right, parent)),
            ScimNot not => new ScimNot(Prefix(not.Inner, parent)),
            ScimComparison comparison => new ScimComparison(new ScimPath(parent.Schema, parent.Attribute, comparison.Path.Attribute, null), comparison.Operator, comparison.Value),
            _ => throw new ScimException(StatusCodes.Status400BadRequest, "Nested value filters are not supported.", ScimTypes.InvalidFilter)
        };

    private async Task<FilterDefinition<T>> ComparisonAsync(ScimComparison comparison, CancellationToken cancellationToken)
    {
        if (!attributes.TryGetValue(comparison.Path.Name, out var attribute) && !attributes.TryGetValue(comparison.Path.Attribute, out attribute))
        {
            throw new ScimException(StatusCodes.Status400BadRequest, $"Filtering by {comparison.Path} is not supported.", ScimTypes.InvalidFilter);
        }

        if (attribute.Resolve != null)
        {
            return await attribute.Resolve(comparison, cancellationToken);
        }

        var op = comparison.Operator.ToLowerInvariant();
        var field = attribute.Field;
        switch (attribute.Kind)
        {
            case ScimAttributeKind.Implicit:
                return F.Empty;

            case ScimAttributeKind.Boolean:
            {
                if (op == ScimOperators.Present)
                {
                    return F.Exists(field);
                }

                var value = Boolean(comparison);
                return op switch
                {
                    ScimOperators.Equal => F.Eq(field, value),
                    ScimOperators.NotEqual => F.Ne(field, value),
                    _ => throw Unsupported(comparison)
                };
            }

            case ScimAttributeKind.DateTime:
            {
                if (op == ScimOperators.Present)
                {
                    return F.And(F.Exists(field), F.Ne<DateTime?>(field, null));
                }

                var value = DateTime(comparison);
                return op switch
                {
                    ScimOperators.Equal => F.Eq(field, value),
                    ScimOperators.NotEqual => F.Ne(field, value),
                    ScimOperators.GreaterThan => F.Gt(field, value),
                    ScimOperators.GreaterOrEqual => F.Gte(field, value),
                    ScimOperators.LessThan => F.Lt(field, value),
                    ScimOperators.LessOrEqual => F.Lte(field, value),
                    _ => throw Unsupported(comparison)
                };
            }

            default:
            {
                if (op == ScimOperators.Present)
                {
                    return F.And(F.Type(field, BsonType.String), F.Ne(field, string.Empty));
                }

                var value = String(comparison);
                var exact = attribute.Kind == ScimAttributeKind.Identifier;
                var options = exact ? string.Empty : "i";
                switch (op)
                {
                    case ScimOperators.Equal:
                        if (exact)
                        {
                            return F.Eq(field, value);
                        }

                        return attribute.NormalizedField != null ? F.Eq(attribute.NormalizedField, value.ToUpperInvariant()) : F.Regex(field, new BsonRegularExpression("^" + Regex.Escape(value) + "$", options));
                    case ScimOperators.NotEqual:
                        if (exact)
                        {
                            return F.Ne(field, value);
                        }

                        return attribute.NormalizedField != null ? F.Ne(attribute.NormalizedField, value.ToUpperInvariant()) : F.Not(F.Regex(field, new BsonRegularExpression("^" + Regex.Escape(value) + "$", options)));
                    case ScimOperators.Contains:
                        return F.Regex(field, new BsonRegularExpression(Regex.Escape(value), options));
                    case ScimOperators.StartsWith:
                        return F.Regex(field, new BsonRegularExpression("^" + Regex.Escape(value), options));
                    case ScimOperators.EndsWith:
                        return F.Regex(field, new BsonRegularExpression(Regex.Escape(value) + "$", options));
                    case ScimOperators.GreaterThan:
                        return F.Gt(attribute.NormalizedField ?? field, Normalize(attribute, value));
                    case ScimOperators.GreaterOrEqual:
                        return F.Gte(attribute.NormalizedField ?? field, Normalize(attribute, value));
                    case ScimOperators.LessThan:
                        return F.Lt(attribute.NormalizedField ?? field, Normalize(attribute, value));
                    case ScimOperators.LessOrEqual:
                        return F.Lte(attribute.NormalizedField ?? field, Normalize(attribute, value));
                    default:
                        throw Unsupported(comparison);
                }
            }
        }
    }

    private static string Normalize(ScimAttributeMap<T> attribute, string value) => attribute.NormalizedField != null ? value.ToUpperInvariant() : value;

    private static string String(ScimComparison comparison)
        => comparison.Value switch
        {
            JsonValue v when v.TryGetValue<string>(out var s) => s,
            JsonValue v => v.ToJsonString(),
            _ => throw new ScimException(StatusCodes.Status400BadRequest, $"{comparison.Path} needs a value.", ScimTypes.InvalidFilter)
        };

    private static bool Boolean(ScimComparison comparison)
    {
        if (comparison.Value is JsonValue v)
        {
            if (v.TryGetValue<bool>(out var b))
            {
                return b;
            }

            if (v.TryGetValue<string>(out var s) && bool.TryParse(s, out b))
            {
                return b;
            }
        }

        throw new ScimException(StatusCodes.Status400BadRequest, $"{comparison.Path} compares with true or false.", ScimTypes.InvalidFilter);
    }

    private static DateTime DateTime(ScimComparison comparison)
    {
        if (comparison.Value is JsonValue v && v.TryGetValue<string>(out var s)
            && System.DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var date))
        {
            return date;
        }

        throw new ScimException(StatusCodes.Status400BadRequest, $"{comparison.Path} compares with an ISO 8601 date.", ScimTypes.InvalidFilter);
    }

    private static ScimException Unsupported(ScimComparison comparison)
        => new(StatusCodes.Status400BadRequest, $"The operator {comparison.Operator} does not apply to {comparison.Path}.", ScimTypes.InvalidFilter);
}
