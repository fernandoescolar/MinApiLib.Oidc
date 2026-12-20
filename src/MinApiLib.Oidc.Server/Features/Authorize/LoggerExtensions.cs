// Copyright (c) Brock Allen & Dominick Baier. All rights reserved.
// Modifications Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.
// Derived from IdentityServer4 4.1.2 (https://github.com/IdentityServer/IdentityServer4); modified for MinApiLib.Oidc.

namespace MinApiLib.Oidc.Server.Features.Authorize;

internal static partial class LoggerExtensions
{
    [LoggerMessage(0x0F03, LogLevel.Debug, "Start authorize callback request")]
    public static partial void StartAuthorizeCallbackRequest(this ILogger logger);

    [LoggerMessage(0x0F04, LogLevel.Trace, "End Authorize Request. Result type: {resultType}")]
    public static partial void EndAuthorizeRequest(this ILogger logger, string resultType);

    [LoggerMessage(0x0F05, LogLevel.Debug, "Start authorize request")]
    public static partial void StartAuthorizeRequest(this ILogger logger);

    [LoggerMessage(0x0F06, LogLevel.Debug, "User in authorize request: {subjectId}")]
    public static partial void UserInAuthorizeRequest(this ILogger logger, string subjectId);

    [LoggerMessage(0x0F07, LogLevel.Debug, "No user present in authorize request")]
    public static partial void NoUserInAuthorizeRequest(this ILogger logger);

    [LoggerMessage(0x0F08, LogLevel.Debug, "ValidatedAuthorizeRequest\n{validationDetails}")]
    public static partial void ValidatedAuthorizeRequest(this ILogger logger, object validationDetails);

    [LoggerMessage(0x0F09, LogLevel.Debug, "Authorize endpoint response\n{details}")]
    public static partial void AuthorizeEndpointResponse(this ILogger logger, object details);

    [LoggerMessage(0x0F21, LogLevel.Trace, "Code issued for {clientId} / {subjectId}: {token}")]
    public static partial void CodeIssued(this ILogger logger, string clientId, string subjectId, string token);

    [LoggerMessage(0xFFFE, LogLevel.Error, "{message}")]
    public static partial void Error(this ILogger logger, string message);

    [LoggerMessage(0xFFFF, LogLevel.Information, "{message}")]
    public static partial void Information(this ILogger logger, object message);

    [LoggerMessage(0x3F00, LogLevel.Error, "request_uri {url} is not a valid HTTPS URL or targets a private network")]
    public static partial void JwtRequestUriInvalidUrl(this ILogger logger, string url);

    [LoggerMessage(0x3F01, LogLevel.Error, "Invalid content type {mediaType} from jwt url {url}")]
    public static partial void JwtRequestUriInvalidContentType(this ILogger logger, string mediaType, string url);

    [LoggerMessage(0x3F02, LogLevel.Error, "JWT response from {url} Content-Length {size} exceeds the {maxSize} byte limit")]
    public static partial void JwtRequestUriContentLengthExceeded(this ILogger logger, string url, long size, int maxSize);

    [LoggerMessage(0x3F03, LogLevel.Debug, "Success http response from jwt url {url}")]
    public static partial void JwtRequestUriSuccess(this ILogger logger, string url);

    [LoggerMessage(0x3F04, LogLevel.Error, "JWT response from {url} body size {size} exceeds the {maxSize} byte limit")]
    public static partial void JwtRequestUriBodySizeExceeded(this ILogger logger, string url, int size, int maxSize);

    [LoggerMessage(0x3F05, LogLevel.Error, "Invalid http status code {status} from jwt url {url}")]
    public static partial void JwtRequestUriInvalidStatusCode(this ILogger logger, HttpStatusCode status, string url);

    [LoggerMessage(0x3F06, LogLevel.Error, "Fetching jwt from request_uri {url} failed")]
    public static partial void JwtRequestUriFetchFailed(this ILogger logger, Exception exception, string url);

    [LoggerMessage(0x6625, LogLevel.Information, "Interaction error: User consent result: {error}")]
    public static partial void UserConsentResultError(this ILogger logger, AuthorizationError? error);

    [LoggerMessage(0x601F, LogLevel.Debug, "Start authorize request protocol validation")]
    public static partial void StartAuthorizeRequestValidation(this ILogger logger);

    [LoggerMessage(0x6020, LogLevel.Debug, "Calling into custom validator: {type}")]
    public static partial void CallingCustomAuthorizeValidator(this ILogger logger, string type);

    [LoggerMessage(0x6021, LogLevel.Trace, "Authorize request protocol validation successful")]
    public static partial void AuthorizeRequestValidationSuccess(this ILogger logger);

    [LoggerMessage(0x6022, LogLevel.Debug, "Checking for PKCE parameters")]
    public static partial void CheckingPkceParameters(this ILogger logger);

    [LoggerMessage(0x6023, LogLevel.Debug, "No PKCE used.")]
    public static partial void NoPkceUsed(this ILogger logger);

    [LoggerMessage(0x6024, LogLevel.Debug, "Missing code_challenge_method, defaulting to plain")]
    public static partial void DefaultingToPlainCodeChallengeMethod(this ILogger logger);

    [LoggerMessage(0x6025, LogLevel.Error, "Requests for id_token response type must include identity scopes")]
    public static partial void IdTokenRequiresIdentityScopes(this ILogger logger);

    [LoggerMessage(0x6026, LogLevel.Error, "Requests for id_token response type only must not include resource scopes")]
    public static partial void IdTokenOnlyMustNotIncludeResourceScopes(this ILogger logger);

    [LoggerMessage(0x6027, LogLevel.Error, "Requests for token response type only must include resource scopes, but no identity scopes.")]
    public static partial void TokenOnlyRequiresResourceScopes(this ILogger logger);

    [LoggerMessage(0x6028, LogLevel.Debug, "Unsupported display mode - ignored: {display}")]
    public static partial void UnsupportedDisplayMode(this ILogger logger, string display);

    [LoggerMessage(0x6029, LogLevel.Warning, "idp requested ({idp}) is not in client restriction list.")]
    public static partial void IdpNotInClientRestrictions(this ILogger logger, string idp);

    [LoggerMessage(0x602A, LogLevel.Error, "{message}\n{@requestDetails}")]
    public static partial void AuthorizeRequestError(this ILogger logger, string message, object requestDetails);

    [LoggerMessage(0x602B, LogLevel.Error, "{message}: {detail}\n{@requestDetails}")]
    public static partial void AuthorizeRequestErrorWithDetail(this ILogger logger, string message, string detail, object requestDetails);

    [LoggerMessage(0x6042, LogLevel.Error, "Could not parse client secrets")]
    public static partial void CouldNotParseClientSecrets(this ILogger logger, Exception exception);

    [LoggerMessage(0x6043, LogLevel.Error, "There are no keys available to validate JWT.")]
    public static partial void NoKeysToValidateJwt(this ILogger logger);

    [LoggerMessage(0x6044, LogLevel.Error, "JWT token validation error")]
    public static partial void JwtRequestValidationError(this ILogger logger, Exception exception);

    [LoggerMessage(0x6045, LogLevel.Error, "JWT payload must not contain request or request_uri")]
    public static partial void JwtPayloadContainsRequest(this ILogger logger);

    [LoggerMessage(0x6046, LogLevel.Debug, "JWT request object validation success.")]
    public static partial void JwtRequestValidationSuccess(this ILogger logger);

    [LoggerMessage(0x6250, LogLevel.Debug, "Processing pushed authorization request")]
    public static partial void ProcessingPushedAuthorizationRequest(this ILogger logger);

    [LoggerMessage(0x6251, LogLevel.Error, "client_id {clientId} in the pushed parameters does not match the authenticated client {authenticatedClientId}")]
    public static partial void PushedClientIdMismatch(this ILogger logger, string clientId, string authenticatedClientId);

    [LoggerMessage(0x6252, LogLevel.Error, "Pushed authorization request validation failed: {error} {errorDescription}")]
    public static partial void PushedAuthorizationValidationFailed(this ILogger logger, string error, string? errorDescription);

    [LoggerMessage(0x6253, LogLevel.Debug, "Pushed authorization request stored for client {clientId}")]
    public static partial void PushedAuthorizationRequestStored(this ILogger logger, string clientId);

    [LoggerMessage(0x640A, LogLevel.Trace, "returnUrl is valid")]
    public static partial void ReturnUrlValid(this ILogger logger);

    [LoggerMessage(0x640B, LogLevel.Trace, "returnUrl is not valid")]
    public static partial void ReturnUrlNotValid(this ILogger logger);

    [LoggerMessage(0x6605, LogLevel.Error, "Unsupported grant type: {GrantType}")]
    public static partial void UnsupportedGrantType(this ILogger logger, string grantType);

    [LoggerMessage(0x6606, LogLevel.Debug, "Creating Hybrid Flow response.")]
    public static partial void CreatingHybridFlowResponse(this ILogger logger);

    [LoggerMessage(0x6607, LogLevel.Debug, "Creating Authorization Code Flow response.")]
    public static partial void CreatingAuthorizationCodeFlowResponse(this ILogger logger);

    [LoggerMessage(0x6624, LogLevel.Trace, "ProcessInteractionAsync")]
    public static partial void ProcessInteraction(this ILogger logger);

    [LoggerMessage(0x6626, LogLevel.Information, "Changing response to LoginRequired: prompt=none was requested")]
    public static partial void ChangingResponseToLoginRequired(this ILogger logger);

    [LoggerMessage(0x6627, LogLevel.Information, "Interaction error: prompt is not allowed in nonce pattern flow.")]
    public static partial void PromptNotAllowedInNonceFlow(this ILogger logger);

    [LoggerMessage(0x6628, LogLevel.Information, "Interaction error: nonce is missing.")]
    public static partial void NonceMissing(this ILogger logger);

    [LoggerMessage(0x6629, LogLevel.Information, "Interaction error: nonce is invalid.")]
    public static partial void NonceInvalid(this ILogger logger);

    [LoggerMessage(0x662A, LogLevel.Information, "Interaction error: nonce has expired.")]
    public static partial void NonceExpired(this ILogger logger);

    [LoggerMessage(0x662B, LogLevel.Information, "Interaction error: User is not active.")]
    public static partial void NonceUserNotActive(this ILogger logger);

    [LoggerMessage(0x662C, LogLevel.Information, "Interaction error: nonce subject is missing.")]
    public static partial void NonceSubjectMissing(this ILogger logger);

    [LoggerMessage(0x662D, LogLevel.Information, "User is already authenticated with the subject from the nonce: {subject}.")]
    public static partial void UserAlreadyAuthenticatedWithNonceSubject(this ILogger logger, string subject);

    [LoggerMessage(0x662E, LogLevel.Information, "User is authenticated with a different subject: {subject}. Signing out.")]
    public static partial void UserAuthenticatedWithDifferentSubject(this ILogger logger, string? subject);

    [LoggerMessage(0x662F, LogLevel.Information, "Signing in with the subject from the nonce: {subject}.")]
    public static partial void SigningInWithNonceSubject(this ILogger logger, string subject);

    [LoggerMessage(0x6630, LogLevel.Information, "Showing login: request contains prompt={prompt}")]
    public static partial void ShowingLoginPrompt(this ILogger logger, string prompt);

    [LoggerMessage(0x6631, LogLevel.Information, "Showing login: User is not authenticated")]
    public static partial void ShowingLoginNotAuthenticated(this ILogger logger);

    [LoggerMessage(0x6632, LogLevel.Information, "Showing login: User is not active")]
    public static partial void ShowingLoginNotActive(this ILogger logger);

    [LoggerMessage(0x6633, LogLevel.Information, "Showing login: Current IdP ({currentIdp}) is not the requested IdP ({idp})")]
    public static partial void ShowingLoginIdpMismatch(this ILogger logger, string currentIdp, string idp);

    [LoggerMessage(0x6634, LogLevel.Information, "Showing login: Requested MaxAge exceeded.")]
    public static partial void ShowingLoginMaxAgeExceeded(this ILogger logger);

    [LoggerMessage(0x6635, LogLevel.Information, "Showing login: User logged in locally, but client does not allow local logins")]
    public static partial void ShowingLoginLocalLoginNotAllowed(this ILogger logger);

    [LoggerMessage(0x6636, LogLevel.Information, "Showing login: User is logged in with idp: {idp}, but idp not in client restriction list.")]
    public static partial void ShowingLoginIdpRestricted(this ILogger logger, string idp);

    [LoggerMessage(0x6637, LogLevel.Information, "Showing login: User's auth session duration: {sessionDuration} exceeds client's user SSO lifetime: {userSsoLifetime}.")]
    public static partial void ShowingLoginSsoLifetimeExceeded(this ILogger logger, long sessionDuration, int? userSsoLifetime);

    [LoggerMessage(0x6638, LogLevel.Error, "Invalid prompt mode: {promptMode}")]
    public static partial void InvalidPromptMode(this ILogger logger, string promptMode);

    [LoggerMessage(0x6639, LogLevel.Information, "Interaction error: prompt=none requested, but consent is required.")]
    public static partial void ConsentRequiredWithPromptNone(this ILogger logger);

    [LoggerMessage(0x663A, LogLevel.Information, "Showing consent: User has not yet consented")]
    public static partial void ShowingConsent(this ILogger logger);

    [LoggerMessage(0x663B, LogLevel.Trace, "Consent was shown to user")]
    public static partial void ConsentWasShown(this ILogger logger);

    [LoggerMessage(0x663D, LogLevel.Information, "User consented to scopes: {scopes}")]
    public static partial void UserConsentedToScopes(this ILogger logger, IEnumerable<string> scopes);

    [LoggerMessage(0x663E, LogLevel.Debug, "User indicated to remember consent for scopes: {scopes}")]
    public static partial void UserRememberedConsent(this ILogger logger, IEnumerable<string> scopes);

    [LoggerMessage(0x6654, LogLevel.Information, "Showing login: the session's acr ({acr}) is not one of the requested acr_values ({acrValues})")]
    public static partial void ShowingLoginAcrValuesNotMet(this ILogger logger, string? acr, string acrValues);

    [LoggerMessage(0x6655, LogLevel.Information, "The sign-in did not meet the requested acr_values ({acrValues}): the session's acr is {acr}")]
    public static partial void AcrValuesNotMet(this ILogger logger, string? acr, string acrValues);

    [LoggerMessage(0x66A0, LogLevel.Warning, "Prompt value {prompt} is accepted but no IAuthorizePromptHandler is registered for it; ignoring it.")]
    public static partial void NoPromptHandler(this ILogger logger, string prompt);

    [LoggerMessage(0x66A1, LogLevel.Debug, "Custom prompt {prompt} handled; removing prompt from the request.")]
    public static partial void CustomPromptHandled(this ILogger logger, string prompt);

    [LoggerMessage(0x66A2, LogLevel.Debug, "Creating Implicit Flow response.")]
    public static partial void CreatingImplicitFlowResponse(this ILogger logger);
}
