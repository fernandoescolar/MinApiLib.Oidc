// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.GetDevicePage;

public readonly record struct Request(
    HttpContext HttpContext,
    [FromQuery(Name = "user_code")] string? UserCode,
    [FromServices] IDeviceFlowInteractionService Devices,
    [FromServices] FlowPageRenderer Pages);
