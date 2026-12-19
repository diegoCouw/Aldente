using Aldente.Web.Components;
using Aldente.Web.Models;
using Bunit;
using Microsoft.AspNetCore.Components;

namespace Aldente.Web.Tests.Componenten;

/// Bevinding L10 van de audit van 2026-12-19 (Diego: "dit moet toch vragen of je het wilt annuleren"): een
/// bewerkdialoog sluiten met niet-opgeslagen wijzigingen (Annuleren, kruisje of Escape) vraagt eerst bevestiging.
public class AnnulerenTests : ComponentTestBasis
{
    private async Task<IRenderedComponent<SubjectEditDialog>> OpenBetreftAsync(EventCallback<string> onSave = default)
    {
        var cut = Render<SubjectEditDialog>(p => p.Add(x => x.OnSave, onSave));
        await cut.InvokeAsync(() => cut.Instance.OpenAsync(new Quote { Subject = "Origineel" }));
        return cut;
    }

    private int AantalVragen() => JSInterop.Invocations["confirm"].Count;
    private int AantalKeerGesloten() => JSInterop.Invocations["dialogInterop.close"].Count;

    [Fact]
    public async Task Zonder_wijzigingen_sluit_Annuleren_meteen_zonder_te_vragen()
    {
        var cut = await OpenBetreftAsync();

        cut.FindAll("button").Single(b => b.TextContent.Trim() == "Annuleren").Click();

        Assert.Equal(0, AantalVragen());
        Assert.Equal(1, AantalKeerGesloten());
    }

    [Fact]
    public async Task Met_wijzigingen_vraagt_Annuleren_eerst_en_blijft_open_bij_nee()
    {
        JSInterop.Setup<bool>("confirm", _ => true).SetResult(false);
        var cut = await OpenBetreftAsync();
        cut.Find("input").Input("Gewijzigd");

        cut.FindAll("button").Single(b => b.TextContent.Trim() == "Annuleren").Click();

        Assert.Equal(AnnuleerBevestiging.Vraag, JSInterop.Invocations["confirm"].Single().Arguments[0]);
        Assert.Equal(0, AantalKeerGesloten());
    }

    [Fact]
    public async Task Het_kruisje_en_Escape_vragen_ook_en_sluiten_bij_ja()
    {
        JSInterop.Setup<bool>("confirm", _ => true).SetResult(true);
        var cut = await OpenBetreftAsync();
        cut.Find("input").Input("Gewijzigd");

        cut.Find("button.d-close").Click();
        await cut.Find("dialog").TriggerEventAsync("oncancel", EventArgs.Empty); // Escape

        Assert.Equal(2, AantalVragen());
        Assert.Equal(2, AantalKeerGesloten());
    }

    [Fact]
    public async Task Opslaan_vraagt_niets()
    {
        var bewaard = "";
        var cut = await OpenBetreftAsync(EventCallback.Factory.Create<string>(this, s => bewaard = s));
        cut.Find("input").Input("Gewijzigd");

        cut.FindAll("button").Single(b => b.TextContent.Trim() == "Opslaan").Click();

        Assert.Equal("Gewijzigd", bewaard);
        Assert.Equal(0, AantalVragen());
    }

    [Fact]
    public async Task Groepsdialoog_vraagt_ook_bij_een_gewijzigde_regel()
    {
        JSInterop.Setup<bool>("confirm", _ => true).SetResult(false);
        var cut = Render<GroupEditDialog>();
        await cut.InvokeAsync(() => cut.Instance.OpenAsync(QuoteFactory.NewGroup("Tafel"), isExisting: true));
        cut.Find("input[placeholder='Merk']").Input("Zeus");

        cut.FindAll("button").First(b => b.TextContent.Trim() == "Annuleren").Click();

        Assert.Equal(1, AantalVragen());
        Assert.Equal(0, AantalKeerGesloten());
    }
}
