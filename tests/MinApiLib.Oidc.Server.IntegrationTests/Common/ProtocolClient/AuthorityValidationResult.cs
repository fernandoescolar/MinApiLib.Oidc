// Derived from IdentityModel 7.0.0 (https://github.com/IdentityModel/IdentityModel), Copyright (c) Brock Allen & Dominick Baier,
// Apache-2.0: test-only protocol client.
// Modifications Copyright (c) Fernando Escolar.

#nullable enable


#pragma warning disable 1591
namespace MinApiLib.Oidc.Server.IntegrationTests.ProtocolClient;

public struct AuthorityValidationResult
{
    public static readonly AuthorityValidationResult SuccessResult = new(true, null);

    public string ErrorMessage { get; }

    public bool Success { get; }

    private AuthorityValidationResult(bool success, string? message)
    {
        if (!success && string.IsNullOrEmpty(message))
        {
            throw new ArgumentException("A message must be provided if success=false.", nameof(message));
        }

        ErrorMessage = message!;
        Success = success;
    }

    public static AuthorityValidationResult CreateError(string message)
    {
        return new AuthorityValidationResult(false, message);
    }

    public override string ToString()
    {
        return Success ? "success" : ErrorMessage;
    }
}
#pragma warning restore 1591