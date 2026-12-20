// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.PostDeviceConsentForm;

/// <summary>The user granted or denied the device's request.</summary>
public sealed record Handler() : PostHandlerAsync<Request>("/device/consent")
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .WithName("PostDeviceConsentForm")
            .WithTags("Authorization");

    protected override async Task<IResult> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var http = request.HttpContext;
        if (http.User.Identity?.IsAuthenticated != true)
        {
            return FlowPages.RedirectToLogin(PageRoutes.Device);
        }

        var code = DeviceView.Normalize(request.UserCode ?? string.Empty);
        var context = await request.Devices.GetAuthorizationContextAsync(code);
        if (context == null)
        {
            return DeviceView.RenderCodeForm(request.Pages, http, "That code is not valid or has expired.");
        }

        ConsentResponse consent;
        if (request.Button != "allow")
        {
            consent = new ConsentResponse { Error = AuthorizationError.AccessDenied };
        }
        else
        {
            var granted = Consent.Build(context.ValidatedResources, request.Form["scopes"].OfType<string>().ToArray(), request.Remember == true);
            if (granted == null)
            {
                return ConsentView.Render(request.Pages, http, string.Empty, context.Client, context.ValidatedResources, "Choose at least one permission, or deny the request.", code);
            }

            consent = granted;
        }

        var result = await request.Devices.HandleRequestAsync(code, consent);
        if (result.IsError)
        {
            return DeviceView.RenderCodeForm(request.Pages, http, result.ErrorDescription ?? "The device could not be authorized.");
        }

        var name = context.Client.ClientName ?? context.Client.ClientId;
        return result.IsAccessDenied
            ? request.Pages.Message("Request denied", $"{name} was not given access. You can close this page.", PageRoutes.Account, "Go to my account")
            : request.Pages.Message("Device connected", $"{name} now has access. You can close this page and go back to the device.", PageRoutes.Account, "Go to my account");
    }
}
