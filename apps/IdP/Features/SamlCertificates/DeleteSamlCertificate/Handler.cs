// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.DeleteSamlCertificate;

/// <summary>
/// Deletes a certificate that does not sign, so it is not in the metadata any more.
/// </summary>
public sealed record Handler() : DeleteHandlerAsync<Request>("/api/admin/saml/certificates/{id}")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireAdmin()
            .RequireRecentSignIn()
            .Produces(StatusCodes.Status204NoContent)
            .ProducesValidationProblem()
            .Produces(StatusCodes.Status404NotFound)
            .WithName("DeleteSamlCertificate")
            .WithTags("SAML");

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var certificates = await request.Certificates.ListAsync(cancellationToken);
        var certificate = certificates.FirstOrDefault(c => c.Id == request.Id);
        if (certificate == null)
        {
            return Results.NotFound();
        }

        if (certificate == certificates[0])
        {
            return ApiErrors.Validation("This certificate signs now. Activate another one first.");
        }

        await request.Db.SamlCertificates.DeleteAsync(c => c.Id == request.Id, cancellationToken);
        await Audit.RaiseAsync(request.Events, request.HttpContext, "SAML certificate deleted", certificate.Thumbprint);
        return Results.NoContent();
    }
}
