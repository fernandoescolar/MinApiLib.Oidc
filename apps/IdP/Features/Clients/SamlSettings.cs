// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features;

/// <summary>The settings of SAML of a client, as the administration API reads and writes them (<c>saml</c> in the client).</summary>
public static class SamlSettings
{
    private const int MaxEntityIdLength = 1024;

    /// <summary>What an application gets of the user when nobody says otherwise.</summary>
    public static IReadOnlyList<SamlAttributeMapping> DefaultAttributes { get; } =
    [
        new(JwtClaimTypes.Email, "email"),
        new(JwtClaimTypes.GivenName, "given_name"),
        new(JwtClaimTypes.FamilyName, "family_name")
    ];

    public static JsonObject ToJson(SamlApplicationDocument application)
    {
        var node = JsonSerializer.SerializeToNode(application, AdminJson.Options)!.AsObject();
        node.Remove("clientId");
        node.Remove("updatedAt");
        return node;
    }

    /// <summary>Only what SAML uses of a client: with anything else, it would be a client of OAuth too.</summary>
    public static Client ClientOf(Client client) => new()
    {
        ClientId = client.ClientId,
        ProtocolType = OidcServerConstants.ProtocolTypes.Saml2p,
        ClientName = client.ClientName,
        Description = client.Description,
        ClientUri = client.ClientUri,
        LogoUri = client.LogoUri,
        Enabled = client.Enabled,
        EnableLocalLogin = client.EnableLocalLogin,
        IdentityProviderRestrictions = client.IdentityProviderRestrictions,
        UserSsoLifetime = client.UserSsoLifetime,
        Properties = client.Properties
    };

    /// <summary>The settings in the body of a client, or what is wrong with them and where.</summary>
    public static (SamlApplicationDocument? Application, string? Error, string? Field) Read(JsonElement body, string clientId)
    {
        var application = body.TryGetProperty("saml", out var saml) && saml.ValueKind == JsonValueKind.Object ? AdminJson.Read<SamlApplicationDocument>(saml) : null;
        if (application == null)
        {
            return (null, "The settings of SAML are missing, or they are not valid.", "saml");
        }

        application.ClientId = clientId;
        application.EntityId = application.EntityId?.Trim() ?? string.Empty;
        application.ConsumerServices ??= [];
        application.SigningCertificates ??= [];
        application.Attributes ??= [];
        application.LogoutUrl = Clean(application.LogoutUrl);
        application.LogoutResponseUrl = Clean(application.LogoutResponseUrl);
        application.EncryptionCertificate = Clean(application.EncryptionCertificate);
        application.DefaultRelayState = Clean(application.DefaultRelayState);
        application.UpdatedAt = DateTime.UtcNow;

        var (error, field) = Check(application);
        return error == null ? (application, null, null) : (null, error, "saml." + field);
    }

    /// <summary>Checks that no other application has the entity identifier.</summary>
    public static async Task<string?> CheckEntityIdAsync(SamlApplicationDocument application, IIdPDatabase db, CancellationToken cancellationToken)
        => await db.SamlApplications.AnyAsync(a => a.EntityId == application.EntityId && a.ClientId != application.ClientId, cancellationToken)
            ? "Another application has that entity ID."
            : null;

    private static (string? Error, string? Field) Check(SamlApplicationDocument application)
    {
        if (application.EntityId.Length is 0 or > MaxEntityIdLength)
        {
            return ("The entity ID is required.", "entityId");
        }

        if (application.ConsumerServices.Count == 0 || !application.ConsumerServices.All(s => SamlOutgoingMessage.IsWebAddress(s?.Url)))
        {
            return ("The application needs an address that receives the assertions (ACS), with http or https.", "consumerServices");
        }

        if (application.ConsumerServices.DistinctBy(s => s.Index).Count() != application.ConsumerServices.Count)
        {
            return ("Each address needs its own index.", "consumerServices");
        }

        if (application.LogoutUrl != null && !SamlOutgoingMessage.IsWebAddress(application.LogoutUrl))
        {
            return ("The logout address is not valid.", "logoutUrl");
        }

        if (application.LogoutResponseUrl != null && (application.LogoutUrl == null || !SamlOutgoingMessage.IsWebAddress(application.LogoutResponseUrl)))
        {
            return ("The address of the logout answers is not valid, or it has no logout address.", "logoutResponseUrl");
        }

        if (application.AssertionLifetime is < 30 or > 3600)
        {
            return ("The assertions last between 30 seconds and an hour.", "assertionLifetime");
        }

        if (application.Attributes.Any(a => string.IsNullOrWhiteSpace(a?.Claim) || string.IsNullOrWhiteSpace(a.Name)))
        {
            return ("Each attribute needs a claim and a name.", "attributes");
        }

        return CheckCertificates(application);
    }

    private static (string? Error, string? Field) CheckCertificates(SamlApplicationDocument application)
    {
        const string invalid = "The certificate cannot be read, or it has no RSA key of at least 2048 bits.";
        var signing = application.SigningCertificates.Where(c => !string.IsNullOrWhiteSpace(c)).Select(ReadCertificate).ToList();
        if (signing.Contains(null))
        {
            return (invalid, "signingCertificates");
        }

        application.SigningCertificates = [.. signing.OfType<string>().Distinct()];
        if (application.RequireSignedRequests && application.SigningCertificates.Count == 0)
        {
            return ("Without a certificate of the application, its signature cannot be checked.", "signingCertificates");
        }

        if (application.EncryptionCertificate != null && (application.EncryptionCertificate = ReadCertificate(application.EncryptionCertificate)) == null)
        {
            return (invalid, "encryptionCertificate");
        }

        return application is { EncryptAssertions: true, EncryptionCertificate: null }
            ? ("Without an encryption certificate of the application, the assertions cannot be encrypted.", "encryptionCertificate")
            : (null, null);
    }

    /// <summary>The certificate in Base64, from that or from PEM, when its key is good enough.</summary>
    private static string? ReadCertificate(string value)
    {
        try
        {
            using var certificate = value.Contains("-----", StringComparison.Ordinal)
                ? X509Certificate2.CreateFromPem(value)
                : X509CertificateLoader.LoadCertificate(Convert.FromBase64String(value));
            using var key = certificate.GetRSAPublicKey();
            return key is { KeySize: >= 2048 } ? Convert.ToBase64String(certificate.RawData) : null;
        }
        catch (Exception ex) when (ex is CryptographicException or FormatException)
        {
            return null;
        }
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
