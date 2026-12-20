// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.IntegrationTests.Installations;

/// <summary>An application of the host that gets the back-channel logout notifications of the installations.</summary>
public sealed class LogoutReceiver : IAsyncDisposable
{
    private readonly ConcurrentDictionary<string, TaskCompletionSource<string>> _tokens = new(StringComparer.Ordinal);
    private WebApplication? _app;

    public int Port => new Uri(_app!.Urls.Single()).Port;

    public Task StartAsync()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        _app = builder.Build();
        _app.MapPost("/logout/{client}", async (string client, HttpRequest request) =>
        {
            var form = await request.ReadFormAsync();
            Token(client).TrySetResult(form["logout_token"].ToString());
        });
        return _app.StartAsync();
    }

    /// <summary>The URI where the containers notify the logouts of that client.</summary>
    public string UriFor(string client) => $"http://host.testcontainers.internal:{Port}/logout/{client}";

    /// <summary>Waits for the logout token of that client.</summary>
    public Task<string> WaitAsync(string client) => Token(client).Task.WaitAsync(TimeSpan.FromSeconds(30), TestContext.Current.CancellationToken);

    public ValueTask DisposeAsync() => _app?.DisposeAsync() ?? ValueTask.CompletedTask;

    private TaskCompletionSource<string> Token(string client) => _tokens.GetOrAdd(client, _ => new(TaskCreationOptions.RunContinuationsAsynchronously));
}
