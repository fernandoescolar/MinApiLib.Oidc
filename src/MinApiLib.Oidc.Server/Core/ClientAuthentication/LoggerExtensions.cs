// Copyright (c) Brock Allen & Dominick Baier. All rights reserved.
// Modifications Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.
// Derived from IdentityServer4 4.1.2 (https://github.com/IdentityServer/IdentityServer4); modified for MinApiLib.Oidc.

namespace MinApiLib.Oidc.Server.Core.ClientAuthentication;

internal static partial class LoggerExtensions
{
    [LoggerMessage(0x6200, LogLevel.Trace, "Start API validation")]
    public static partial void StartApiValidation(this ILogger logger);

    [LoggerMessage(0x6201, LogLevel.Error, "No API secret found")]
    public static partial void NoApiSecretFound(this ILogger logger);

    [LoggerMessage(0x6202, LogLevel.Error, "No API resource with that name found. aborting")]
    public static partial void ApiResourceNotFound(this ILogger logger);

    [LoggerMessage(0x6203, LogLevel.Error, "More than one API resource with that name found. aborting")]
    public static partial void MultipleApiResourcesFound(this ILogger logger);

    [LoggerMessage(0x6204, LogLevel.Error, "API resource not enabled. aborting.")]
    public static partial void ApiResourceNotEnabled(this ILogger logger);

    [LoggerMessage(0x6205, LogLevel.Debug, "API resource validation success")]
    public static partial void ApiResourceValidationSuccess(this ILogger logger);

    [LoggerMessage(0x6206, LogLevel.Error, "API validation failed.")]
    public static partial void ApiValidationFailed(this ILogger logger);

    [LoggerMessage(0x6207, LogLevel.Debug, "Start parsing Basic Authentication secret")]
    public static partial void StartParsingBasicAuthentication(this ILogger logger);

    [LoggerMessage(0x6208, LogLevel.Warning, "Malformed Basic Authentication credential.")]
    public static partial void MalformedBasicAuthenticationCredential(this ILogger logger);

    [LoggerMessage(0x6209, LogLevel.Error, "Client ID exceeds maximum length.")]
    public static partial void ClientIdTooLong(this ILogger logger);

    [LoggerMessage(0x620A, LogLevel.Error, "Client secret exceeds maximum length.")]
    public static partial void ClientSecretTooLong(this ILogger logger);

    [LoggerMessage(0x620B, LogLevel.Debug, "client id without secret found")]
    public static partial void ClientIdWithoutSecretFound(this ILogger logger);

    [LoggerMessage(0x620C, LogLevel.Debug, "No Basic Authentication secret found")]
    public static partial void NoBasicAuthenticationSecretFound(this ILogger logger);

    [LoggerMessage(0x620D, LogLevel.Debug, "Start client validation")]
    public static partial void StartClientValidation(this ILogger logger);

    [LoggerMessage(0x620E, LogLevel.Error, "No client identifier found")]
    public static partial void NoClientIdentifierFound(this ILogger logger);

    [LoggerMessage(0x620F, LogLevel.Error, "No client with id '{clientId}' found. aborting")]
    public static partial void ClientNotFound(this ILogger logger, string clientId);

    [LoggerMessage(0x6210, LogLevel.Debug, "Public Client - skipping secret validation success")]
    public static partial void PublicClientSkippingSecretValidation(this ILogger logger);

    [LoggerMessage(0x6211, LogLevel.Error, "Client secret validation failed for client: {clientId}.")]
    public static partial void ClientSecretValidationFailed(this ILogger logger, string clientId);

    [LoggerMessage(0x6212, LogLevel.Debug, "Client validation success")]
    public static partial void ClientValidationSuccess(this ILogger logger);

    [LoggerMessage(0x6213, LogLevel.Debug, "Hashed shared secret validator cannot process {type}")]
    public static partial void HashedSharedSecretCannotProcess(this ILogger logger, string type);

    [LoggerMessage(0x6214, LogLevel.Debug, "No shared secret configured for client.")]
    public static partial void NoSharedSecretConfigured(this ILogger logger);

    [LoggerMessage(0x6215, LogLevel.Information, "Secret: {description} uses invalid hashing algorithm.")]
    public static partial void SecretInvalidHashingAlgorithm(this ILogger logger, string description);

    [LoggerMessage(0x6216, LogLevel.Information, "Secret: {description} is null.")]
    public static partial void SecretIsNull(this ILogger logger, string description);

    [LoggerMessage(0x6217, LogLevel.Debug, "No matching hashed secret found.")]
    public static partial void NoMatchingHashedSecret(this ILogger logger);

    [LoggerMessage(0x6218, LogLevel.Debug, "Start parsing for JWT client assertion in post body")]
    public static partial void StartParsingJwtClientAssertion(this ILogger logger);

    [LoggerMessage(0x6219, LogLevel.Debug, "Content type is not a form")]
    public static partial void ContentTypeNotForm(this ILogger logger);

    [LoggerMessage(0x621A, LogLevel.Error, "Client assertion token exceeds maximum length.")]
    public static partial void ClientAssertionTooLong(this ILogger logger);

    [LoggerMessage(0x621B, LogLevel.Debug, "No JWT client assertion found in post body")]
    public static partial void NoJwtClientAssertionFound(this ILogger logger);

    [LoggerMessage(0x621C, LogLevel.Warning, "Could not parse client assertion")]
    public static partial void CouldNotParseClientAssertion(this ILogger logger, Exception exception);

    [LoggerMessage(0x621D, LogLevel.Debug, "Start parsing for client id in post body")]
    public static partial void StartParsingClientIdInPostBody(this ILogger logger);

    [LoggerMessage(0x621E, LogLevel.Debug, "Client certificate was not authenticated by an mTLS endpoint")]
    public static partial void ClientCertificateNotAuthenticatedByMtls(this ILogger logger);

    [LoggerMessage(0x621F, LogLevel.Debug, "Client certificate not present")]
    public static partial void ClientCertificateNotPresent(this ILogger logger);

    [LoggerMessage(0x6220, LogLevel.Debug, "No post body found")]
    public static partial void NoPostBodyFound(this ILogger logger);

    [LoggerMessage(0x6221, LogLevel.Error, "Parsed secret should not be of type: {type}")]
    public static partial void InvalidParsedSecretType(this ILogger logger, string type);

    [LoggerMessage(0x6222, LogLevel.Debug, "No matching plain text secret found.")]
    public static partial void NoMatchingPlainTextSecret(this ILogger logger);

    [LoggerMessage(0x6223, LogLevel.Debug, "Start parsing for secret in post body")]
    public static partial void StartParsingSecretInPostBody(this ILogger logger);

    [LoggerMessage(0x6224, LogLevel.Debug, "No secret in post body found")]
    public static partial void NoSecretInPostBody(this ILogger logger);

    [LoggerMessage(0x6225, LogLevel.Error, "ParsedSecret.Credential is not a string.")]
    public static partial void CredentialNotString(this ILogger logger);

    [LoggerMessage(0x6226, LogLevel.Error, "Could not parse secrets")]
    public static partial void CouldNotParseSecrets(this ILogger logger, Exception exception);

    [LoggerMessage(0x6227, LogLevel.Error, "There are no keys available to validate client assertion.")]
    public static partial void NoKeysToValidateClientAssertion(this ILogger logger);

    [LoggerMessage(0x6228, LogLevel.Error, "Both 'sub' and 'iss' in the client assertion token must have a value of client_id.")]
    public static partial void InvalidSubOrIss(this ILogger logger);

    [LoggerMessage(0x6229, LogLevel.Error, "exp is missing.")]
    public static partial void ExpMissing(this ILogger logger);

    [LoggerMessage(0x622A, LogLevel.Error, "jti is missing.")]
    public static partial void JtiMissing(this ILogger logger);

    [LoggerMessage(0x622B, LogLevel.Error, "jti is found in replay cache. Possible replay attack.")]
    public static partial void JtiReplayDetected(this ILogger logger);

    [LoggerMessage(0x622C, LogLevel.Error, "JWT token validation error")]
    public static partial void JwtTokenValidationError(this ILogger logger, Exception exception);

    [LoggerMessage(0x622D, LogLevel.Debug, "Parser found secret: {type}")]
    public static partial void ParserFoundSecret(this ILogger logger, string type);

    [LoggerMessage(0x622E, LogLevel.Error, "Client used more than one authentication method in the same request.")]
    public static partial void MultipleAuthenticationMethods(this ILogger logger);

    [LoggerMessage(0x622F, LogLevel.Debug, "Secret id found: {id}")]
    public static partial void SecretIdFound(this ILogger logger, string id);

    [LoggerMessage(0x6230, LogLevel.Debug, "Parser found no secret")]
    public static partial void ParserFoundNoSecret(this ILogger logger);

    [LoggerMessage(0x6231, LogLevel.Information, "Secret [{description}] is expired")]
    public static partial void SecretExpired(this ILogger logger, string description);

    [LoggerMessage(0x6232, LogLevel.Debug, "Secret validator success: {validatorType}")]
    public static partial void SecretValidatorSuccess(this ILogger logger, string validatorType);

    [LoggerMessage(0x6233, LogLevel.Debug, "Secret validators could not validate secret")]
    public static partial void SecretValidatorsFailed(this ILogger logger);

    [LoggerMessage(0x6234, LogLevel.Debug, "X509 name secret validator cannot process {type}")]
    public static partial void X509NameCannotProcess(this ILogger logger, string type);

    [LoggerMessage(0x6235, LogLevel.Warning, "No subject/name found in X509 certificate.")]
    public static partial void NoX509SubjectName(this ILogger logger);

    [LoggerMessage(0x6236, LogLevel.Debug, "No x509 name secrets configured for client.")]
    public static partial void NoX509NameSecretsConfigured(this ILogger logger);

    [LoggerMessage(0x6237, LogLevel.Debug, "No matching x509 name secret found.")]
    public static partial void NoMatchingX509NameSecret(this ILogger logger);

    [LoggerMessage(0x6238, LogLevel.Debug, "X509 thumbprint secret validator cannot process {type}")]
    public static partial void X509ThumbprintCannotProcess(this ILogger logger, string type);

    [LoggerMessage(0x6239, LogLevel.Warning, "No thumbprint found in X509 certificate.")]
    public static partial void NoX509Thumbprint(this ILogger logger);

    [LoggerMessage(0x623A, LogLevel.Debug, "No thumbprint secrets configured for client.")]
    public static partial void NoX509ThumbprintSecretsConfigured(this ILogger logger);

    [LoggerMessage(0x623B, LogLevel.Debug, "No matching x509 thumbprint secret found.")]
    public static partial void NoMatchingX509ThumbprintSecret(this ILogger logger);

    [LoggerMessage(0x623C, LogLevel.Error, "Symmetric key secret: {description} is too short for {algorithm}.")]
    public static partial void SymmetricKeyTooShort(this ILogger logger, string description, string algorithm);
}
