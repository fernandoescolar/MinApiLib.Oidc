// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

var builder = WebApplication.CreateBuilder(args);

var settings = builder.Configuration.GetSection(IdPOptions.Section).Get<IdPOptions>() ?? new IdPOptions();
builder.Services.Configure<IdPOptions>(builder.Configuration.GetSection(IdPOptions.Section));

// The database: one for the server's stores, the users and the configuration of the identity provider.
var storage = StorageFactory.Create(builder.Configuration, settings, builder.Environment.ContentRootPath);
builder.Services.AddHostedService<StorageInitializer>();
storage.AddDatabase(builder.Services);

// The data protection keys live in the database too, so cookies and protected secrets work in every instance.
var dataProtection = builder.Services.AddDataProtection().SetApplicationName("MinApiLib.Oidc.IdP");
if (!string.IsNullOrWhiteSpace(settings.DataProtection.Certificate.Path))
{
    // A copy of the database has the keys encrypted: without the certificate, its cookies, signing keys and secrets are useless.
    CertificateFiles.Read(settings.DataProtection.Certificate, out var certificate);
    var readable = settings.DataProtection.PreviousCertificates.Select(previous =>
    {
        CertificateFiles.Read(previous, out var old);
        return old;
    });
    dataProtection.ProtectKeysWithCertificate(certificate).UnprotectKeysWithAnyCertificate([certificate, .. readable]);
}

builder.Services.AddSingleton<IConfigureOptions<Microsoft.AspNetCore.DataProtection.KeyManagement.KeyManagementOptions>>(sp =>
    new ConfigureOptions<Microsoft.AspNetCore.DataProtection.KeyManagement.KeyManagementOptions>(options => options.XmlRepository = sp.GetRequiredService<IXmlRepository>()));

// The OpenID Connect server.
var oidc = builder.Services.AddOidcServer(options =>
    {
        options.IssuerUri = string.IsNullOrWhiteSpace(settings.Issuer) ? null : settings.Issuer;
        options.KeyManagement.Enabled = true;
        if (settings.SigningAlgorithms is { Count: > 0 } algorithms)
        {
            options.KeyManagement.SigningAlgorithms = algorithms;
        }

        options.KeyManagement.RotationInterval = TimeSpan.FromDays(settings.SigningKeys.RotationDays);
        options.KeyManagement.PropagationTime = TimeSpan.FromDays(settings.SigningKeys.PropagationDays);
        options.KeyManagement.RetentionDuration = TimeSpan.FromDays(settings.SigningKeys.RetentionDays);
        // The other instances know of a revoked key within this time, and a rotated one signs after it.
        options.KeyManagement.KeyCacheDuration = TimeSpan.FromMinutes(1);

        options.JwtBearerGrant.Enabled = true;
        options.Authentication.EnforceAcrValues = true;
        options.Authentication.CookieSameSiteMode = settings.CookieSameSite;
        options.Authentication.CheckSessionCookieSameSiteMode = settings.CookieSameSite;

        options.Events.RaiseSuccessEvents = true;
        options.Events.RaiseFailureEvents = true;
        options.Events.RaiseErrorEvents = true;
        options.Events.RaiseInformationEvents = true;

        options.UserInteraction.LoginUrl = PageRoutes.Login;
        options.UserInteraction.LogoutUrl = PageRoutes.Logout;
        options.UserInteraction.ConsentUrl = PageRoutes.Consent;
        options.UserInteraction.ErrorUrl = PageRoutes.Error;
        options.UserInteraction.DeviceVerificationUrl = PageRoutes.Device;
        options.UserInteraction.DeviceVerificationUserCodeParameter = "user_code";
    })
    // The users of ASP.NET Core Identity in the tokens, and sessions that end when the user is disabled or the
    // security stamp changes.
    .AddAspNetIdentity<IdPUser, IdPProfileService>()
    // private_key_jwt, with the keys of the client, and client_secret_jwt, with a symmetric key stored encrypted.
    .AddJwtBearerClientAuthentication()
    .AddClientSecretJwtAuthentication<SymmetricKeySecretValidator>()
    .AddCustomTokenRequestValidator<CurrentRolesOnRefresh>();
storage.AddServerStores(oidc);
builder.Services.AddSingleton<SymmetricKeys>();

// Redis, when configured: the distributed cache (device flow throttling, user code attempts) is shared by every
// instance, and each DPoP proof and client assertion is accepted once across all of them.
var redisConnection = builder.Configuration.GetConnectionString("Redis");
if (!string.IsNullOrWhiteSpace(redisConnection))
{
    builder.Services.AddStackExchangeRedisCache(options =>
    {
        options.Configuration = redisConnection;
        options.InstanceName = "idp:";
    });
    oidc.AddRedisReplayCache();
}
builder.Services.AddTransient<IEventSink, DatabaseEventSink>();

// Access tokens of this server with the OidcServerApi scope can call the administration API too.
builder.Services.AddLocalApiAuthentication();

// SCIM 2.0 provisioning (/scim/v2) over the users and groups, authenticated by the SCIM tokens of the administration console.
builder.Services.AddScim(options =>
    {
        options.BaseUrl = async http => (await http.RequestServices.GetRequiredService<IIssuerNameService>().GetCurrentAsync()).TrimEnd('/') + ScimConstants.Path;
        options.DocumentationUri = "https://github.com/fernandoescolar/MinApiLib.Oidc/blob/main/apps/IdP/README.md";
        options.AuthenticationDescription = "A SCIM token created in the administration console, or an access token of this server for the OidcServerApi scope issued to an administrator.";
    })
    .AddUserProvider<IdPScimUserProvider>()
    .AddGroupProvider<IdPScimGroupProvider>()
    .AddAuthenticator<ScimTokenAuthenticator>();

// The users, with ASP.NET Core Identity over MongoDB: passwords, lockout, e-mail tokens, TOTP, recovery codes, passkeys.
builder.Services.AddSingleton<LdapNames>();
if (settings.Ldap.Enabled)
{
    builder.Services.AddSingleton<LdapCertificate>();
    builder.Services.AddSingleton<IConfigureOptions<LdapServerOptions>, LdapServerSettings>();
}

var identity = builder.Services.AddIdentityCore<IdPUser>(options =>
    {
        options.User.RequireUniqueEmail = false;
        options.User.AllowedUserNameCharacters = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789-._@+";
        options.Password.RequiredLength = settings.Password.RequiredLength;
        options.Password.RequireDigit = settings.Password.RequireDigit;
        options.Password.RequireUppercase = settings.Password.RequireUppercase;
        options.Password.RequireLowercase = settings.Password.RequireLowercase;
        options.Password.RequireNonAlphanumeric = settings.Password.RequireNonAlphanumeric;
        options.Lockout.MaxFailedAccessAttempts = settings.Password.MaxFailedAttempts;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(settings.Password.LockoutMinutes);
        options.Lockout.AllowedForNewUsers = true;
        options.Tokens.AuthenticatorIssuer = settings.Name;
    })
    .AddRoles<IdPRole>()
    .AddDefaultTokenProviders();
storage.AddIdentityStores(identity);
builder.Services.TryAddScoped<IPasskeyHandler<IdPUser>, PasskeyHandler<IdPUser>>();
builder.Services.Configure<IdentityPasskeyOptions>(options =>
{
    // Discoverable passkeys, so the user signs in without typing a user name.
    options.ResidentKeyRequirement = "required";
    options.UserVerificationRequirement = "preferred";
    options.ValidateOrigin = context => ValueTask.FromResult(
        !context.CrossOrigin &&
        string.Equals(context.Origin, $"{context.HttpContext.Request.Scheme}://{context.HttpContext.Request.Host}", StringComparison.OrdinalIgnoreCase));
});

// External OpenID Connect providers, registered from the database at run time.
builder.Services.AddSingleton<IPostConfigureOptions<OpenIdConnectOptions>, OpenIdConnectPostConfigureOptions>();
builder.Services.AddSingleton<DynamicSchemeManager>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<DynamicSchemeManager>());

// E-mail.
if (string.IsNullOrWhiteSpace(settings.Email.Smtp.Host))
{
    builder.Services.AddSingleton<IEmailSender, LogEmailSender>();
}
else
{
    // Without it the links would start with the host of the request, which the caller writes: asking for the password of
    // somebody else with another host would send its owner a link that gives the token away.
    if (string.IsNullOrWhiteSpace(settings.Issuer))
    {
        throw new InvalidOperationException("Set the public URL of this server in IdP:Issuer (IdP__Issuer): the links of the e-mails start with it.");
    }

    builder.Services.AddSingleton<IEmailSender, SmtpEmailSender>();
}

builder.Services.AddSingleton<EmailQueue>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<EmailQueue>());

builder.Services.AddSingleton<EmailTemplates>();

// The pages (React, ClientApp/) and the JSON APIs behind them.
builder.Services.AddAntiforgery(options => options.HeaderName = AntiforgeryModel.Header);
builder.Services.AddValidatorsFromAssembly();
// Messages name the field, not its path in the request: 'Name', not 'Body Name'.
ValidatorOptions.Global.DisplayNameResolver = (_, member, _) => member?.Name;
builder.Services.AddSingleton<SpaPages>();
builder.Services.TryAddSingleton(TimeProvider.System);
builder.Services.AddSingleton<AdminSetup>();
builder.Services.AddSingleton<SetupAttempts>();
builder.Services.AddSingleton<AdminAccess>();
builder.Services.AddSingleton<SignInGate>();
builder.Services.AddSingleton<ExternalLink>();
builder.Services.AddScoped<UserTokens>();
builder.Services.AddScoped<ScimAdministrators>();
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy(RateLimits.SignIn, RateLimits.Partition);
    options.OnRejected = async (context, cancellationToken) =>
    {
        context.HttpContext.Response.Headers.RetryAfter = "60";
        await context.HttpContext.Response.WriteAsync("Too many requests from your address. Try again in a minute.", cancellationToken);
    };
});
builder.Services.AddSingleton<DirectoryConnector>();
builder.Services.AddSingleton<DirectoryAttempts>();
builder.Services.AddScoped<DirectoryUsers>();
builder.Services.AddSingleton<DirectorySync>();
builder.Services.AddSingleton<DirectorySyncService>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<DirectorySyncService>());
builder.Services.AddSingleton<PasskeyState>();
builder.Services.AddSingleton<MfaState>();
builder.Services.AddScoped<FlowPageRenderer>();
builder.Services.AddScoped<LoginRenderer>();
builder.Services.AddScoped<AccountEmails>();
builder.Services.AddHostedService<Bootstrap>();
if (settings.Ldap.Enabled)
{
    // After the bootstrap, so the database is ready for the first client.
    builder.Services.AddLdapServer()
        .AddContainer<LdapUsers>()
        .AddContainer<LdapGroups>()
        .AddAuthenticator<LdapAccountAuthenticator>();
}

// SAML 2.0, for the applications that do not know OpenID Connect.
builder.Services.AddSingleton<SamlState>();
builder.Services.AddSingleton<SamlCertificates>();
builder.Services.AddScoped<SamlAddresses>();
builder.Services.AddScoped<SamlApplications>();
builder.Services.AddScoped<SamlUsers>();
builder.Services.AddScoped<SamlSignIn>();
builder.Services.AddScoped<SamlLogout>();
builder.Services.AddTransient<IReturnUrlParser, SamlReturnUrlParser>();

builder.Services.AddHealthChecks().AddCheck<DatabaseHealthCheck>("database");

if (settings.ForwardedHeaders)
{
    builder.Services.Configure<ForwardedHeadersOptions>(options =>
    {
        options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto | ForwardedHeaders.XForwardedHost;
        options.KnownIPNetworks.Clear();
        options.KnownProxies.Clear();
    });
}

var app = builder.Build();

if (settings.ForwardedHeaders)
{
    app.UseForwardedHeaders();
}

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
    if (string.IsNullOrWhiteSpace(settings.DataProtection.Certificate.Path))
    {
        app.Logger.LogWarning("The keys that protect the cookies, the signing keys and the secrets are in the database unencrypted: whoever gets a copy of it can use them. Set a certificate in IdP:DataProtection:Certificate:Path.");
    }
}

app.UseMiddleware<SecurityHeadersMiddleware>();
app.CatchOperationCanceled(); // a request the client aborted answers 499, not an error
app.UseStaticFiles();
app.UseRouting();
app.UseMiddleware<SetupRedirectMiddleware>();
app.UseOidcServer();
app.UseRateLimiter();
app.UseAntiforgery();

app.MapHealthChecks("/health");
app.MapOidcServer();  // the protocol endpoints
app.MapScim();        // SCIM provisioning
app.MapEndpoints();   // the pages and the APIs (MinApiLib records in Features/)

app.Run();

/// <summary>Lets the tests host the application with <c>WebApplicationFactory&lt;Program&gt;</c>.</summary>

public partial class Program;
