// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP;

/// <summary>
/// The configuration of the identity provider, bound from the <c>IdP</c> section (<c>IdP__Name</c>, ... as environment
/// variables).
/// </summary>
public sealed class IdPOptions
{
    public const string Section = "IdP";

    /// <summary>The name shown on the pages and in the e-mails.</summary>
    public string Name { get; set; } = "MinApiLib IdP";

    /// <summary>
    /// The issuer (<c>iss</c>) and the base of the protocol endpoints. Leave it empty to use the URL the request came
    /// in on, as seen through the forwarded headers.
    /// </summary>
    public string? Issuer { get; set; }

    /// <summary>
    /// Whether to honour <c>X-Forwarded-For</c>, <c>X-Forwarded-Proto</c> and <c>X-Forwarded-Host</c> from a reverse
    /// proxy. On by default: the container runs behind one.
    /// </summary>
    public bool ForwardedHeaders { get; set; } = true;

    /// <summary>
    /// The algorithms the server signs the tokens with, each with its own key, created and rotated by it. The first one is the
    /// default, and the others are for the clients and APIs that allow only them. RS256 when empty.
    /// </summary>
    public List<string>? SigningAlgorithms { get; set; }

    public SigningKeyOptions SigningKeys { get; set; } = new();

    public StorageOptions Storage { get; set; } = new();

    /// <summary>The name of the database in MongoDB. The other databases have it in the connection string.</summary>
    public string Database { get; set; } = "idp";

    /// <summary>
    /// The <c>SameSite</c> mode of the session cookies: <c>Lax</c> (the default) works everywhere, over HTTP too;
    /// <c>None</c> also lets the check-session iframe see the session from other sites, and needs HTTPS.
    /// </summary>
    public Microsoft.AspNetCore.Http.SameSiteMode CookieSameSite { get; set; } = Microsoft.AspNetCore.Http.SameSiteMode.Lax;

    public RegistrationOptions Registration { get; set; } = new();

    public AdminOptions Admin { get; set; } = new();

    public SetupOptions Setup { get; set; } = new();

    public EmailOptions Email { get; set; } = new();

    public EventsRetentionOptions Events { get; set; } = new();

    public PasswordOptions Password { get; set; } = new();

    public SignInOptions SignIn { get; set; } = new();

    public ProfileOptions Profile { get; set; } = new();

    public ScimOptions Scim { get; set; } = new();

    public DataProtectionOptions DataProtection { get; set; } = new();

    public LdapOptions Ldap { get; set; } = new();

    public SamlOptions Saml { get; set; } = new();

    public SeedOptions Seed { get; set; } = new();

    /// <summary>When the server changes the keys it signs the tokens with.</summary>
    public sealed class SigningKeyOptions
    {
        /// <summary>How many days a key signs, counted from its creation.</summary>
        public int RotationDays { get; set; } = 90;

        /// <summary>How many days the next key is published before it signs, for the applications that read the key set rarely.</summary>
        public int PropagationDays { get; set; } = 14;

        /// <summary>
        /// How many days a key stays published after it signed for the last time. Longer than the lifetime of the tokens, which
        /// are not valid without it.
        /// </summary>
        public int RetentionDays { get; set; } = 14;
    }

    public sealed class StorageOptions
    {
        /// <summary>
        /// The database to use. Without it, MongoDB when there is a <c>ConnectionStrings:Mongo</c>, PostgreSQL when there
        /// is a <c>ConnectionStrings:Postgres</c>, and otherwise a SQLite file.
        /// </summary>
        public StorageProvider? Provider { get; set; }
    }

    public sealed class RegistrationOptions
    {
        /// <summary>Whether users can create their own account on the login page.</summary>
        public bool Enabled { get; set; } = true;

        /// <summary>Whether a new account must verify its e-mail before it can sign in.</summary>
        public bool RequireEmailVerification { get; set; }
    }

    public sealed class AdminOptions
    {
        /// <summary>
        /// The first administrator, created at startup when no user has the <c>admin</c> role yet and there is a
        /// <see cref="Password"/>. Without one, somebody creates it on the <c>/setup</c> page with a setup code.
        /// </summary>
        public string UserName { get; set; } = "admin";

        public string? Password { get; set; }

        public string? Email { get; set; }
    }

    public sealed class SetupOptions
    {
        /// <summary>
        /// The code that the <c>/setup</c> page asks for to create the first administrator, of at least 8 characters.
        /// Without it, each instance generates one and writes it to its log.
        /// </summary>
        public string? Code { get; set; }

        /// <summary>How long a generated code works. The page generates another when it has expired.</summary>
        public int CodeLifetimeMinutes { get; set; } = 60;
    }

    public sealed class EmailOptions
    {
        /// <summary>The sender address. Without an SMTP host, e-mails are not sent.</summary>
        public string From { get; set; } = "no-reply@localhost";

        public string? FromName { get; set; }

        /// <summary>
        /// Without an SMTP host, whether the log has the whole e-mail. Its links give access to the accounts, so by default
        /// only in development.
        /// </summary>
        public bool? LogContents { get; set; }

        public SmtpOptions Smtp { get; set; } = new();
    }

    public sealed class SmtpOptions
    {
        public string? Host { get; set; }

        public int Port { get; set; } = 587;

        public string? UserName { get; set; }

        public string? Password { get; set; }

        /// <summary>Use an implicit TLS connection (SMTPS, usually port 465). Otherwise STARTTLS is used when the server offers it.</summary>
        public bool UseSsl { get; set; }
    }

    public sealed class EventsRetentionOptions
    {
        /// <summary>How many days the audit events are kept.</summary>
        public int RetentionDays { get; set; } = 30;
    }

    public sealed class PasswordOptions
    {
        public int RequiredLength { get; set; } = 8;

        public bool RequireDigit { get; set; }

        public bool RequireUppercase { get; set; }

        public bool RequireLowercase { get; set; }

        public bool RequireNonAlphanumeric { get; set; }

        /// <summary>Failed sign-ins before the account is locked for <see cref="LockoutMinutes"/>.</summary>
        public int MaxFailedAttempts { get; set; } = 5;

        public int LockoutMinutes { get; set; } = 5;
    }

    public sealed class SignInOptions
    {
        /// <summary>How many times a minute one address can send the forms of the sign-in, the registration and the forgotten password. Zero for no limit.</summary>
        public int RequestsPerMinute { get; set; } = 100;

        /// <summary>How long after signing in a user can change its password, its second factor and its other ways to sign in, without signing in again.</summary>
        public int RecentMinutes { get; set; } = 15;
    }

    public sealed class ProfileOptions
    {
        /// <summary>
        /// The attributes that users can write about themselves, which become claims: <c>nickname</c>, <c>picture</c>,
        /// <c>locale</c> and the others of the OpenID Connect profile by default. Never one that an application uses to decide.
        /// </summary>
        public List<string>? EditableAttributes { get; set; }
    }

    public sealed class ScimOptions
    {
        /// <summary>Lets the SCIM tokens create, change and delete administrators, and the groups that give the role. Off by default.</summary>
        public bool AllowAdministrators { get; set; }
    }

    /// <summary>The keys that protect the cookies, the signing keys and the stored secrets. They are in the database too.</summary>
    public sealed class DataProtectionOptions
    {
        /// <summary>The RSA certificate that encrypts those keys, so a copy of the database is not enough to use them.</summary>
        public CertificateOptions Certificate { get; set; } = new();

        /// <summary>The certificates used before, to read the keys encrypted with them.</summary>
        public List<CertificateOptions> PreviousCertificates { get; set; } = [];
    }

    /// <summary>The LDAP server, which lets other applications read the users and groups. Off by default.</summary>
    public sealed class LdapOptions
    {
        public bool Enabled { get; set; }

        /// <summary>The name everything is under.</summary>
        public string BaseDn { get; set; } = "dc=example,dc=com";

        /// <summary>The address to listen on; all of them by default.</summary>
        public string? Address { get; set; }

        /// <summary>The port that starts in clear and changes to TLS with StartTLS. Empty for none.</summary>
        public int? Port { get; set; } = 389;

        /// <summary>The port with TLS from the start, when there is a certificate. Empty for none.</summary>
        public int? TlsPort { get; set; } = 636;

        public CertificateOptions Certificate { get; set; } = new();

        /// <summary>Accepts passwords without TLS. Only for a trusted network.</summary>
        public bool AllowPasswordsInClear { get; set; }

        /// <summary>
        /// Lets applications check the password of a user with a bind. Never for users with a second factor, which a bind
        /// cannot ask for.
        /// </summary>
        public bool AllowUsers { get; set; }
    }

    /// <summary>The certificate that signs for the applications of SAML, created by the server.</summary>
    public sealed class SamlOptions
    {
        /// <summary>How many days a new certificate is valid. It does not change by itself: the applications have a copy.</summary>
        public int CertificateLifetimeDays { get; set; } = 1095;

        /// <summary>How many days before its end the console starts to warn.</summary>
        public int CertificateWarningDays { get; set; } = 60;
    }

    public sealed class CertificateOptions
    {
        /// <summary>A PEM file with the certificate and its chain, or a PFX file. It is read again when it changes.</summary>
        public string? Path { get; set; }

        /// <summary>The PEM file of the private key, when it is not in <see cref="Path"/>.</summary>
        public string? KeyPath { get; set; }

        /// <summary>The password of the PFX file.</summary>
        public string? Password { get; set; }
    }

    /// <summary>
    /// Configuration written to the database at startup when it does not exist yet. Existing documents are not
    /// changed, so the administration console stays the source of truth once the server runs.
    /// </summary>
    public sealed class SeedOptions
    {
        public List<Client> Clients { get; set; } = [];

        public List<IdentityResource> IdentityResources { get; set; } = [];

        public List<ApiScope> ApiScopes { get; set; } = [];

        public List<ApiResource> ApiResources { get; set; } = [];
    }
}
