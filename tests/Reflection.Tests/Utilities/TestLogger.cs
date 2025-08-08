using Microsoft.Extensions.Logging;
using System.Text;

namespace Reflection.Tests.Utilities;

/// <summary>
/// Test logger implementation that captures log messages for testing purposes.
/// </summary>
public sealed class TestLogger : ILogger
{
    private readonly StringBuilder _logOutput = new();
    private readonly object _lock = new();

    public string GetLogOutput()
    {
        lock (_lock)
        {
            return _logOutput.ToString();
        }
    }

    public void ClearLog()
    {
        lock (_lock)
        {
            _logOutput.Clear();
        }
    }

    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
    {
        var message = formatter(state, exception);
        lock (_lock)
        {
            _logOutput.AppendLine(message);
        }
    }
}

/// <summary>
/// Generic test logger that implements ILogger{T}.
/// </summary>
/// <typeparam name="T">The category type.</typeparam>
public sealed class TestLogger<T> : ILogger<T>
{
    private readonly TestLogger _logger = new();

    public string GetLogOutput() => _logger.GetLogOutput();
    public void ClearLog() => _logger.ClearLog();

    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => _logger.BeginScope(state);
    public bool IsEnabled(LogLevel logLevel) => _logger.IsEnabled(logLevel);
    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        => _logger.Log(logLevel, eventId, state, exception, formatter);
}
