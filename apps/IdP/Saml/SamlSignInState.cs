// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Saml;

/// <summary>A request to sign in, once it was checked.</summary>
/// <param name="ClientId">The application.</param>
/// <param name="RequestId">The identifier of the request, or null when the sign-in starts here.</param>
/// <param name="Url">The registered address where the answer goes.</param>
/// <param name="RelayState">What the application wants back.</param>
/// <param name="Contexts">The ways to sign in that the application accepts, or none when all are fine.</param>
/// <param name="ForceAuthn">Whether the user must sign in again, after <paramref name="ReceivedAt"/>.</param>
/// <param name="IsPassive">Whether the answer must come without asking the user.</param>
/// <param name="LoginHint">The user the application expects.</param>
/// <param name="ReceivedAt">When the request came, in seconds since 1970.</param>
/// <param name="Refusal">Why the answer is a failure, already decided.</param>
/// <param name="LoginShown">Whether the user has been in the login page for this request.</param>
public sealed record SamlSignInState(
    string ClientId,
    string? RequestId,
    string Url,
    string? RelayState,
    IReadOnlyList<string> Contexts,
    bool ForceAuthn,
    bool IsPassive,
    string? LoginHint,
    long ReceivedAt,
    SamlStatus? Refusal = null,
    bool LoginShown = false)
{
    private static readonly string[] OneFactor =
        [SamlConstants.AuthenticationContexts.Unspecified, SamlConstants.AuthenticationContexts.Password, SamlConstants.AuthenticationContexts.PasswordProtectedTransport];

    private static readonly string[] MoreFactors = [SamlConstants.AuthenticationContexts.RefedsMfa, SamlConstants.AuthenticationContexts.MicrosoftMfa];

    /// <summary>Whether this server knows none of the ways to sign in that the application accepts.</summary>
    public bool AsksForTheImpossible => Contexts.Count > 0 && !Contexts.Any(c => OneFactor.Contains(c) || MoreFactors.Contains(c));

    /// <summary>Whether the application only accepts a sign-in with more than one factor.</summary>
    public bool RequiresMfa => Contexts.Any(MoreFactors.Contains) && !Contexts.Any(OneFactor.Contains);

    /// <summary>How the assertion says that the user signed in: with one of the names the application used, when it used any.</summary>
    public string ContextOf(ClaimsPrincipal user)
    {
        if (HasMoreFactors(user))
        {
            return Contexts.FirstOrDefault(MoreFactors.Contains) ?? Contexts.FirstOrDefault(OneFactor.Contains) ?? SamlConstants.AuthenticationContexts.RefedsMfa;
        }

        return Contexts.FirstOrDefault(OneFactor.Contains)
            ?? (user.HasClaim(JwtClaimTypes.AuthenticationMethod, "pwd") ? SamlConstants.AuthenticationContexts.PasswordProtectedTransport : SamlConstants.AuthenticationContexts.Unspecified);
    }

    public static bool HasMoreFactors(ClaimsPrincipal user) => user.HasClaim(JwtClaimTypes.AuthenticationMethod, SignIn.MultiFactor);
}
