using Microsoft.Extensions.Logging;

namespace Aldente.Web.Services;

/// <summary>
/// Stuurt elke Warning/Error/Critical-logregel van .NET zelf (bv. een onverwerkte .NET-fout tijdens het
/// renderen, die anders enkel via console.error verscheen - zie bevinding 15 van de audit van 2026-12-18)
/// ook naar <see cref="AppLogService"/>, zodat ze in het Logboek te zien is. <see cref="logInterop.js"/> dekt
/// enkel fouten buiten .NET om (JS zelf); dit dekt de .NET-kant.
/// </summary>
public sealed class AppLogLoggerProvider(IServiceProvider services) : ILoggerProvider
{
    public ILogger CreateLogger(string categoryName) => new AppLogger(categoryName, services);

    public void Dispose()
    {
    }

    private sealed class AppLogger(string categoryName, IServiceProvider services) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Warning;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (!IsEnabled(logLevel))
            {
                return;
            }

            var message = formatter(state, exception);
            var tekst = exception is null
                ? $"[{categoryName}] {logLevel}: {message}"
                : $"[{categoryName}] {logLevel}: {message} - {exception}";

            // Lazy opgehaald (i.p.v. in de constructor), want AppLogService is scoped en de logging-provider
            // zelf wordt al vóór de DI-container helemaal klaar is aangemaakt.
            if (services.GetService(typeof(AppLogService)) is AppLogService appLog)
            {
                appLog.Log(tekst);
            }
        }
    }
}
