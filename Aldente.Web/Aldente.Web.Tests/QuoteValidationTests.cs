using Aldente.Web.Models;

namespace Aldente.Web.Tests;

public class QuoteValidationTests
{
    [Fact]
    public void Validate_lege_offerte_meldt_precies_de_ontbrekende_klant_groepen_en_voorwaarden()
    {
        var issues = QuoteValidation.Validate(QuoteFactory.EmptyQuote());

        Assert.Equal(7, issues.Count);
        Assert.Contains(issues, i => i.Where == "Klant" && i.Message == "naam ontbreekt");
        Assert.Contains(issues, i => i.Where == "Klant" && i.Message == "straat en nummer ontbreken");
        Assert.Contains(issues, i => i.Where == "Klant" && i.Message == "postcode ontbreekt");
        Assert.Contains(issues, i => i.Where == "Klant" && i.Message == "gemeente ontbreekt");
        Assert.Contains(issues, i => i.Where == "Klant" && i.Message == "telefoonnummer ontbreekt");
        Assert.Contains(issues, i => i.Where == "Groepen" && i.Message == "er is nog geen groep toegevoegd");
        Assert.Contains(issues, i => i.Where == "Voorwaarden" && i.Message == "leveringstermijn ontbreekt");
        // Plaats, datum, onderwerp en de andere voorwaarden staan al vooringevuld in een nieuwe offerte.
        Assert.DoesNotContain(issues, i => i.Where == "Offerte");
    }

    [Fact]
    public void Validate_voorbeeldofferte_mist_bewust_enkele_merken_en_een_prijs()
    {
        var issues = QuoteValidation.Validate(QuoteFactory.SampleQuote());

        Assert.Equal(5, issues.Count);
        Assert.Contains(issues, i => i.Where == "Groep 1 (Tafel), regel 2" && i.Message == "merk ontbreekt");
        Assert.Contains(issues, i => i.Where == "Groep 1 (Tafel), regel 3" && i.Message == "merk ontbreekt");
        Assert.Contains(issues, i => i.Where == "Groep 1 (Tafel), regel 3" && i.Message == "prijs ontbreekt");
        Assert.Contains(issues, i => i.Where == "Groep 6 (Kunstwerk: Rayes Vardy), regel 1" && i.Message == "merk ontbreekt");
        // Sinds de audit van 2026-12-19 (M11) ook: een regel zonder omschrijving (de boekenplank heeft enkel een merk).
        Assert.Contains(issues, i => i.Where == "Groep 4 (Boekenplank), regel 1" && i.Message == "omschrijving (meubel/model) ontbreekt");
    }

    [Fact]
    public void Validate_volledig_ingevulde_offerte_geeft_geen_problemen()
    {
        var quote = QuoteFactory.EmptyQuote();
        quote.CustomerName = "Jan Janssens";
        quote.Street = "Dorpsstraat 1";
        quote.PostalCode = "1700";
        quote.City = "Dilbeek";
        quote.Phone = "04 87/87 87 27";
        quote.DeliveryTerm = "6 werkweken";
        var group = QuoteFactory.NewGroup("Tafel");
        group.Lines[0].Brand = "Zeus";
        group.Lines[0].Description = "Tavolo";
        group.Lines[0].UnitPrice = 100;
        quote.Groups.Add(group);

        var issues = QuoteValidation.Validate(quote);

        Assert.Empty(issues);
    }

    [Fact]
    public void Validate_groep_zonder_naam_meldt_dat_zonder_ook_de_catalogus_check_te_doen()
    {
        var quote = QuoteFactory.EmptyQuote();
        quote.Groups.Add(QuoteFactory.NewGroup(""));

        var issues = QuoteValidation.Validate(quote, groupCatalog: ["Tafel"]);

        Assert.Contains(issues, i => i.Where == "Groep 1" && i.Message == "de groepsnaam ontbreekt");
        Assert.DoesNotContain(issues, i => i.Message.Contains("staat niet in de lijst"));
    }

    [Fact]
    public void Validate_zonder_groepencatalogus_controleert_niet_of_de_naam_gekend_is()
    {
        var quote = QuoteFactory.EmptyQuote();
        quote.Groups.Add(QuoteFactory.NewGroup("Onbestaande Groep"));
        quote.Groups[0].Lines[0].Brand = "Merk";
        quote.Groups[0].Lines[0].UnitPrice = 1;

        var issues = QuoteValidation.Validate(quote);

        Assert.DoesNotContain(issues, i => i.Message.Contains("staat niet in de lijst"));
    }

    [Fact]
    public void Validate_met_groepencatalogus_meldt_een_groepsnaam_die_er_niet_in_staat()
    {
        var quote = QuoteFactory.EmptyQuote();
        quote.Groups.Add(QuoteFactory.NewGroup("Onbestaande Groep"));
        quote.Groups[0].Lines[0].Brand = "Merk";
        quote.Groups[0].Lines[0].UnitPrice = 1;

        var issues = QuoteValidation.Validate(quote, groupCatalog: QuoteFactory.DefaultGroupCatalog);

        Assert.Contains(issues, i => i.Message == "\"Onbestaande Groep\" staat niet in de lijst met groepen");
    }

    [Fact]
    public void Validate_groepencatalogus_aanvaardt_een_toevoeging_na_de_dubbele_punt()
    {
        var quote = QuoteFactory.EmptyQuote();
        quote.Groups.Add(QuoteFactory.NewGroup("Kunstwerk: Rayes Vardy"));
        quote.Groups[0].Lines[0].Brand = "Merk";
        quote.Groups[0].Lines[0].UnitPrice = 1;

        var issues = QuoteValidation.Validate(quote, groupCatalog: QuoteFactory.DefaultGroupCatalog);

        Assert.DoesNotContain(issues, i => i.Message.Contains("staat niet in de lijst"));
    }

    [Fact]
    public void Validate_groep_zonder_regels_meldt_dat()
    {
        var quote = QuoteFactory.EmptyQuote();
        quote.Groups.Add(new QuoteGroup { Name = "Tafel", Lines = [] });

        var issues = QuoteValidation.Validate(quote);

        Assert.Contains(issues, i => i.Where == "Groep 1 (Tafel)" && i.Message == "de groep heeft geen regels");
    }

    [Fact]
    public void Validate_regel_zonder_aantal_merk_of_prijs_meldt_alle_drie()
    {
        var quote = QuoteFactory.EmptyQuote();
        var group = QuoteFactory.NewGroup("Tafel");
        group.Lines[0].Qty = 0;
        group.Lines[0].Brand = "";
        group.Lines[0].UnitPrice = null;
        quote.Groups.Add(group);

        var issues = QuoteValidation.Validate(quote);

        Assert.Contains(issues, i => i.Where == "Groep 1 (Tafel), regel 1" && i.Message == "aantal ontbreekt");
        Assert.Contains(issues, i => i.Where == "Groep 1 (Tafel), regel 1" && i.Message == "merk ontbreekt");
        Assert.Contains(issues, i => i.Where == "Groep 1 (Tafel), regel 1" && i.Message == "prijs ontbreekt");
    }

    [Fact]
    public void Validate_merkloze_regel_meldt_geen_ontbrekend_merk()
    {
        var quote = QuoteFactory.EmptyQuote();
        var group = QuoteFactory.NewGroup("Tafel");
        group.Lines[0].Brand = "";
        group.Lines[0].IsBrandless = true;
        group.Lines[0].UnitPrice = 1;
        quote.Groups.Add(group);

        var issues = QuoteValidation.Validate(quote);

        Assert.DoesNotContain(issues, i => i.Message == "merk ontbreekt");
    }

    [Fact]
    public void Validate_regel_met_prijs_in_afwachting_meldt_geen_ontbrekende_prijs()
    {
        var quote = QuoteFactory.EmptyQuote();
        var group = QuoteFactory.NewGroup("Tafel");
        group.Lines[0].Brand = "Rimadesio";
        group.Lines[0].UnitPrice = null;
        group.Lines[0].IsPricePending = true;
        quote.Groups.Add(group);

        var issues = QuoteValidation.Validate(quote);

        Assert.DoesNotContain(issues, i => i.Message == "prijs ontbreekt");
    }

    [Fact]
    public void Validate_meldt_geen_ontbrekende_btw_als_requireVat_niet_aanstaat()
    {
        var quote = QuoteFactory.EmptyQuote();
        var group = QuoteFactory.NewGroup("Tafel");
        group.Lines[0].Brand = "Rimadesio";
        group.Lines[0].UnitPrice = 100;
        group.Lines[0].VatPercent = null;
        quote.Groups.Add(group);

        var issues = QuoteValidation.Validate(quote);

        Assert.DoesNotContain(issues, i => i.Message.Contains("btw"));
    }

    [Fact]
    public void Validate_meldt_ontbrekende_btw_als_requireVat_aanstaat_en_de_regel_een_prijs_heeft()
    {
        var quote = QuoteFactory.EmptyQuote();
        var group = QuoteFactory.NewGroup("Tafel");
        group.Lines[0].Brand = "Rimadesio";
        group.Lines[0].UnitPrice = 100;
        group.Lines[0].VatPercent = null;
        quote.Groups.Add(group);

        var issues = QuoteValidation.Validate(quote, requireVat: true);

        Assert.Contains(issues, i => i.Where == "Groep 1 (Tafel), regel 1" && i.Message.Contains("btw"));
    }

    [Fact]
    public void Validate_meldt_geen_ontbrekende_btw_als_requireVat_aanstaat_maar_de_btw_al_ingevuld_is()
    {
        var quote = QuoteFactory.EmptyQuote();
        var group = QuoteFactory.NewGroup("Tafel");
        group.Lines[0].Brand = "Rimadesio";
        group.Lines[0].UnitPrice = 100;
        group.Lines[0].VatPercent = 21;
        quote.Groups.Add(group);

        var issues = QuoteValidation.Validate(quote, requireVat: true);

        Assert.DoesNotContain(issues, i => i.Message.Contains("btw"));
    }

    [Fact]
    public void Validate_meldt_geen_ontbrekende_btw_als_requireVat_aanstaat_maar_de_prijs_in_afwachting_is()
    {
        var quote = QuoteFactory.EmptyQuote();
        var group = QuoteFactory.NewGroup("Tafel");
        group.Lines[0].Brand = "Rimadesio";
        group.Lines[0].UnitPrice = null;
        group.Lines[0].IsPricePending = true;
        group.Lines[0].VatPercent = null;
        quote.Groups.Add(group);

        var issues = QuoteValidation.Validate(quote, requireVat: true);

        Assert.DoesNotContain(issues, i => i.Message.Contains("btw"));
    }
}
