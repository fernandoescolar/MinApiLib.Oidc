// Copyright (c) Fernando Escolar.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace IdP.Tests.Features.Setup;

/// <summary>The log of a server, where an operator reads the setup code.</summary>
public sealed class SetupLog : ILoggerProvider, ILogger
{
    private readonly ConcurrentQueue<string> _messages = new();

    public IReadOnlyList<string> Codes => _messages.SelectMany(m => Regex.Matches(m, "(?<=setup code )[A-Z2-9]{4}-[A-Z2-9]{4}-[A-Z2-9]{4}")).Select(m => m.Value).ToList();

    public ILogger CreateLogger(string categoryName) => this;

    public IDisposable? BeginScope<TState>(TState state)
        where TState : notnull
        => null;

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        => _messages.Enqueue(formatter(state, exception));

    public void Dispose()
    {
    }
}
