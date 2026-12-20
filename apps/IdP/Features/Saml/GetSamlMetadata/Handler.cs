// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.GetSamlMetadata;

/// <summary>What the applications of SAML need to know of this server: its addresses and its certificates.</summary>
public sealed record Handler() : GetHandlerAsync<Request>(PageRoutes.SamlMetadata)
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .Produces(StatusCodes.Status200OK, contentType: "application/samlmetadata+xml")
            .WithName("GetSamlMetadata")
            .WithTags("SAML");

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var certificates = await request.Certificates.ListAsync(cancellationToken);
        var metadata = new SamlIdentityProviderMetadata
        {
            EntityId = await request.Addresses.GetEntityIdAsync(),
            SingleSignOnUrl = await request.Addresses.GetAsync(PageRoutes.SamlSignIn),
            SingleLogoutUrl = await request.Addresses.GetAsync(PageRoutes.SamlLogout),
            SigningCertificates = [.. certificates.Select(request.Certificates.Load)],
            NameIdFormats =
            [
                SamlConstants.NameIdFormats.Persistent,
                SamlConstants.NameIdFormats.EmailAddress,
                SamlConstants.NameIdFormats.Unspecified,
                SamlConstants.NameIdFormats.Transient
            ]
        };
        return Results.Text(metadata.ToXml(), "application/samlmetadata+xml", Encoding.UTF8);
    }
}
