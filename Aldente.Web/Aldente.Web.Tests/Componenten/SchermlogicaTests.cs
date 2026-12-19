using Aldente.Web.Components;
using Aldente.Web.Models;
using Aldente.Web.Pages;
using Aldente.Web.Services;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;

namespace Aldente.Web.Tests.Componenten;

/// Schermlogica uit de audit van 2026-12-19 die voorheen enkel in de browser gecontroleerd was.
public class SchermlogicaTests : ComponentTestBasis
{
    private async Task<IRenderedComponent<GroupEditDialog>> OpenGroepAsync(QuoteGroup groep)
    {
        var catalog = Services.GetRequiredService<CatalogStore>();
        await catalog.EnsureLoadedAsync();
        await catalog.AddBrandAsync("Durlet");
        await catalog.AddBrandItemAsync("Durlet", new CatalogItem { Name = "Como", Price = 1200, Margin = 30 });

        var cut = Render<GroupEditDialog>();
        await cut.InvokeAsync(() => cut.Instance.OpenAsync(groep, isExisting: true));
        return cut;
    }

    private static AngleSharp.Dom.IElement Prijsveld(IRenderedComponent<GroupEditDialog> cut) =>
        cut.FindAll("input[step='0.01'][placeholder='0']")[0];

    [Fact]
    public async Task Groepsdialoog_neemt_de_stockprijs_over_en_zet_ze_vast()
    {
        var cut = await OpenGroepAsync(QuoteFactory.NewGroup("Tafel"));

        cut.Find("input[placeholder='Merk']").Input("Durlet");
        cut.Find("input[placeholder='Voeg een omschrijving toe']").Input("Como");

        Assert.Equal("1200", Prijsveld(cut).GetAttribute("value"));
        Assert.True(Prijsveld(cut).HasAttribute("disabled"));
    }

    [Fact]
    public async Task Groepsdialoog_koppelt_opnieuw_als_het_merk_achteraf_gewijzigd_wordt()
    {
        // L7: eerst de omschrijving, dan pas het merk - voorheen bleef de oude prijs dan staan maar lag ze toch vast.
        var groep = QuoteFactory.NewGroup("Tafel");
        groep.Lines[0].Brand = "Zeus";
        groep.Lines[0].Description = "Como";
        groep.Lines[0].UnitPrice = 999;
        var cut = await OpenGroepAsync(groep);

        Assert.False(Prijsveld(cut).HasAttribute("disabled"));

        cut.Find("input[placeholder='Merk']").Input("Durlet");

        Assert.Equal("1200", Prijsveld(cut).GetAttribute("value"));
        Assert.True(Prijsveld(cut).HasAttribute("disabled"));
    }

    [Fact]
    public async Task Groepsdialoog_een_afwijkende_prijs_is_aanpasbaar_met_een_knop_om_de_stockprijs_over_te_nemen()
    {
        var groep = QuoteFactory.NewGroup("Tafel");
        groep.Lines[0].Brand = "Durlet";
        groep.Lines[0].Description = "Como";
        groep.Lines[0].UnitPrice = 999;
        var cut = await OpenGroepAsync(groep);

        Assert.Contains("wijkt af van de stockprijs", cut.Markup);
        cut.Find("button.d-link").Click();

        Assert.Equal("1200", Prijsveld(cut).GetAttribute("value"));
        Assert.True(Prijsveld(cut).HasAttribute("disabled"));
    }

    [Fact]
    public async Task Groepsdialoog_Merkloos_zet_het_vaste_stockmerk_en_schakelt_het_merkveld_uit()
    {
        var cut = await OpenGroepAsync(QuoteFactory.NewGroup("Tafel"));

        cut.Find(".brandless-check input").Change(true);

        var merk = cut.Find("input[placeholder='Merk']");
        Assert.Equal(CatalogStore.BrandlessBrand, merk.GetAttribute("value"));
        Assert.True(merk.HasAttribute("disabled"));
    }

    [Fact]
    public async Task Klantenscherm_een_dubbele_naam_geeft_een_melding_en_de_invoer_blijft_staan()
    {
        var cut = Render<ClientsPage>();
        var velden = () => cut.FindAll(".clients-add input");

        velden()[0].Input("Jan Peeters");
        cut.Find(".clients-add button").Click();
        velden()[0].Input("jan peeters");
        velden()[1].Input("Andere straat 9");
        cut.Find(".clients-add button").Click();

        Assert.Contains(Alerts(), a => a.Contains("bestaat al"));
        Assert.Equal("Andere straat 9", velden()[1].GetAttribute("value"));
        Assert.Single(Services.GetRequiredService<ClientStore>().Clients);
    }

    [Fact]
    public void Editor_toont_een_blijvende_waarschuwing_als_het_concept_niet_bewaard_kan_worden()
    {
        ComponentFactories.AddStub<QuotePreview>(); // de A4-weergave zelf is hier niet nodig (meet in de browser)
        var conceptVol = true;
        JSInterop.SetupVoid("localStorage.setItem", i => (string)i.Arguments[0]! == "aldente.draft" && conceptVol)
            .SetException(new JSException("QuotaExceededError"));
        var cut = Render<QuoteEditor>();

        cut.FindAll(".dd-menu button").Single(b => b.TextContent.Contains("Voorbeeld laden")).Click();

        cut.WaitForAssertion(() => Assert.Contains("Concept niet bewaard", cut.Find(".state").TextContent));
    }
}
