// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Server.Features.Tokens.Grants;

/// <summary>
/// Validates token exchange (<c>urn:ietf:params:oauth:grant-type:token-exchange</c>, RFC 8693) token requests.
/// </summary>
/// <remarks>
/// The <c>subject_token</c> (and the optional <c>actor_token</c>) must be tokens issued by this server. Without an
/// actor token the request is an impersonation: the issued token has the subject of the subject token and no
/// <c>act</c> claim. With an actor token it is a delegation: the issued token also carries an <c>act</c> claim that
/// identifies the actor, with the previous actors of the subject token nested in it. Only access tokens are issued,
/// never refresh tokens.
/// </remarks>
internal sealed class TokenExchangeGrantValidator : ITokenRequestGrantValidator
{
    /// <summary>
    /// Claims of the subject token that describe that token, not the subject, and so are not carried over.
    /// </summary>
    private static readonly FrozenSet<string> TokenClaimTypes = new[]
    {
        JwtClaimTypes.Issuer,
        JwtClaimTypes.Audience,
        JwtClaimTypes.Expiration,
        JwtClaimTypes.NotBefore,
        JwtClaimTypes.IssuedAt,
        JwtClaimTypes.JwtId,
        JwtClaimTypes.Scope,
        JwtClaimTypes.ClientId,
        JwtClaimTypes.Confirmation,
        JwtClaimTypes.Actor,
        JwtClaimTypes.MayAct,
        JwtClaimTypes.Nonce,
        JwtClaimTypes.AccessTokenHash,
        JwtClaimTypes.AuthorizationCodeHash,
        JwtClaimTypes.StateHash,
        JwtClaimTypes.AuthorizedParty,
        JwtClaimTypes.ReferenceTokenId
    }.ToFrozenSet(StringComparer.Ordinal);

    private readonly ITokenValidator _tokenValidator;
    private readonly TokenRequestScopeValidator _scopeValidator;
    private readonly IProfileService _profile;
    private readonly TimeProvider _clock;

    public TokenExchangeGrantValidator(ITokenValidator tokenValidator, TokenRequestScopeValidator scopeValidator, IProfileService profile, TimeProvider clock)
    {
        _tokenValidator = tokenValidator;
        _scopeValidator = scopeValidator;
        _profile = profile;
        _clock = clock;
    }

    public async Task<TokenRequestValidationResult> ValidateAsync(TokenRequestValidationContext context)
    {
        var request = context.Request;
        context.Logger.StartTokenExchangeValidation();

        if (!context.Options.TokenExchange.Enabled)
        {
            context.LogError("Token exchange is disabled (TokenExchangeOptions.Enabled)");
            return context.Invalid(OidcConstants.TokenErrors.UnsupportedGrantType);
        }

        if (!request.Client.AllowedGrantTypes.Contains(GrantType.TokenExchange))
        {
            context.LogError("Client not authorized for token exchange, check the AllowedGrantTypes setting", new { clientId = request.Client.ClientId });
            return context.Invalid(OidcConstants.TokenErrors.UnauthorizedClient);
        }

        if (ReadParameters(context, out var exchange) is { } parametersError)
        {
            return parametersError;
        }

        var (tokensError, subjectClaims, actorClaims) = await ValidateTokensAsync(exchange, context);
        if (tokensError != null)
        {
            return tokensError;
        }

        // RFC 8693 section 4.4: a may_act claim in the subject token names who may act for the subject.
        var mayActError = ValidateMayAct(subjectClaims, actorClaims, request.Client, context);
        if (mayActError != null)
        {
            return mayActError;
        }

        var hasSubject = subjectClaims.Any(c => c.Type == JwtClaimTypes.Subject);
        if (await ValidateResourcesAsync(context, exchange.Audiences, hasSubject) is { } resourcesError)
        {
            return resourcesError;
        }

        if (hasSubject && await SetSubjectAsync(context, subjectClaims) is { } subjectError)
        {
            return subjectError;
        }

        request.TokenExchange = new ValidatedTokenExchange
        {
            SubjectTokenType = exchange.SubjectTokenType,
            SubjectTokenClaims = subjectClaims,
            ActorTokenType = actorClaims != null ? exchange.ActorTokenType : null,
            ActorTokenClaims = actorClaims,
            RequestedTokenType = exchange.RequestedTokenType,
            Audiences = exchange.Audiences,
            Actor = actorClaims != null ? CreateActor(actorClaims, subjectClaims) : null
        };

        context.Logger.TokenExchangeValidationSuccess(request.Client.ClientId);
        return context.Valid();
    }

    // The parameters of RFC 8693 section 2.1: subject and actor tokens with their types, requested type, audiences.
    private static TokenRequestValidationResult? ReadParameters(TokenRequestValidationContext context, out ExchangeParameters exchange)
    {
        var options = context.Options.TokenExchange;
        var parameters = context.Parameters;
        exchange = null!;

        // RFC 8693 section 2.1: the subject token and its type are required.
        var subjectToken = parameters.Get(OidcConstants.TokenRequest.SubjectToken);
        if (subjectToken.IsMissing())
        {
            context.LogError("subject_token is missing");
            return context.Invalid(OidcConstants.TokenErrors.InvalidRequest, "subject_token is required");
        }

        var subjectTokenType = parameters.Get(OidcConstants.TokenRequest.SubjectTokenType);
        if (subjectTokenType.IsMissing())
        {
            context.LogError("subject_token_type is missing");
            return context.Invalid(OidcConstants.TokenErrors.InvalidRequest, "subject_token_type is required");
        }

        if (!options.SubjectTokenTypes.Contains(subjectTokenType))
        {
            context.LogError("Unsupported subject_token_type", new { subjectTokenType });
            return context.Invalid(OidcConstants.TokenErrors.InvalidRequest, "unsupported subject_token_type");
        }

        // The actor token is optional, but comes with its type.
        var actorToken = parameters.Get(OidcConstants.TokenRequest.ActorToken);
        var actorTokenType = parameters.Get(OidcConstants.TokenRequest.ActorTokenType);

        if (actorToken.IsMissing())
        {
            if (actorTokenType.IsPresent())
            {
                context.LogError("actor_token_type without actor_token");
                return context.Invalid(OidcConstants.TokenErrors.InvalidRequest, "actor_token is required with actor_token_type");
            }

            if (options.RequireActorToken)
            {
                context.LogError("actor_token is missing (TokenExchangeOptions.RequireActorToken)");
                return context.Invalid(OidcConstants.TokenErrors.InvalidRequest, "actor_token is required");
            }
        }
        else
        {
            if (actorTokenType.IsMissing())
            {
                context.LogError("actor_token without actor_token_type");
                return context.Invalid(OidcConstants.TokenErrors.InvalidRequest, "actor_token_type is required with actor_token");
            }

            if (!options.ActorTokenTypes.Contains(actorTokenType))
            {
                context.LogError("Unsupported actor_token_type", new { actorTokenType });
                return context.Invalid(OidcConstants.TokenErrors.InvalidRequest, "unsupported actor_token_type");
            }
        }

        // Only access tokens are issued.
        var requestedTokenType = parameters.Get(OidcConstants.TokenRequest.RequestedTokenType);
        if (requestedTokenType.IsMissing())
        {
            requestedTokenType = OidcConstants.TokenTypeIdentifiers.AccessToken;
        }
        else if (requestedTokenType != OidcConstants.TokenTypeIdentifiers.AccessToken)
        {
            context.LogError("Unsupported requested_token_type", new { requestedTokenType });
            return context.Invalid(OidcConstants.TokenErrors.InvalidRequest, "unsupported requested_token_type");
        }

        var audiences = new List<string>();
        foreach (var audience in parameters.GetValues(OidcConstants.TokenRequest.Audience) ?? [])
        {
            if (audience.IsMissing())
            {
                context.LogError("Empty audience");
                return context.Invalid(OidcConstants.TokenErrors.InvalidTarget, "empty audience");
            }

            if (audience.Length > context.Options.InputLengthRestrictions.Audience)
            {
                context.LogError("Audience too long");
                return context.Invalid(OidcConstants.TokenErrors.InvalidTarget, "audience too long");
            }

            if (!audiences.Contains(audience, StringComparer.Ordinal))
            {
                audiences.Add(audience);
            }
        }

        exchange = new ExchangeParameters(subjectToken, subjectTokenType, actorToken, actorTokenType, requestedTokenType, audiences);
        return null;
    }

    // The subject token must be a token of this server, still valid; the actor token too, and it must name an actor.
    private async Task<(TokenRequestValidationResult? Error, List<Claim> SubjectClaims, List<Claim>? ActorClaims)> ValidateTokensAsync(
        ExchangeParameters exchange, TokenRequestValidationContext context)
    {
        var subjectResult = await ValidateTokenAsync(exchange.SubjectToken, exchange.SubjectTokenType, context);
        if (subjectResult.IsError)
        {
            context.LogError("Invalid subject_token", new { error = subjectResult.Error });
            return (context.Invalid(OidcConstants.TokenErrors.InvalidGrant, "invalid subject_token"), [], null);
        }

        var subjectClaims = subjectResult.Claims.ToList();

        List<Claim>? actorClaims = null;
        if (exchange.ActorToken.IsPresent())
        {
            var actorResult = await ValidateTokenAsync(exchange.ActorToken, exchange.ActorTokenType!, context);
            if (actorResult.IsError)
            {
                context.LogError("Invalid actor_token", new { error = actorResult.Error });
                return (context.Invalid(OidcConstants.TokenErrors.InvalidGrant, "invalid actor_token"), subjectClaims, null);
            }

            actorClaims = actorResult.Claims.ToList();

            if (!actorClaims.Any(c => c.Type == JwtClaimTypes.Subject || c.Type == JwtClaimTypes.ClientId))
            {
                context.LogError("actor_token identifies no actor: it has neither sub nor client_id");
                return (context.Invalid(OidcConstants.TokenErrors.InvalidGrant, "invalid actor_token"), subjectClaims, null);
            }
        }

        return (null, subjectClaims, actorClaims);
    }

    // The requested scopes, and the audiences narrowed to API resources of those scopes.
    private async Task<TokenRequestValidationResult?> ValidateResourcesAsync(TokenRequestValidationContext context, List<string> audiences, bool hasSubject)
    {
        var request = context.Request;

        var scopeError = await _scopeValidator.ValidateAsync(context, ignoreImplicitIdentityScopes: !hasSubject, ignoreImplicitOfflineAccess: true);
        if (scopeError != null)
        {
            return context.Invalid(scopeError);
        }

        if (!hasSubject && request.ValidatedResources.Resources.IdentityResources.Count > 0)
        {
            context.LogError("Identity scopes requested, but the subject_token has no subject", new { clientId = request.Client.ClientId });
            return context.Invalid(OidcConstants.TokenErrors.InvalidScope);
        }

        if (request.ValidatedResources.Resources.OfflineAccess)
        {
            context.LogError("Token exchange does not issue refresh tokens", new { clientId = request.Client.ClientId });
            return context.Invalid(OidcConstants.TokenErrors.InvalidScope);
        }

        // RFC 8693 section 2.1: audience names the services the token is for, here API resources of the scopes.
        if (audiences.Count > 0)
        {
            var invalid = new List<string>();
            var resources = ResourceIndicators.Apply(request.ValidatedResources.Resources, audiences, invalid);
            if (invalid.Count > 0)
            {
                context.LogError("Audience does not match an API resource of the requested scopes", new { audiences = invalid });
                return context.Invalid(OidcConstants.TokenErrors.InvalidTarget);
            }

            request.ValidatedResources = new ResourceValidationResult(resources, request.ValidatedResources.ParsedScopes);
        }

        return null;
    }

    // The user of the subject token must still be active; the new token stays in the subject token's session.
    private async Task<TokenRequestValidationResult?> SetSubjectAsync(TokenRequestValidationContext context, List<Claim> subjectClaims)
    {
        var request = context.Request;

        var subject = CreateSubject(subjectClaims);

        var isActiveCtx = new IsActiveContext(subject, request.Client, OidcServerConstants.ProfileIsActiveCallers.TokenExchangeValidation);
        await _profile.IsActiveAsync(isActiveCtx);

        if (!isActiveCtx.IsActive)
        {
            context.LogError("User has been disabled", new { subjectId = subject.GetSubjectId() });
            return context.Invalid(OidcConstants.TokenErrors.InvalidGrant);
        }

        request.Subject = subject;

        // The exchanged token stays in the session of the subject token.
        var sessionId = subjectClaims.FirstOrDefault(c => c.Type == JwtClaimTypes.SessionId)?.Value;
        if (sessionId.IsPresent())
        {
            request.SessionId = sessionId;
        }
    

        return null;
    }

    private sealed record ExchangeParameters(
        string SubjectToken, string SubjectTokenType, string? ActorToken, string? ActorTokenType, string RequestedTokenType, List<string> Audiences);

    private Task<TokenValidationResult> ValidateTokenAsync(string token, string tokenType, TokenRequestValidationContext context)
    {
        if (tokenType == OidcConstants.TokenTypeIdentifiers.IdentityToken)
        {
            if (token.Length > context.Options.InputLengthRestrictions.Jwt)
            {
                return Task.FromResult(new TokenValidationResult { IsError = true, Error = OidcConstants.ProtectedResourceErrors.InvalidToken, ErrorDescription = "Token too long" });
            }

            // The client that the identity token was issued to is read from its audience.
            return _tokenValidator.ValidateIdentityTokenAsync(token, clientId: null, validateLifetime: true);
        }

        return _tokenValidator.ValidateAccessTokenAsync(token);
    }

    /// <summary>
    /// Checks the <c>may_act</c> claim of the subject token, when it has one: every member must match a claim of the
    /// actor, which is the actor token or, without one, the requesting client.
    /// </summary>
    private static TokenRequestValidationResult? ValidateMayAct(List<Claim> subjectClaims, List<Claim>? actorClaims, Client client, TokenRequestValidationContext context)
    {
        var mayAct = subjectClaims.FirstOrDefault(c => c.Type == JwtClaimTypes.MayAct);
        if (mayAct == null)
        {
            return null;
        }

        JsonObject? expected;
        try
        {
            expected = JsonNode.Parse(mayAct.Value) as JsonObject;
        }
        catch (JsonException)
        {
            expected = null;
        }

        if (expected == null)
        {
            context.LogError("The may_act claim of the subject_token is not a JSON object");
            return context.Invalid(OidcConstants.TokenErrors.InvalidGrant, "invalid subject_token");
        }

        var actor = actorClaims ?? [new Claim(JwtClaimTypes.ClientId, client.ClientId)];

        foreach (var (type, node) in expected)
        {
            var value = node is JsonValue jsonValue && jsonValue.TryGetValue<string>(out var s) ? s : node?.ToJsonString();
            if (!actor.Any(c => c.Type == type && c.Value == value))
            {
                context.LogError("The actor is not allowed by the may_act claim of the subject_token", new { claim = type });
                return context.Invalid(OidcConstants.TokenErrors.InvalidGrant, "actor not allowed by may_act");
            }
        }

        return null;
    }

    /// <summary>
    /// Builds the subject of the issued token from the claims of the subject token: its claims about the user, with
    /// the authentication claims the claims service needs filled in when the token did not carry them.
    /// </summary>
    private ClaimsPrincipal CreateSubject(List<Claim> subjectClaims)
    {
        var claims = subjectClaims.Where(c => !TokenClaimTypes.Contains(c.Type)).ToList();

        if (!claims.Any(c => c.Type == JwtClaimTypes.AuthenticationTime))
        {
            var issuedAt = subjectClaims.FirstOrDefault(c => c.Type == JwtClaimTypes.IssuedAt)?.Value
                ?? _clock.GetUtcNow().ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture);
            claims.Add(new Claim(JwtClaimTypes.AuthenticationTime, issuedAt, ClaimValueTypes.Integer64));
        }

        if (!claims.Any(c => c.Type == JwtClaimTypes.IdentityProvider))
        {
            claims.Add(new Claim(JwtClaimTypes.IdentityProvider, OidcServerConstants.LocalIdentityProvider));
        }

        if (!claims.Any(c => c.Type == JwtClaimTypes.AuthenticationMethod))
        {
            claims.Add(new Claim(JwtClaimTypes.AuthenticationMethod, GrantType.TokenExchange));
        }

        return Principal.Create(GrantType.TokenExchange, claims.ToArray());
    }

    /// <summary>
    /// Builds the <c>act</c> claim (RFC 8693 section 4.1): the actor's <c>sub</c> and <c>client_id</c>, with the
    /// <c>act</c> claim of the subject token, if any, nested as the previous actor.
    /// </summary>
    private static JsonObject CreateActor(List<Claim> actorClaims, List<Claim> subjectClaims)
    {
        var actor = new JsonObject();

        var sub = actorClaims.FirstOrDefault(c => c.Type == JwtClaimTypes.Subject)?.Value;
        if (sub != null)
        {
            actor[JwtClaimTypes.Subject] = sub;
        }

        var clientId = actorClaims.FirstOrDefault(c => c.Type == JwtClaimTypes.ClientId)?.Value;
        if (clientId != null)
        {
            actor[JwtClaimTypes.ClientId] = clientId;
        }

        var previous = subjectClaims.FirstOrDefault(c => c.Type == JwtClaimTypes.Actor);
        if (previous != null)
        {
            try
            {
                actor[JwtClaimTypes.Actor] = JsonNode.Parse(previous.Value);
            }
            catch (JsonException)
            {
                // A malformed act claim in the subject token is dropped rather than copied.
            }
        }

        return actor;
    }
}
