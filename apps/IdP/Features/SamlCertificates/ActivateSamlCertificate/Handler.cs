// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.ActivateSamlCertificate;

/// <summary>
/// Signs with a certificate from now on. The applications that do not have it stop accepting the assertions.
/// </summary>
public sealed record Handler() : PostHandlerAsync<Request>("/api/admin/saml/certificates/{id}/activate")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireAdmin()
            .RequireRecentSignIn()
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status404NotFound)
            .WithName("ActivateSamlCertificate")
            .WithTags("SAML");

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var certificate = await request.Db.SamlCertificates.FindAsync(c => c.Id == request.Id, cancellationToken);
        if (certificate == null)
        {
            return Results.NotFound();
        }

        await request.Certificates.ActivateAsync(certificate, cancellationToken);
        await Audit.RaiseAsync(request.Events, request.HttpContext, "SAML certificate activated", certificate.Thumbprint);
        return Results.NoContent();
    }
}
