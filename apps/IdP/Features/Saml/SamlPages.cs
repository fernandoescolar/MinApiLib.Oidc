// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Features;

/// <summary>What the endpoints of SAML share: a message that is not valid ends in the error page, because there is nobody to answer.</summary>
public static class SamlPages
{
    public static async Task<IResult> RunAsync(HttpContext http, FlowPageRenderer pages, IEventService events, Func<Task<IResult>> action)
    {
        try
        {
            return await action();
        }
        catch (SamlException ex)
        {
            await events.RaiseAsync(SamlEvent.Refused(ex.Message));
            http.Response.StatusCode = StatusCodes.Status400BadRequest;
            return pages.Render("error", "Error", new { error = "The application sent something that is not valid.", errorDescription = ex.Message, requestId = http.TraceIdentifier });
        }
    }
}
