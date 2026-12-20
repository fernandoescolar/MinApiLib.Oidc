// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Server.Features.Nonce;

[RegisterInIServiceCollection(typeof(INonceRequestValidator))]
internal class NonceRequestValidator : INonceRequestValidator
{
    private readonly ITokenValidator _tokenValidator;
    private readonly IProfileService _profile;
    private readonly IUserSession _userSession;
    private readonly ILogger _logger;

    public NonceRequestValidator(
        ITokenValidator tokenValidator,
        IProfileService profile,
        IUserSession userSession,
        ILogger<NonceRequestValidator> logger)
    {
        _tokenValidator = tokenValidator;
        _profile = profile;
        _userSession = userSession;
        _logger = logger;
    }

    public async Task<NonceRequestValidationResult> ValidateRequestAsync(NameValueCollection parameters, ClientSecretValidationResult clientValidationResult)
    {
        var token = parameters.Get(OidcServerConstants.NonceRequest.Token);
        if (token.IsMissing())
        {
            _logger.MissingTokenParameter();
            return InvalidToken();
        }

        var tokenResult = await _tokenValidator.ValidateAccessTokenAsync(token);
        if (tokenResult.IsError)
        {
            _logger.InvalidTokenParameter();
            return InvalidToken();
        }

        if (tokenResult.Client!.ClientId != clientValidationResult.Client.ClientId)
        {
            _logger.InvalidClient();
            return InvalidToken();
        }

        var subClaim = tokenResult.Claims.SingleOrDefault(c => c.Type == JwtClaimTypes.Subject);
        if (subClaim == null)
        {
            _logger.TokenContainsNoSubClaim();
            return InvalidToken();
        }

        var claims = tokenResult.Claims.Where(x => !Constants.Filters.ProtocolClaimsFilter.Contains(x.Type));
        var subject = Principal.Create("UserInfo", claims.ToArray());

        var isActiveContext = new IsActiveContext(subject, tokenResult.Client, OidcServerConstants.ProfileIsActiveCallers.UserInfoRequestValidation);
        await _profile.IsActiveAsync(isActiveContext);

        if (isActiveContext.IsActive == false)
        {
            _logger.UserIsNotActive(subject.GetSubjectId());
            return InvalidToken();
        }

        var sessionId = default(string);
        if (subject.IsAuthenticated())
        {
            sessionId = await _userSession.GetSessionIdAsync();
        }

        return new NonceRequestValidationResult
        {
            IsError = false,
            TokenValidationResult = tokenResult,
            Subject = subject,
            SessionId = sessionId
        };
    }

    private static NonceRequestValidationResult InvalidToken()
        => new()
        {
            IsError = true,
            Error = OidcConstants.ProtectedResourceErrors.InvalidToken
        };
}
