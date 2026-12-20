// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.GetDevicePage;

/// <summary>
/// The device flow (RFC 8628) verification page: the user types the code the device shows, or arrives with it in
/// <c>user_code</c>, then grants or denies the device's request as on the consent page.
/// </summary>
public sealed record Handler() : GetHandlerAsync<Request>(PageRoutes.Device)
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .WithName("GetDevicePage")
            .WithTags("Authorization");

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var http = request.HttpContext;
        if (http.User.Identity?.IsAuthenticated != true)
        {
            return FlowPages.RedirectToLogin(http.Request.Path + http.Request.QueryString);
        }

        if (string.IsNullOrWhiteSpace(request.UserCode))
        {
            return DeviceView.RenderCodeForm(request.Pages, http, error: null);
        }

        var code = DeviceView.Normalize(request.UserCode);
        var context = await request.Devices.GetAuthorizationContextAsync(code);
        if (context == null)
        {
            return DeviceView.RenderCodeForm(request.Pages, http, "That code is not valid or has expired.");
        }

        return ConsentView.Render(request.Pages, http, returnUrl: string.Empty, context.Client, context.ValidatedResources, error: null, userCode: code);
    }
}
