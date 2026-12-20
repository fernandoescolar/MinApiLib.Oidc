// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.PostDeviceCodeForm;

/// <summary>The user typed the code: show the device's request.</summary>
public sealed record Handler() : PostHandler<Request>(PageRoutes.Device)
{
    protected override RouteHandlerBuilder Configure(RouteHandlerBuilder builder)
        => builder
            .WithName("PostDeviceCodeForm")
            .WithTags("Authorization");

    protected override IResult Handle(Request request)
        => Results.Redirect(PageRoutes.Device + "?user_code=" + Uri.EscapeDataString(DeviceView.Normalize(request.UserCode ?? string.Empty)));
}
