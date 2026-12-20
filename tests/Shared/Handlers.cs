// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MinApiLib.Oidc.Testing;

/// <summary>
/// Gives HttpClientFactory a new handler each time: it disposes the handlers it rotates out.
/// </summary>
public static class Handlers
{
    public static HttpMessageHandler Recording(RequestLog log, HttpMessageHandler inner) => new RecordingHandler(log) { InnerHandler = inner };

    public static HttpMessageHandler NonDisposing(HttpMessageHandler inner) => new Forwarding(inner);

    private sealed class Forwarding(HttpMessageHandler inner) : HttpMessageHandler
    {
        // The inner handler is shared by the test: it is not disposed with this one.
        private readonly HttpMessageInvoker _inner = new(inner, disposeHandler: false);

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => _inner.SendAsync(request, cancellationToken);

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _inner.Dispose();
            }

            base.Dispose(disposing);
        }
    }
}
