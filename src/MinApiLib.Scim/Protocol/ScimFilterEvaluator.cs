// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Scim.Protocol;

/// <summary>Evaluates a filter against a JSON item (the items of a multi-valued attribute, for PATCH paths).</summary>
public static class ScimFilterEvaluator
{
    public static bool Matches(ScimFilter filter, JsonNode? item)
    {
        switch (filter)
        {
            case ScimLogical logical:
                return logical.And ? Matches(logical.Left, item) && Matches(logical.Right, item) : Matches(logical.Left, item) || Matches(logical.Right, item);
            case ScimNot not:
                return !Matches(not.Inner, item);
            case ScimValuePath valuePath:
                return item is JsonObject o && o.Get(valuePath.Path.Attribute) is JsonArray items && items.Any(i => Matches(valuePath.Filter, i));
            case ScimComparison comparison:
                return Compare(comparison, item);
            default:
                return false;
        }
    }

    private static bool Compare(ScimComparison comparison, JsonNode? item)
    {
        JsonNode? actual = item;
        if (item is JsonObject obj)
        {
            actual = obj.Get(comparison.Path.Attribute);
            if (comparison.Path.SubAttribute != null)
            {
                actual = (actual as JsonObject)?.Get(comparison.Path.SubAttribute);
            }
        }
        else if (comparison.Path.Attribute.Equals("value", StringComparison.OrdinalIgnoreCase))
        {
            // A multi-valued attribute of plain values: "value" is the item itself.
            actual = item;
        }

        var op = comparison.Operator.ToLowerInvariant();
        if (op == ScimOperators.Present)
        {
            return actual switch
            {
                null => false,
                JsonArray array => array.Count > 0,
                JsonValue value => !(value.TryGetValue<string>(out var s) && s.Length == 0),
                _ => true
            };
        }

        if (actual is not JsonValue actualValue || comparison.Value is not JsonValue expected)
        {
            return op == ScimOperators.NotEqual && actual != null != (comparison.Value != null);
        }

        if (actualValue.TryGetValue<bool>(out var actualBool))
        {
            var expectedBool = expected.TryGetValue<bool>(out var eb) ? eb : expected.TryGetValue<string>(out var es) && bool.TryParse(es, out eb) ? eb : (bool?)null;
            return op switch
            {
                ScimOperators.Equal => expectedBool == actualBool,
                ScimOperators.NotEqual => expectedBool != actualBool,
                _ => false
            };
        }

        if (actualValue.TryGetValue<decimal>(out var actualNumber) && expected.TryGetValue<decimal>(out var expectedNumber))
        {
            return op switch
            {
                ScimOperators.Equal => actualNumber == expectedNumber,
                ScimOperators.NotEqual => actualNumber != expectedNumber,
                ScimOperators.GreaterThan => actualNumber > expectedNumber,
                ScimOperators.GreaterOrEqual => actualNumber >= expectedNumber,
                ScimOperators.LessThan => actualNumber < expectedNumber,
                ScimOperators.LessOrEqual => actualNumber <= expectedNumber,
                _ => false
            };
        }

        var left = actualValue.ToString();
        var right = expected.ToString();
        return op switch
        {
            ScimOperators.Equal => left.Equals(right, StringComparison.OrdinalIgnoreCase),
            ScimOperators.NotEqual => !left.Equals(right, StringComparison.OrdinalIgnoreCase),
            ScimOperators.Contains => left.Contains(right, StringComparison.OrdinalIgnoreCase),
            ScimOperators.StartsWith => left.StartsWith(right, StringComparison.OrdinalIgnoreCase),
            ScimOperators.EndsWith => left.EndsWith(right, StringComparison.OrdinalIgnoreCase),
            ScimOperators.GreaterThan => string.Compare(left, right, StringComparison.OrdinalIgnoreCase) > 0,
            ScimOperators.GreaterOrEqual => string.Compare(left, right, StringComparison.OrdinalIgnoreCase) >= 0,
            ScimOperators.LessThan => string.Compare(left, right, StringComparison.OrdinalIgnoreCase) < 0,
            ScimOperators.LessOrEqual => string.Compare(left, right, StringComparison.OrdinalIgnoreCase) <= 0,
            _ => false
        };
    }
}
