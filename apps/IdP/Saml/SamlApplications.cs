// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Saml;

/// <summary>Finds the applications of SAML that are registered and enabled.</summary>
public sealed class SamlApplications(IIdPDatabase db, IClientStore clients)
{
    /// <summary>The one with that entity identifier.</summary>
    /// <exception cref="SamlException">There is none.</exception>
    public async Task<(SamlApplicationDocument Application, Client Client)> GetByEntityIdAsync(string entityId, CancellationToken cancellationToken)
        => await WithClientAsync(await db.SamlApplications.FindAsync(a => a.EntityId == entityId, cancellationToken)) ?? throw NotFound();

    /// <summary>The one of that client.</summary>
    /// <exception cref="SamlException">There is none.</exception>
    public async Task<(SamlApplicationDocument Application, Client Client)> GetAsync(string clientId, CancellationToken cancellationToken)
        => await FindAsync(clientId, cancellationToken) ?? throw NotFound();

    public async Task<(SamlApplicationDocument Application, Client Client)?> FindAsync(string clientId, CancellationToken cancellationToken)
        => await WithClientAsync(await db.SamlApplications.FindAsync(a => a.ClientId == clientId, cancellationToken));

    /// <summary>Those of the clients given that have a logout, always in the same order.</summary>
    public async Task<IReadOnlyList<SamlApplicationDocument>> WithLogoutAsync(IEnumerable<string> clientIds, CancellationToken cancellationToken)
    {
        var ids = clientIds.ToList();
        return ids.Count == 0
            ? []
            : await db.SamlApplications.ListAsync(all => all.Where(a => ids.Contains(a.ClientId) && a.LogoutUrl != null).OrderBy(a => a.ClientId), cancellationToken);
    }

    /// <summary>
    /// Checks the signature of a message of the application: a signature that is there must be right, and it must be there when the
    /// application is registered so.
    /// </summary>
    /// <returns>Whether the message is surely of the application.</returns>
    /// <exception cref="SamlException">The signature is wrong, or missing.</exception>
    public static bool CheckSignature(SamlMessage message, SamlApplicationDocument application)
    {
        if (!message.IsSigned || application.SigningCertificates.Count == 0)
        {
            return application.RequireSignedRequests ? throw new SamlException("The application must sign its messages.") : false;
        }

        var certificates = application.SigningCertificates.Select(Load).ToList();
        try
        {
            return message.IsSignedBy(certificates) ? true : throw new SamlException("The signature of the message is not valid.");
        }
        finally
        {
            certificates.ForEach(c => c.Dispose());
        }
    }

    public static X509Certificate2 Load(string certificate) => X509CertificateLoader.LoadCertificate(Convert.FromBase64String(certificate));

    private async Task<(SamlApplicationDocument, Client)?> WithClientAsync(SamlApplicationDocument? application)
    {
        var client = application == null ? null : await clients.FindEnabledClientByIdAsync(application.ClientId);
        return client?.ProtocolType == OidcServerConstants.ProtocolTypes.Saml2p ? (application!, client) : null;
    }

    private static SamlException NotFound() => new("The application is not registered, or it is disabled.");
}
