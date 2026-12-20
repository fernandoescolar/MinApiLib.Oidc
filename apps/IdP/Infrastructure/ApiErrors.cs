// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Infrastructure;

/// <summary>Errors of the JSON APIs, as RFC 9457 problem details.</summary>
public static class ApiErrors
{
    public static IResult Validation(string message, string? field = null)
        => Results.ValidationProblem(new Dictionary<string, string[]> { [field ?? string.Empty] = [message] });

    /// <summary>The request carries no valid session or token, or its user no longer exists.</summary>
    public static IResult Unauthorized()
        => Results.Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Sign in to use this API.");

    public static IResult Identity(IdentityResult result)
        => Results.ValidationProblem(result.Errors.GroupBy(e => e.Code).ToDictionary(g => g.Key, g => g.Select(e => e.Description).ToArray()));
}
