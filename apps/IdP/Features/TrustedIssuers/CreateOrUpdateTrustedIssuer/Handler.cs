// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.CreateOrUpdateTrustedIssuer;

/// <summary>
/// Saves the trusted issuer of the body, creating it when it does not exist. The issuer is a URL, so it travels in the
/// body and not in the route.
/// </summary>
public sealed record Handler() : PutHandlerAsync<Request>("/api/admin/trusted-issuers")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireAdmin()
            .Produces<TrustedIssuer>()
            .Produces<TrustedIssuer>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .WithName("CreateOrUpdateTrustedIssuer")
            .WithTags("TrustedIssuers");

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var issuer = AdminJson.Read<TrustedIssuer>(request.Body);
        if (issuer == null)
        {
            return ApiErrors.Validation("Invalid trusted issuer.");
        }

        if (Validate(issuer) is { } error)
        {
            return ApiErrors.Validation(error.Message, error.Field);
        }

        var created = !await request.Db.TrustedIssuers.Find(i => i.Issuer == issuer.Issuer).AnyAsync(cancellationToken);
        await request.Db.UpsertAsync(issuer, cancellationToken);
        await Audit.RaiseAsync(request.Events, request.HttpContext, created ? "Trusted issuer created" : "Trusted issuer updated", issuer.Issuer);
        return Results.Json(issuer, AdminJson.Options, statusCode: created ? StatusCodes.Status201Created : StatusCodes.Status200OK);
    }

    private static (string Message, string Field)? Validate(TrustedIssuer issuer)
    {
        if (string.IsNullOrWhiteSpace(issuer.Issuer) || issuer.Issuer.Length > 400)
        {
            return ("The issuer is required, with up to 400 characters.", "issuer");
        }

        if (string.IsNullOrWhiteSpace(issuer.JsonWebKeySet))
        {
            if (!Uri.TryCreate(issuer.JwksUri, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps)
            {
                return ("Give its key set, or the HTTPS URL where it is published.", "jwksUri");
            }
        }
        else if (!HasKeys(issuer.JsonWebKeySet))
        {
            return ("The key set is not a JSON Web Key Set with public signing keys.", "jsonWebKeySet");
        }

        if (issuer.AllowedSigningAlgorithms.Except(OidcServerConstants.SupportedSigningAlgorithms, StringComparer.Ordinal).FirstOrDefault() is { } algorithm)
        {
            return ($"The algorithm {algorithm} is not supported.", "allowedSigningAlgorithms");
        }

        if (!Enum.IsDefined(issuer.SubjectType))
        {
            return ("Unknown subject type.", "subjectType");
        }

        return issuer.SubjectType == TrustedIssuerSubjectType.ExternalLogin && string.IsNullOrWhiteSpace(issuer.ExternalLoginProvider)
            ? ("Pick the identity provider of the external logins.", "externalLoginProvider")
            : null;
    }

    private static bool HasKeys(string json)
    {
        try
        {
            return new Microsoft.IdentityModel.Tokens.JsonWebKeySet(json).Keys.Any(k => k.Kty is "RSA" or "EC" && !k.HasPrivateKey);
        }
        catch (Exception ex) when (ex is ArgumentException or JsonException)
        {
            return false;
        }
    }
}
