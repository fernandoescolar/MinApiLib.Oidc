// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features.PostDeviceConsentForm;

public readonly record struct Request(
    HttpContext HttpContext,
    [FromForm] string? UserCode,
    [FromForm] string? Button,
    [FromForm] bool? Remember,
    IFormCollection Form,
    [FromServices] IDeviceFlowInteractionService Devices,
    [FromServices] FlowPageRenderer Pages);
