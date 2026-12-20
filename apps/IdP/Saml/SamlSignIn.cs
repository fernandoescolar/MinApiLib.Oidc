// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Saml;

/// <summary>
/// The sign-in to an application of SAML. The message comes from another site, maybe in a form, and then the browser does not
/// send the session: it is checked first, and the answer is decided in an address of this server.
/// </summary>
public sealed class SamlSignIn(
    SamlApplications applications,
    SamlCertificates certificates,
    SamlAddresses addresses,
    SamlState states,
    SamlUsers samlUsers,
    UserManager<IdPUser> users,
    IUserSession session,
    IProfileService profile,
    IEventService events,
    TimeProvider clock)
{
    /// <summary>Checks a request. The answer is where it goes on.</summary>
    /// <exception cref="SamlException">It is not valid, so there is nowhere to send an answer.</exception>
    public async Task<string> ReceiveAsync(SamlMessage message, CancellationToken cancellationToken)
    {
        if (message.IsResponse)
        {
            throw new SamlException("There is no SAML request.");
        }

        var request = SamlAuthnRequest.Read(message);
        var (application, _) = await applications.GetByEntityIdAsync(request.Issuer, cancellationToken);
        SamlApplications.CheckSignature(message, application);
        await addresses.CheckAsync(request.Destination, PageRoutes.SamlSignIn);
        if (request.ProtocolBinding is not (null or SamlConstants.Bindings.Post))
        {
            throw new SamlException("This server only answers with the POST binding.");
        }

        return ContinueUrl(new(
            application.ClientId,
            request.Id,
            ChooseUrl(application, request),
            message.RelayState,
            request.AuthenticationContexts,
            request.ForceAuthn,
            request.IsPassive,
            request.LoginHint,
            clock.GetUtcNow().ToUnixTimeSeconds(),
            CheckNameId(application, request)));
    }

    /// <summary>Starts a sign-in without a request. The answer is where it goes on.</summary>
    /// <exception cref="SamlException">The application does not accept it.</exception>
    public async Task<string> StartAsync(string clientId, CancellationToken cancellationToken)
    {
        var (application, _) = await applications.GetAsync(clientId, cancellationToken);
        if (!application.AllowIdPInitiated)
        {
            throw new SamlException("The sign-in to this application starts in the application.");
        }

        return ContinueUrl(new(clientId, null, application.ConsumerServices[0].Url, application.DefaultRelayState, [], false, false, null, clock.GetUtcNow().ToUnixTimeSeconds()));
    }

    /// <summary>Answers the application, or sends the user to the login page.</summary>
    /// <exception cref="SamlException">The request is too old, or the application is not registered any more.</exception>
    public async Task<IResult> ContinueAsync(HttpContext http, string? token)
    {
        var state = states.Read<SamlSignInState>(token) ?? throw new SamlException("The sign-in took too long. Start again in the application.");
        var (application, client) = await applications.GetAsync(state.ClientId, http.RequestAborted);
        if (!application.ConsumerServices.Any(s => s.Url == state.Url))
        {
            throw new SamlException("The address of the application is not registered.");
        }

        if (state.Refusal != null)
        {
            return await RefuseAsync(state, state.Refusal, http);
        }

        if (state.AsksForTheImpossible)
        {
            return await RefuseAsync(state, NoContext, http);
        }

        if (!await IsSignedInAsync(http.User, state, client))
        {
            return state.IsPassive
                ? await RefuseAsync(state, new(SamlConstants.StatusCodes.Responder, SamlConstants.StatusCodes.NoPassive, "The user has to sign in."), http)
                : Results.Redirect(PageRoutes.LoginWithReturnUrl(ContinueUrl(state with { LoginShown = true })));
        }

        if (state.RequiresMfa && !SamlSignInState.HasMoreFactors(http.User))
        {
            return state.LoginShown || state.IsPassive
                ? await RefuseAsync(state, NoContext, http)
                : Results.Redirect(PageRoutes.LoginWithReturnUrl(ContinueUrl(state with { LoginShown = true })));
        }

        return await AnswerAsync(http, state, application, client);
    }

    private static SamlStatus NoContext { get; } = new(SamlConstants.StatusCodes.Responder, SamlConstants.StatusCodes.NoAuthnContext, "The user cannot sign in in the way the application asks for.");

    private string ContinueUrl(SamlSignInState state) => $"{PageRoutes.SamlSignInCallback}?request={Uri.EscapeDataString(states.Protect(state))}";

    private async Task<IResult> AnswerAsync(HttpContext http, SamlSignInState state, SamlApplicationDocument application, Client client)
    {
        var user = await users.FindByIdAsync(http.User.GetSubjectId());
        var sessionId = await session.GetSessionIdAsync();
        var nameId = user == null || sessionId == null ? null : SamlUsers.NameIdOf(application, user, sessionId);
        if (nameId == null)
        {
            return await RefuseAsync(state, new(SamlConstants.StatusCodes.Responder, SamlConstants.StatusCodes.AuthnFailed, application.UserId == SamlUserId.Email
                ? "The user has no verified e-mail address."
                : "The user has no identifier for this application."), http);
        }

        var assertion = new SamlAssertion
        {
            Audience = application.EntityId,
            NameId = nameId,
            AuthenticatedAt = http.User.GetAuthenticationTime(),
            SessionIndex = SamlUsers.SessionIndexOf(application, sessionId!),
            AuthenticationContext = state.ContextOf(http.User),
            Lifetime = TimeSpan.FromSeconds(application.AssertionLifetime),
            Attributes = await samlUsers.GetAttributesAsync(application, client, http.User, user!)
        };

        // For the logout: the session knows where the user is signed in.
        await session.AddClientIdAsync(application.ClientId);
        await events.RaiseAsync(SamlEvent.SignedIn(application.ClientId, user!.Id, user.UserName));
        return await SendAsync(state, application, SamlStatus.Success, assertion, http.RequestAborted);
    }

    private async Task<IResult> RefuseAsync(SamlSignInState state, SamlStatus status, HttpContext http)
    {
        var (application, _) = await applications.GetAsync(state.ClientId, http.RequestAborted);
        await events.RaiseAsync(SamlEvent.NotSignedIn(state.ClientId, status.Message ?? status.SubCode!, http.User.Identity?.IsAuthenticated == true ? http.User.GetSubjectId() : null));
        return await SendAsync(state, application, status, null, http.RequestAborted);
    }

    private async Task<IResult> SendAsync(SamlSignInState state, SamlApplicationDocument application, SamlStatus status, SamlAssertion? assertion, CancellationToken cancellationToken)
    {
        using var encryption = application is { EncryptAssertions: true, EncryptionCertificate: { } certificate } ? SamlApplications.Load(certificate) : null;
        var response = new SamlResponse
        {
            Issuer = await addresses.GetEntityIdAsync(),
            Destination = state.Url,
            InResponseTo = state.RequestId,
            IssueInstant = clock.GetUtcNow(),
            Status = status,
            Assertion = assertion
        };
        var xml = response.ToXml(new()
        {
            SigningCertificate = await certificates.GetActiveAsync(cancellationToken),
            SignResponse = application.SignResponse,
            EncryptionCertificate = encryption,
            EncryptionAlgorithm = application.EncryptionAlgorithm
        });
        return new SamlPostResult(new SamlOutgoingMessage(xml, state.Url, IsResponse: true, state.RelayState).ToPostPage());
    }

    // The same conditions that the authorize endpoint asks of a session.
    private async Task<bool> IsSignedInAsync(ClaimsPrincipal user, SamlSignInState state, Client client)
    {
        if (user.Identity?.IsAuthenticated != true)
        {
            return false;
        }

        var active = new IsActiveContext(user, client, "SamlSignIn");
        await profile.IsActiveAsync(active);
        if (!active.IsActive)
        {
            return false;
        }

        var provider = user.GetIdentityProvider();
        var allowed = provider == SignIn.LocalIdentityProvider ? client.EnableLocalLogin : client.IdentityProviderRestrictions is not { Count: > 0 } only || only.Contains(provider);
        var signedInAt = new DateTimeOffset(user.GetAuthenticationTime()).ToUnixTimeSeconds();
        return allowed
            && (!state.ForceAuthn || signedInAt >= state.ReceivedAt)
            && (client.UserSsoLifetime is not { } lifetime || clock.GetUtcNow().ToUnixTimeSeconds() - signedInAt <= lifetime);
    }

    // Only to a registered address, whoever signs the request: otherwise anybody could ask for the assertion of somebody else.
    private static string ChooseUrl(SamlApplicationDocument application, SamlAuthnRequest request)
    {
        if (request.AssertionConsumerServiceUrl is { } url)
        {
            return application.ConsumerServices.Any(s => s.Url == url) ? url : throw new SamlException("The address of the application is not registered.");
        }

        return request.AssertionConsumerServiceIndex is { } index
            ? application.ConsumerServices.FirstOrDefault(s => s.Index == index)?.Url ?? throw new SamlException("The address of the application is not registered.")
            : application.ConsumerServices[0].Url;
    }

    private static SamlStatus? CheckNameId(SamlApplicationDocument application, SamlAuthnRequest request)
    {
        var format = FormatOf(application.UserId);
        return request.NameIdFormat is null or SamlConstants.NameIdFormats.Unspecified || request.NameIdFormat == format
            ? null
            : new(SamlConstants.StatusCodes.Requester, SamlConstants.StatusCodes.InvalidNameIdPolicy, $"The application asks for the identifier {request.NameIdFormat}, and it is registered with {format}.");
    }

    private static string FormatOf(SamlUserId userId) => userId switch
    {
        SamlUserId.Email => SamlConstants.NameIdFormats.EmailAddress,
        SamlUserId.UserName => SamlConstants.NameIdFormats.Unspecified,
        SamlUserId.Transient => SamlConstants.NameIdFormats.Transient,
        _ => SamlConstants.NameIdFormats.Persistent
    };
}
