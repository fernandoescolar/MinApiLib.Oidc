// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Saml;

/// <summary>
/// The single logout of SAML. The browser goes through the applications of the session, one after another, because they close
/// their session with a cookie that most browsers do not send from a frame. The user is signed out here before, so when one
/// application does not answer, only the ones after it stay open.
/// </summary>
public sealed class SamlLogout(
    SamlApplications applications,
    SamlCertificates certificates,
    SamlAddresses addresses,
    SamlState states,
    UserManager<IdPUser> users,
    IUserSession session,
    IOidcServerInteractionService interaction,
    IMessageStore<LogoutMessage> messages,
    TimeProvider clock,
    ILogger<SamlLogout> logger)
{
    private const string CookieName = "idp.saml.logout";
    private static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(10);
    private static readonly TimeSpan Skew = TimeSpan.FromMinutes(5);

    /// <summary>Checks a message of an application: that it wants a logout, or that it did one. The answer is where it goes on.</summary>
    /// <exception cref="SamlException">It is not valid.</exception>
    public async Task<string> ReceiveAsync(SamlMessage message, CancellationToken cancellationToken)
    {
        if (message.IsResponse)
        {
            var response = SamlLogoutResponse.Read(message);
            if (!response.Status.IsSuccess)
            {
                logger.LogWarning("An application of SAML could not close its session: {Status}", response.Status.SubCode ?? response.Status.Code);
            }

            return PageRoutes.SamlLogoutNext;
        }

        var request = SamlLogoutRequest.Read(message);
        var (application, _) = await applications.GetByEntityIdAsync(request.Issuer, cancellationToken);
        var isSigned = SamlApplications.CheckSignature(message, application);
        await addresses.CheckAsync(request.Destination, PageRoutes.SamlLogout);
        if (application.LogoutUrl == null)
        {
            throw new SamlException("The application has no logout address registered.");
        }

        var now = clock.GetUtcNow();
        if (request.IssueInstant > now + Skew || now >= (request.NotOnOrAfter ?? request.IssueInstant + Lifetime) + Skew)
        {
            throw new SamlException("The logout request is too old. Check the clocks of both servers.");
        }

        return Url(PageRoutes.SamlLogoutSession, new SamlLogoutState(application.ClientId, request.Id, message.RelayState, request.NameId.Value, request.SessionIndexes, isSigned));
    }

    /// <summary>Goes on with a logout that an application asked for: to the logout page, or back when there is nothing to close.</summary>
    /// <exception cref="SamlException">The request is too old.</exception>
    public async Task<IResult> ContinueAsync(HttpContext http, string? token)
    {
        var state = states.Read<SamlLogoutState>(token) ?? throw TooOld();
        var (application, client) = await applications.GetAsync(state.ClientId, http.RequestAborted);
        var back = new SamlLogoutReturnState(state.ClientId, state.RequestId, state.RelayState);

        var sessionId = await session.GetSessionIdAsync();
        var user = http.User.Identity?.IsAuthenticated == true ? await users.FindByIdAsync(http.User.GetSubjectId()) : null;
        if (user == null || sessionId == null)
        {
            return await AnswerAsync(application, back, SamlStatus.Success, http.RequestAborted);
        }

        // Never the session of another user.
        if (SamlUsers.NameIdOf(application, user, sessionId)?.Value != state.NameId && !state.SessionIndexes.Contains(SamlUsers.SessionIndexOf(application, sessionId)))
        {
            return await AnswerAsync(application, back, new(SamlConstants.StatusCodes.Requester, SamlConstants.StatusCodes.UnknownPrincipal), http.RequestAborted);
        }

        var logoutId = await messages.WriteAsync(new Message<LogoutMessage>(new LogoutMessage
        {
            ClientId = client.ClientId,
            ClientName = client.ClientName,
            ClientAuthenticated = state.IsSigned,
            SubjectId = user.Id,
            SessionId = sessionId,
            ClientIds = (await session.GetClientListAsync()).Where(id => id != client.ClientId).ToList(),
            PostLogoutRedirectUri = Url(PageRoutes.SamlLogoutReturn, back)
        }, clock.GetUtcNow().UtcDateTime));
        return Results.Redirect($"{PageRoutes.Logout}?logoutId={Uri.EscapeDataString(logoutId!)}");
    }

    /// <summary>Tells the application that asked for the logout that it is done.</summary>
    /// <exception cref="SamlException">It took too long.</exception>
    public async Task<IResult> ReturnAsync(string? token, CancellationToken cancellationToken)
    {
        var state = states.Read<SamlLogoutReturnState>(token) ?? throw TooOld();
        var (application, _) = await applications.GetAsync(state.ClientId, cancellationToken);
        return await AnswerAsync(application, state, SamlStatus.Success, cancellationToken);
    }

    /// <summary>After the user signed out here: where to start with the applications of SAML, or null when there is none.</summary>
    public async Task<string?> BeginAsync(HttpContext http, string? logoutId, LogoutRequest logout)
    {
        if (logoutId == null || (await ApplicationsOfAsync(logout, http.RequestAborted)).Count == 0)
        {
            return null;
        }

        SaveChain(http, new(logoutId, 0));
        return PageRoutes.SamlLogoutNext;
    }

    /// <summary>Goes to the next application of the logout, or back to the logout page after the last one.</summary>
    public async Task<IResult> NextAsync(HttpContext http)
    {
        var chain = states.Read<SamlLogoutChain>(http.Request.Cookies[CookieName]);
        if (chain == null)
        {
            return Results.Redirect(PageRoutes.Logout);
        }

        var logout = await interaction.GetLogoutContextAsync(chain.LogoutId);
        var pending = (await ApplicationsOfAsync(logout, http.RequestAborted)).Skip(chain.Done).ToList();
        var user = logout.SubjectId == null ? null : await users.FindByIdAsync(logout.SubjectId);
        foreach (var application in user == null ? [] : pending)
        {
            chain = chain with { Done = chain.Done + 1 };
            if (SamlUsers.NameIdOf(application, user!, logout.SessionId!) is not { } nameId)
            {
                continue;
            }

            SaveChain(http, chain);
            var now = clock.GetUtcNow();
            var request = new SamlLogoutRequest
            {
                Issuer = await addresses.GetEntityIdAsync(),
                Destination = application.LogoutUrl,
                IssueInstant = now,
                NotOnOrAfter = now + Skew,
                NameId = nameId,
                SessionIndexes = [SamlUsers.SessionIndexOf(application, logout.SessionId!)]
            };
            return await SendAsync(application, new(request.ToXml(), application.LogoutUrl!, IsResponse: false), http.RequestAborted);
        }

        http.Response.Cookies.Delete(CookieName, new CookieOptions { Path = PageRoutes.SamlLogout, Secure = http.Request.IsHttps });
        return Results.Redirect($"{PageRoutes.Logout}?logoutId={Uri.EscapeDataString(chain.LogoutId)}");
    }

    // The one that asked for the logout is told at the end, with the answer.
    private async Task<IReadOnlyList<SamlApplicationDocument>> ApplicationsOfAsync(LogoutRequest logout, CancellationToken cancellationToken)
        => logout.SubjectId == null || logout.SessionId == null
            ? []
            : await applications.WithLogoutAsync((logout.ClientIds ?? []).Where(id => id != logout.ClientId), cancellationToken);

    private async Task<IResult> AnswerAsync(SamlApplicationDocument application, SamlLogoutReturnState state, SamlStatus status, CancellationToken cancellationToken)
    {
        var url = application.LogoutResponseUrl ?? application.LogoutUrl ?? throw new SamlException("The application has no logout address registered.");
        var response = new SamlLogoutResponse
        {
            Issuer = await addresses.GetEntityIdAsync(),
            Destination = url,
            IssueInstant = clock.GetUtcNow(),
            InResponseTo = state.RequestId,
            Status = status
        };
        return await SendAsync(application, new(response.ToXml(), url, IsResponse: true, state.RelayState), cancellationToken);
    }

    private async Task<IResult> SendAsync(SamlApplicationDocument application, SamlOutgoingMessage message, CancellationToken cancellationToken)
    {
        var certificate = await certificates.GetActiveAsync(cancellationToken);
        if (application.LogoutBinding == SamlBinding.Redirect)
        {
            return Results.Redirect(message.ToRedirectUrl(certificate));
        }

        SamlSignature.Sign(message.Xml, certificate);
        return new SamlPostResult(message.ToPostPage());
    }

    private void SaveChain(HttpContext http, SamlLogoutChain chain)
        => http.Response.Cookies.Append(CookieName, states.Protect(chain), new CookieOptions
        {
            HttpOnly = true,
            Secure = http.Request.IsHttps,
            SameSite = SameSiteMode.Lax,
            Path = PageRoutes.SamlLogout,
            MaxAge = Lifetime,
            IsEssential = true
        });

    private string Url<T>(string path, T state) where T : class => $"{path}?request={Uri.EscapeDataString(states.Protect(state))}";

    private static SamlException TooOld() => new("The logout took too long.");
}
