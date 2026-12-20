// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Server.Features.Tokens.Grants;

/// <summary>
/// Validates JWT bearer (<c>urn:ietf:params:oauth:grant-type:jwt-bearer</c>, RFC 7523 section 2.1) token requests: the
/// <c>assertion</c> is a JWT of a <see cref="TrustedIssuer"/> that names a user of this server. Only access tokens are
/// issued, never refresh tokens: the client gets a new assertion instead.
/// </summary>
internal sealed class JwtBearerGrantValidator : ITokenRequestGrantValidator
{
    private const string ReplayPurpose = nameof(JwtBearerGrantValidator);

    private readonly ITrustedIssuerStore _issuers;
    private readonly ITrustedIssuerKeyService _keys;
    private readonly IJwtBearerSubjectResolver _subjects;
    private readonly IIssuerNameService _issuerName;
    private readonly IReplayCache _replayCache;
    private readonly TokenRequestScopeValidator _scopeValidator;
    private readonly IProfileService _profile;
    private readonly TimeProvider _clock;

    public JwtBearerGrantValidator(ITrustedIssuerStore issuers, ITrustedIssuerKeyService keys, IJwtBearerSubjectResolver subjects,
        IIssuerNameService issuerName, IReplayCache replayCache, TokenRequestScopeValidator scopeValidator, IProfileService profile, TimeProvider clock)
    {
        _issuers = issuers;
        _keys = keys;
        _subjects = subjects;
        _issuerName = issuerName;
        _replayCache = replayCache;
        _scopeValidator = scopeValidator;
        _profile = profile;
        _clock = clock;
    }

    public async Task<TokenRequestValidationResult> ValidateAsync(TokenRequestValidationContext context)
    {
        var request = context.Request;
        context.Logger.StartJwtBearerValidation();

        if (!request.Client.AllowedGrantTypes.Contains(GrantType.JwtBearer))
        {
            context.LogError("Client not authorized for the JWT bearer grant, check the AllowedGrantTypes setting", new { clientId = request.Client.ClientId });
            return context.Invalid(OidcConstants.TokenErrors.UnauthorizedClient);
        }

        var assertion = context.Parameters.Get(OidcConstants.TokenRequest.Assertion);
        if (assertion.IsMissing())
        {
            context.LogError("assertion is missing");
            return context.Invalid(OidcConstants.TokenErrors.InvalidRequest, "assertion is required");
        }

        if (assertion.Length > context.Options.InputLengthRestrictions.Jwt)
        {
            context.LogError("assertion is too long");
            return InvalidAssertion(context);
        }

        var (issuer, token) = await ValidateAssertionAsync(assertion, context);
        if (issuer == null || token == null)
        {
            return InvalidAssertion(context);
        }

        // The scopes before the replay check, so a mistake in them does not spend the assertion.
        if (await ValidateScopesAsync(context, issuer) is { } scopeError)
        {
            return scopeError;
        }

        var claims = token.Claims.ToList();
        var subjectId = await _subjects.ResolveAsync(issuer, token.Subject, claims);
        if (subjectId.IsMissing())
        {
            context.LogError("The subject of the assertion is not a user", new { issuer = issuer.Issuer });
            return InvalidAssertion(context);
        }

        var subject = CreateSubject(subjectId, issuer);
        var isActive = new IsActiveContext(subject, request.Client, OidcServerConstants.ProfileIsActiveCallers.JwtBearerValidation);
        await _profile.IsActiveAsync(isActive);
        if (!isActive.IsActive)
        {
            context.LogError("User has been disabled", new { subjectId });
            return InvalidAssertion(context);
        }

        if (!await TryUseOnceAsync(context, issuer, token))
        {
            return InvalidAssertion(context);
        }

        request.Subject = subject;
        request.JwtBearerAssertion = new ValidatedJwtBearerAssertion { Issuer = issuer, Claims = claims };

        context.Logger.JwtBearerValidationSuccess(request.Client.ClientId, issuer.Issuer);
        return context.Valid();
    }

    // One answer for every problem with the assertion; the log has the reason.
    private static TokenRequestValidationResult InvalidAssertion(TokenRequestValidationContext context)
        => context.Invalid(OidcConstants.TokenErrors.InvalidGrant, "invalid assertion");

    private async Task<(TrustedIssuer? Issuer, JsonWebToken? Token)> ValidateAssertionAsync(string assertion, TokenRequestValidationContext context)
    {
        var handler = new JsonWebTokenHandler { MapInboundClaims = false };
        if (!TryRead(handler, assertion, out var unvalidated) || unvalidated.Issuer.IsMissing() || unvalidated.Subject.IsMissing())
        {
            context.LogError("assertion is not a JWT with iss and sub");
            return default;
        }

        var issuer = await _issuers.FindByIssuerAsync(unvalidated.Issuer);
        if (issuer is not { Enabled: true })
        {
            context.LogError("The issuer of the assertion is not trusted", new { issuer = unvalidated.Issuer });
            return default;
        }

        if (issuer.AllowedClients.Count > 0 && !issuer.AllowedClients.Contains(context.Request.Client.ClientId))
        {
            context.LogError("Client not allowed to present assertions of the issuer", new { issuer = issuer.Issuer, clientId = context.Request.Client.ClientId });
            return default;
        }

        Microsoft.IdentityModel.Tokens.TokenValidationResult result;
        try
        {
            result = await ValidateSignatureAsync(handler, assertion, issuer, refreshKeys: false, context.Options);
            if (!result.IsValid && result.Exception is SecurityTokenSignatureKeyNotFoundException && issuer.JsonWebKeySet.IsMissing())
            {
                result = await ValidateSignatureAsync(handler, assertion, issuer, refreshKeys: true, context.Options);
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or InvalidOperationException or ArgumentException or JsonException)
        {
            context.Logger.TrustedIssuerKeysError(ex, issuer.Issuer);
            return default;
        }

        if (!result.IsValid)
        {
            context.LogError("Invalid assertion", new { issuer = issuer.Issuer, error = result.Exception?.GetType().Name });
            return default;
        }

        var token = (JsonWebToken)result.SecurityToken;

        // RFC 7523 section 3: an expiration unreasonably far in the future may be refused.
        if (token.ValidTo > _clock.GetUtcNow().UtcDateTime + context.Options.JwtBearerGrant.MaximumAssertionLifetime + context.Options.JwtBearerGrant.ClockSkew)
        {
            context.LogError("The assertion expires too far in the future (JwtBearerGrantOptions.MaximumAssertionLifetime)", new { issuer = issuer.Issuer });
            return default;
        }

        return (issuer, token);
    }

    private static bool TryRead(JsonWebTokenHandler handler, string assertion, [NotNullWhen(true)] out JsonWebToken? token)
    {
        try
        {
            token = handler.ReadJsonWebToken(assertion);
            return true;
        }
        catch (ArgumentException)
        {
            token = null;
            return false;
        }
    }

    private async Task<Microsoft.IdentityModel.Tokens.TokenValidationResult> ValidateSignatureAsync(
        JsonWebTokenHandler handler, string assertion, TrustedIssuer issuer, bool refreshKeys, OidcServerOptions options)
    {
        var serverIssuer = await _issuerName.GetCurrentAsync();
        return await handler.ValidateTokenAsync(assertion, new TokenValidationParameters
        {
            IssuerSigningKeys = await _keys.GetKeysAsync(issuer, refreshKeys),
            ValidateIssuerSigningKey = true,
            ValidIssuer = issuer.Issuer,
            // RFC 7523 section 3: this server is the audience, by its issuer identifier or its token endpoint.
            ValidAudiences = [serverIssuer, string.Concat(serverIssuer.EnsureTrailingSlash(), Constants.ProtocolRoutePaths.Token)],
            RequireSignedTokens = true,
            RequireExpirationTime = true,
            ValidAlgorithms = issuer.AllowedSigningAlgorithms.Count > 0
                ? issuer.AllowedSigningAlgorithms.Intersect(OidcServerConstants.SupportedSigningAlgorithms, StringComparer.Ordinal).DefaultIfEmpty("none-allowed")
                : OidcServerConstants.SupportedSigningAlgorithms,
            ClockSkew = options.JwtBearerGrant.ClockSkew
        });
    }

    private async Task<TokenRequestValidationResult?> ValidateScopesAsync(TokenRequestValidationContext context, TrustedIssuer issuer)
    {
        var request = context.Request;

        var error = await _scopeValidator.ValidateAsync(context, ignoreImplicitOfflineAccess: true);
        if (error != null)
        {
            return context.Invalid(error);
        }

        if (request.ValidatedResources.Resources.OfflineAccess)
        {
            context.LogError("The JWT bearer grant does not issue refresh tokens", new { clientId = request.Client.ClientId });
            return context.Invalid(OidcConstants.TokenErrors.InvalidScope);
        }

        if (issuer.AllowedScopes.Count > 0 &&
            request.ValidatedResources.ParsedScopes.FirstOrDefault(s => !issuer.AllowedScopes.Contains(s.ParsedName)) is { } refused)
        {
            context.LogError("Scope not allowed for the issuer of the assertion", new { issuer = issuer.Issuer, scope = refused.ParsedName });
            return context.Invalid(OidcConstants.TokenErrors.InvalidScope);
        }

        return null;
    }

    private async Task<bool> TryUseOnceAsync(TokenRequestValidationContext context, TrustedIssuer issuer, JsonWebToken token)
    {
        var options = context.Options.JwtBearerGrant;
        if (token.Id.IsMissing())
        {
            if (options.RequireJwtId)
            {
                context.LogError("The assertion has no jti (JwtBearerGrantOptions.RequireJwtId)", new { issuer = issuer.Issuer });
            }

            return !options.RequireJwtId;
        }

        // Hashed: a jti is unique for its issuer only, and both can be of any length.
        var handle = $"{issuer.Issuer}\n{token.Id}".Sha256();
        if (await _replayCache.TryAddAsync(ReplayPurpose, handle, new DateTimeOffset(token.ValidTo, TimeSpan.Zero) + options.ClockSkew))
        {
            return true;
        }

        context.LogError("The assertion was already used", new { issuer = issuer.Issuer });
        return false;
    }

    // Nothing else of the assertion is carried over: the claims of the user come from the profile service.
    private ClaimsPrincipal CreateSubject(string subjectId, TrustedIssuer issuer)
        => Principal.Create(GrantType.JwtBearer,
            new Claim(JwtClaimTypes.Subject, subjectId),
            new Claim(JwtClaimTypes.AuthenticationTime, _clock.GetUtcNow().ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture), ClaimValueTypes.Integer64),
            new Claim(JwtClaimTypes.IdentityProvider, issuer.Issuer),
            new Claim(JwtClaimTypes.AuthenticationMethod, GrantType.JwtBearer));
}
