// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.CreateSamlCertificate;

/// <summary>
/// Creates the next certificate. It is in the metadata from now on, and it does not sign until somebody activates it.
/// </summary>
public sealed record Handler() : PostHandlerAsync<Request>("/api/admin/saml/certificates")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireAdmin()
            .RequireRecentSignIn()
            .Produces<SamlCertificateModel>(StatusCodes.Status201Created)
            .WithName("CreateSamlCertificate")
            .WithTags("SAML");

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var certificate = await request.Certificates.CreateAsync(activate: false, cancellationToken);
        await Audit.RaiseAsync(request.Events, request.HttpContext, "SAML certificate created", certificate.Thumbprint);
        return Results.Json(SamlCertificateModel.From(certificate, active: false, request.Certificates), Json.Options, statusCode: StatusCodes.Status201Created);
    }
}
