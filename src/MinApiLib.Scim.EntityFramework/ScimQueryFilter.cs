// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Scim.EntityFramework;

/// <summary>
/// Translates SCIM filters and sorts into LINQ over the entities of a host.
/// </summary>
/// <param name="attributes">The attributes a filter or a sort can use.</param>
/// <typeparam name="T">The entity.</typeparam>
public sealed class ScimQueryFilter<T>(ScimAttributeMap<T> attributes)
{
    private static readonly MethodInfo ToUpper = typeof(string).GetMethod(nameof(string.ToUpper), Type.EmptyTypes)!;
    private static readonly MethodInfo Compare = typeof(string).GetMethod(nameof(string.Compare), [typeof(string), typeof(string)])!;
    private static readonly MethodInfo Any = typeof(Enumerable).GetMethods().Single(m => m.Name == nameof(Enumerable.Any) && m.GetParameters().Length == 2).MakeGenericMethod(typeof(string));

    // Read through a member, as a captured variable is, so EF Core sends it as a parameter.
    private sealed record Parameter<TValue>(TValue Value);

    /// <summary>The entities the query asks for, without order or paging.</summary>
    public async Task<IQueryable<T>> ApplyAsync(IQueryable<T> source, ScimQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        return query.Filter == null ? source : source.Where(await TranslateAsync(query.Filter, cancellationToken));
    }

    /// <summary>The filter as a predicate.</summary>
    /// <exception cref="ScimException">The filter uses an attribute or an operator that is not supported (<c>invalidFilter</c>).</exception>
    public async Task<Expression<Func<T, bool>>> TranslateAsync(ScimFilter filter, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(filter);
        var entity = Expression.Parameter(typeof(T), "e");
        return Expression.Lambda<Func<T, bool>>(await BodyAsync(filter, entity, cancellationToken), entity);
    }

    /// <summary>Orders by the attribute the query asks for, or by a default one.</summary>
    /// <exception cref="ScimException">The attribute cannot be sorted by (<c>invalidValue</c>).</exception>
    public IOrderedQueryable<T> Sort(IQueryable<T> source, ScimQuery query, Expression<Func<T, object?>> defaultKey)
    {
        ArgumentNullException.ThrowIfNull(query);
        LambdaExpression? key = defaultKey;
        if (query.SortBy != null)
        {
            key = attributes.Find(ScimPath.Parse(query.SortBy).Name) is { } attribute
                && attribute.Kind is ScimAttributeKind.Text or ScimAttributeKind.Identifier or ScimAttributeKind.Boolean or ScimAttributeKind.DateTime
                ? attribute.Normalized ?? attribute.Selector
                : null;
        }

        if (key == null)
        {
            throw new ScimException(StatusCodes.Status400BadRequest, $"Sorting by {query.SortBy} is not supported.", ScimTypes.InvalidValue);
        }

        var method = query.Descending ? nameof(Queryable.OrderByDescending) : nameof(Queryable.OrderBy);
        return (IOrderedQueryable<T>)source.Provider.CreateQuery<T>(
            Expression.Call(typeof(Queryable), method, [typeof(T), key.ReturnType], source.Expression, Expression.Quote(key)));
    }

    private async Task<Expression> BodyAsync(ScimFilter filter, ParameterExpression entity, CancellationToken cancellationToken)
    {
        switch (filter)
        {
            case ScimLogical logical:
                var left = await BodyAsync(logical.Left, entity, cancellationToken);
                var right = await BodyAsync(logical.Right, entity, cancellationToken);
                return logical.And ? Expression.AndAlso(left, right) : Expression.OrElse(left, right);
            case ScimNot not:
                return Expression.Not(await BodyAsync(not.Inner, entity, cancellationToken));
            case ScimValuePath valuePath:
                return await BodyAsync(Prefix(valuePath.Filter, valuePath.Path), entity, cancellationToken);
            case ScimComparison comparison:
                return await ComparisonAsync(comparison, entity, cancellationToken);
            default:
                throw Invalid("Unsupported filter.");
        }
    }

    // emails[type eq "work"] filters on emails.type.
    private static ScimFilter Prefix(ScimFilter inner, ScimPath parent)
        => inner switch
        {
            ScimLogical logical => new ScimLogical(logical.And, Prefix(logical.Left, parent), Prefix(logical.Right, parent)),
            ScimNot not => new ScimNot(Prefix(not.Inner, parent)),
            ScimComparison comparison => new ScimComparison(new ScimPath(parent.Schema, parent.Attribute, comparison.Path.Attribute, null), comparison.Operator, comparison.Value),
            _ => throw Invalid("Nested value filters are not supported.")
        };

    private async Task<Expression> ComparisonAsync(ScimComparison comparison, ParameterExpression entity, CancellationToken cancellationToken)
    {
        var attribute = attributes.Find(comparison.Path.Name) ?? attributes.Find(comparison.Path.Attribute)
            ?? throw Invalid($"Filtering by {comparison.Path} is not supported.");

        var op = comparison.Operator.ToLowerInvariant();
        switch (attribute.Kind)
        {
            case ScimAttributeKind.Implicit:
                return Expression.Constant(true);

            case ScimAttributeKind.Resolved:
                var resolved = await attribute.Resolve!(comparison, cancellationToken);
                return Inline(resolved, entity);

            case ScimAttributeKind.Boolean:
                if (op == ScimOperators.Present)
                {
                    return Expression.Constant(true);
                }

                return Relational(comparison, op, Inline(attribute.Selector!, entity), Value(Boolean(comparison)), ordered: false);

            case ScimAttributeKind.DateTime:
                var date = Inline(attribute.Selector!, entity);
                return op == ScimOperators.Present
                    ? Expression.NotEqual(date, Expression.Constant(null, typeof(DateTime?)))
                    : Relational(comparison, op, date, Value<DateTime?>(Date(comparison)), ordered: true);

            case ScimAttributeKind.TextList:
            case ScimAttributeKind.IdentifierList:
                // ne is "none of them is", as for the arrays of a document database.
                var negated = op == ScimOperators.NotEqual;
                var item = Expression.Parameter(typeof(string), "item");
                var test = Text(comparison, negated ? ScimOperators.Equal : op, item, null, attribute.Kind == ScimAttributeKind.IdentifierList);
                var any = Expression.Call(Any, Inline(attribute.Selector!, entity), Expression.Lambda<Func<string, bool>>(test, item));
                return negated ? Expression.Not(any) : any;

            default:
                return Text(comparison, op, Inline(attribute.Selector!, entity), attribute.Normalized == null ? null : Inline(attribute.Normalized, entity),
                    attribute.Kind == ScimAttributeKind.Identifier);
        }
    }

    private static Expression Text(ScimComparison comparison, string op, Expression text, Expression? normalized, bool exact)
    {
        var present = Expression.NotEqual(text, Expression.Constant(null, typeof(string)));
        if (op == ScimOperators.Present)
        {
            return Expression.AndAlso(present, Expression.NotEqual(text, Expression.Constant(string.Empty)));
        }

        var value = String(comparison);
        var field = exact ? text : normalized ?? Expression.Call(text, ToUpper);
        var other = Value(exact ? value : value.ToUpperInvariant());
        var method = op switch
        {
            ScimOperators.Contains => nameof(string.Contains),
            ScimOperators.StartsWith => nameof(string.StartsWith),
            ScimOperators.EndsWith => nameof(string.EndsWith),
            _ => null
        };
        if (method != null)
        {
            return Expression.AndAlso(present, Expression.Call(field, typeof(string).GetMethod(method, [typeof(string)])!, other));
        }

        if (op == ScimOperators.Equal)
        {
            return Expression.AndAlso(present, Expression.Equal(field, other));
        }

        if (op == ScimOperators.NotEqual)
        {
            return Expression.Not(Expression.AndAlso(present, Expression.Equal(field, other)));
        }

        return Expression.AndAlso(present, Relational(comparison, op, Expression.Call(Compare, field, other), Expression.Constant(0), ordered: true));
    }

    private static BinaryExpression Relational(ScimComparison comparison, string op, Expression left, Expression right, bool ordered)
        => op switch
        {
            ScimOperators.Equal => Expression.Equal(left, right),
            ScimOperators.NotEqual => Expression.NotEqual(left, right),
            ScimOperators.GreaterThan when ordered => Expression.GreaterThan(left, right),
            ScimOperators.GreaterOrEqual when ordered => Expression.GreaterThanOrEqual(left, right),
            ScimOperators.LessThan when ordered => Expression.LessThan(left, right),
            ScimOperators.LessOrEqual when ordered => Expression.LessThanOrEqual(left, right),
            _ => throw Invalid($"The operator {comparison.Operator} does not apply to {comparison.Path}.")
        };

    private static MemberExpression Value<TValue>(TValue value)
        => Expression.Property(Expression.Constant(new Parameter<TValue>(value)), nameof(Parameter<>.Value));

    private static Expression Inline(LambdaExpression selector, ParameterExpression entity)
        => new Replacement(selector.Parameters[0], entity).Visit(selector.Body);

    private static string String(ScimComparison comparison)
        => comparison.Value switch
        {
            JsonValue v when v.TryGetValue<string>(out var s) => s,
            JsonValue v => v.ToJsonString(),
            _ => throw Invalid($"{comparison.Path} needs a value.")
        };

    private static bool Boolean(ScimComparison comparison)
    {
        if (comparison.Value is JsonValue v)
        {
            if (v.TryGetValue<bool>(out var b))
            {
                return b;
            }

            // Some provisioning systems send "True" and "False" as strings.
            if (v.TryGetValue<string>(out var s) && bool.TryParse(s, out b))
            {
                return b;
            }
        }

        throw Invalid($"{comparison.Path} compares with true or false.");
    }

    private static DateTime Date(ScimComparison comparison)
        => comparison.Value is JsonValue v && v.TryGetValue<string>(out var s)
            && DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var date)
            ? date
            : throw Invalid($"{comparison.Path} compares with an ISO 8601 date.");

    private static ScimException Invalid(string detail) => new(StatusCodes.Status400BadRequest, detail, ScimTypes.InvalidFilter);

    private sealed class Replacement(ParameterExpression from, ParameterExpression to) : ExpressionVisitor
    {
        protected override Expression VisitParameter(ParameterExpression node) => node == from ? to : base.VisitParameter(node);
    }
}
