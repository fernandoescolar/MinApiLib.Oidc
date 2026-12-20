// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Identity.MongoDB;

/// <summary>
/// A passkey (WebAuthn credential) of a user, kept in the user document.
/// </summary>
[BsonIgnoreExtraElements(Inherited = true)]
public class MongoUserPasskey
{
    /// <summary>
    /// The credential id.
    /// </summary>
    public byte[] CredentialId { get; set; } = default!;

    /// <summary>
    /// The public key.
    /// </summary>
    public byte[] PublicKey { get; set; } = default!;

    /// <summary>
    /// The name the user gave it.
    /// </summary>
    public string? Name { get; set; }

    /// <summary>
    /// When it was registered.
    /// </summary>
    public DateTimeOffset CreatedAt { get; set; }

    /// <summary>
    /// The signature counter.
    /// </summary>
    public long SignCount { get; set; }

    /// <summary>
    /// The transports the authenticator supports.
    /// </summary>
    public string[]? Transports { get; set; }

    /// <summary>
    /// Whether the authenticator verified the user (PIN or biometrics).
    /// </summary>
    public bool IsUserVerified { get; set; }

    /// <summary>
    /// Whether the credential can be synced between devices.
    /// </summary>
    public bool IsBackupEligible { get; set; }

    /// <summary>
    /// Whether the credential is synced between devices.
    /// </summary>
    public bool IsBackedUp { get; set; }

    /// <summary>
    /// The attestation object of the registration.
    /// </summary>
    public byte[] AttestationObject { get; set; } = [];

    /// <summary>
    /// The client data of the registration.
    /// </summary>
    public byte[] ClientDataJson { get; set; } = [];

    /// <summary>
    /// Creates the document from the <see cref="UserPasskeyInfo"/> of ASP.NET Core Identity.
    /// </summary>
    public static MongoUserPasskey From(UserPasskeyInfo passkey)
    {
        ArgumentNullException.ThrowIfNull(passkey);
        return new()
        {
            CredentialId = passkey.CredentialId,
            PublicKey = passkey.PublicKey,
            Name = passkey.Name,
            CreatedAt = passkey.CreatedAt,
            SignCount = passkey.SignCount,
            Transports = passkey.Transports,
            IsUserVerified = passkey.IsUserVerified,
            IsBackupEligible = passkey.IsBackupEligible,
            IsBackedUp = passkey.IsBackedUp,
            AttestationObject = passkey.AttestationObject,
            ClientDataJson = passkey.ClientDataJson
        };
    }

    /// <summary>
    /// Creates the <see cref="UserPasskeyInfo"/> of ASP.NET Core Identity.
    /// </summary>
    public UserPasskeyInfo ToInfo() => new(CredentialId, PublicKey, CreatedAt, (uint)SignCount, Transports, IsUserVerified, IsBackupEligible, IsBackedUp, AttestationObject, ClientDataJson)
    {
        Name = Name
    };
}
