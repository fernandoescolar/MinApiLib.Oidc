// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.ReadSamlMetadata;

/// <summary>Reads the metadata of an application of SAML and gives its settings, to create its client or to change them. It saves nothing.</summary>
public sealed record Handler() : PostHandlerAsync<Request>("/api/admin/saml/read-metadata")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .RequireAdmin()
            .Produces(StatusCodes.Status200OK, contentType: "application/json")
            .ProducesValidationProblem()
            .WithName("ReadSamlMetadata")
            .WithTags("Clients");

    protected override Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (string.IsNullOrWhiteSpace(request.Body.Xml))
        {
            return Task.FromResult(ApiErrors.Validation("The metadata is missing.", "xml"));
        }

        try
        {
            return Task.FromResult(Results.Json(SamlSettings.ToJson(From(SamlServiceProviderMetadata.Read(request.Body.Xml))), AdminJson.Options));
        }
        catch (SamlException ex)
        {
            return Task.FromResult(ApiErrors.Validation(ex.Message, "xml"));
        }
    }

    private static SamlApplicationDocument From(SamlServiceProviderMetadata metadata)
    {
        // The redirect, when there is a choice: its messages are short.
        var logout = metadata.SingleLogoutServices.OrderBy(s => s.Binding).FirstOrDefault();
        var signing = metadata.SigningCertificates.Select(c => Convert.ToBase64String(c.RawData)).Distinct().ToList();
        var encryption = metadata.EncryptionCertificates.Count > 0 ? metadata.EncryptionCertificates[0] : null;
        return new()
        {
            EntityId = metadata.EntityId,
            ConsumerServices = [.. metadata.AssertionConsumerServices.OrderByDescending(s => s.IsDefault).ThenBy(s => s.Index).Select(s => new SamlConsumerService(s.Url, s.Index))],
            LogoutUrl = logout?.Url,
            LogoutResponseUrl = logout?.ResponseUrl,
            LogoutBinding = logout?.Binding ?? SamlBinding.Redirect,
            SigningCertificates = signing,
            RequireSignedRequests = metadata.SignsRequests && signing.Count > 0,
            EncryptionCertificate = encryption == null ? null : Convert.ToBase64String(encryption.RawData),
            EncryptionAlgorithm = metadata.EncryptionMethods.Contains(SamlEncryption.Aes256Cbc) && !metadata.EncryptionMethods.Contains(SamlEncryption.Aes256Gcm)
                ? SamlEncryptionAlgorithm.Aes256Cbc
                : SamlEncryptionAlgorithm.Aes256Gcm,
            UserId = metadata.NameIdFormats.Select(UserIdOf).FirstOrDefault(id => id != null) ?? SamlUserId.Persistent,
            Attributes = [.. SamlSettings.DefaultAttributes]
        };
    }

    private static SamlUserId? UserIdOf(string format) => format switch
    {
        SamlConstants.NameIdFormats.EmailAddress => SamlUserId.Email,
        SamlConstants.NameIdFormats.Persistent => SamlUserId.Persistent,
        SamlConstants.NameIdFormats.Transient => SamlUserId.Transient,
        _ => null
    };
}
