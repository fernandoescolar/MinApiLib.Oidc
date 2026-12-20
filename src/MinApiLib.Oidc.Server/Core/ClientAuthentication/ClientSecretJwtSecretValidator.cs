// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Server.Core.ClientAuthentication;

/// <summary>
/// Validates <c>client_secret_jwt</c> assertions against the client's secrets of type
/// <see cref="OidcServerConstants.SecretTypes.SymmetricKey"/>.
/// </summary>
/// <remarks>
/// The server needs the key itself to compute the HMAC, so these secrets are not stored hashed. Override
/// <see cref="GetKeyAsync"/> to keep them encrypted in your store. Only HMAC algorithms are accepted here and only
/// asymmetric ones in <see cref="PrivateKeyJwtSecretValidator"/>, so a public key is never taken for an HMAC key.
/// </remarks>
public class ClientSecretJwtSecretValidator : ISecretValidator
{
    private const string Purpose = nameof(ClientSecretJwtSecretValidator);

    private readonly IIssuerNameService _issuerNameService;
    private readonly IReplayCache _replayCache;
    private readonly ILogger _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="ClientSecretJwtSecretValidator"/> class.
    /// </summary>
    public ClientSecretJwtSecretValidator(IIssuerNameService issuerNameService, IReplayCache replayCache, ILogger<ClientSecretJwtSecretValidator> logger)
    {
        _issuerNameService = issuerNameService;
        _replayCache = replayCache;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<SecretValidationResult> ValidateAsync(IEnumerable<Secret> secrets, ParsedSecret parsedSecret)
    {
        var fail = new SecretValidationResult { Success = false };

        if (parsedSecret.Type != OidcServerConstants.ParsedSecretTypes.JwtBearer || parsedSecret.Credential is not string assertion)
        {
            return fail;
        }

        if (ReadAlgorithm(assertion) is not { } algorithm
            || !OidcServerConstants.SupportedSymmetricSigningAlgorithms.Contains(algorithm, StringComparer.Ordinal))
        {
            return fail;
        }

        var keys = new List<SecurityKey>();
        foreach (var secret in secrets.Where(s => s.Type == OidcServerConstants.SecretTypes.SymmetricKey))
        {
            var key = await GetKeyAsync(secret);
            if (key == null)
            {
                continue;
            }

            // OpenID Connect Core section 10.1: the key is the UTF-8 octets of the secret. RFC 7518 section 3.2: it is
            // at least as long as the hash.
            var bytes = Encoding.UTF8.GetBytes(key);
            if (bytes.Length < MinimumKeyLength(algorithm))
            {
                _logger.SymmetricKeyTooShort(secret.Description ?? "no description", algorithm);
                continue;
            }

            keys.Add(new SymmetricSecurityKey(bytes));
        }

        if (keys.Count == 0)
        {
            _logger.NoKeysToValidateClientAssertion();
            return fail;
        }

        return new SecretValidationResult
        {
            Success = await ClientAssertionValidator.ValidateAsync(
                assertion, parsedSecret.Id, keys, [algorithm], Purpose, _issuerNameService, _replayCache, _logger)
        };
    }

    /// <summary>
    /// The key of a secret: by default <see cref="Secret.Value"/>. Override it when your store keeps the value encrypted;
    /// return <see langword="null"/> for a secret that cannot be read.
    /// </summary>
    /// <param name="secret">A secret of type <see cref="OidcServerConstants.SecretTypes.SymmetricKey"/>.</param>
    protected virtual Task<string?> GetKeyAsync(Secret secret) => Task.FromResult<string?>(secret.Value);

    private static int MinimumKeyLength(string algorithm) => algorithm switch
    {
        SecurityAlgorithms.HmacSha384 => 48,
        SecurityAlgorithms.HmacSha512 => 64,
        _ => 32
    };

    private string? ReadAlgorithm(string assertion)
    {
        try
        {
            return new JwtSecurityToken(assertion).Header.Alg;
        }
        catch (Exception e)
        {
            _logger.CouldNotParseClientAssertion(e);
            return null;
        }
    }
}
