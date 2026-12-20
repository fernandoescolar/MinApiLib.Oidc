// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Server.Features.Authorize;

/// <summary>
/// Sends the user to a page, with the authorize request as return URL. Registered by <c>AddPromptRedirect</c>.
/// </summary>
internal sealed class RedirectPromptHandler : IAuthorizePromptHandler
{
    private readonly string _url;

    public RedirectPromptHandler(string url)
    {
        _url = url;
    }

    public Task<InteractionResponse> ProcessAsync(ValidatedAuthorizeRequest request, string prompt)
        => Task.FromResult(new InteractionResponse { RedirectUrl = _url });
}
