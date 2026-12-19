using Aldente.Web.Services;
using Bunit;
using Microsoft.Extensions.DependencyInjection;

namespace Aldente.Web.Tests.Componenten;

/// Basis voor de componenttests (bUnit, MIT-licentie - toegevoegd na de audit van 2026-12-19 om de logica in de
/// schermen zelf te testen, die voorheen enkel manueel in de browser gecontroleerd werd). Registreert dezelfde
/// services als Program.cs; de JS-interop staat in "Loose"-modus: elke niet-ingestelde aanroep (localStorage,
/// dialoogjes, ...) geeft gewoon een standaardwaarde terug, zodat een test enkel hoeft in te stellen wat ze nodig heeft.
public abstract class ComponentTestBasis : BunitContext
{
    protected ComponentTestBasis()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddScoped<PrintSettingsStore>();
        Services.AddScoped<CatalogStore>();
        Services.AddScoped<QuoteRepository>();
        Services.AddScoped<ClientStore>();
        Services.AddScoped<AppLogService>();
        Services.AddScoped<UpdateCheckService>();
    }

    /// De meldingen die via window.alert getoond werden.
    protected IReadOnlyList<string> Alerts() =>
        JSInterop.Invocations["alert"].Select(i => (string)i.Arguments[0]!).ToList();
}
