using Aldente.Web.Models;

namespace Aldente.Web.Tests;

public class QuotePreviewPaginationTests
{
    [Fact]
    public void BuildBlocks_zet_kop_dan_elke_regel_dan_totalen_met_correcte_first_last()
    {
        var groupA = QuoteFactory.NewGroup("Tafel"); // start al met 1 standaardregel
        groupA.Lines.Add(QuoteFactory.NewLine());
        var groupB = QuoteFactory.NewGroup("Stoel"); // start al met 1 standaardregel

        var quote = QuoteFactory.EmptyQuote();
        quote.Groups.Add(groupA);
        quote.Groups.Add(groupB);

        var blocks = QuotePreviewPagination.BuildBlocks(quote);

        Assert.Equal(6, blocks.Count); // kop + 2 regels groepA + 1 regel groepB + "groep toevoegen" + totalen
        Assert.Equal(PreviewBlockKind.Head, blocks[0].Kind);

        Assert.Equal(PreviewBlockKind.Line, blocks[1].Kind);
        Assert.Same(groupA, blocks[1].Group);
        Assert.True(blocks[1].First);
        Assert.False(blocks[1].Last);

        Assert.Equal(PreviewBlockKind.Line, blocks[2].Kind);
        Assert.Same(groupA, blocks[2].Group);
        Assert.False(blocks[2].First);
        Assert.True(blocks[2].Last);

        Assert.Equal(PreviewBlockKind.Line, blocks[3].Kind);
        Assert.Same(groupB, blocks[3].Group);
        Assert.True(blocks[3].First);
        Assert.True(blocks[3].Last);

        Assert.Equal(PreviewBlockKind.AddGroup, blocks[4].Kind);
        Assert.Equal(PreviewBlockKind.Totals, blocks[5].Kind);
    }

    [Fact]
    public void Paginate_alles_op_een_blad_als_het_past()
    {
        var blocks = new List<PreviewBlock>
        {
            new(PreviewBlockKind.Head),
            new(PreviewBlockKind.Totals),
        };
        var heights = new double[] { 50, 30 };

        var pages = QuotePreviewPagination.Paginate(blocks, heights, available: 100);

        var page = Assert.Single(pages);
        Assert.Equal([0, 1], page);
    }

    [Fact]
    public void Paginate_met_available_nul_mag_blokken_nog_samenvoegen_i_p_v_elk_apart_blad()
    {
        // available=0 (of minder) betekent dat het blad nog niet gemeten kon worden - zonder ondergrens zou elk
        // blok hier als "langer dan een volledig blad" gelden en dus altijd een eigen blad krijgen, voor een
        // offerte met veel regels dus tientallen lege bladen (bevinding uit de "Laag"-lijst van de audit van
        // 2026-12-18). Met de hoogste gemeten hoogte als ondergrens kunnen kleinere blokken nog samen op een
        // blad: hier past blok 2 nog net bij blok 1, enkel blok 0 (de hoogste) staat alleen.
        var blocks = new List<PreviewBlock>
        {
            new(PreviewBlockKind.Head),
            new(PreviewBlockKind.Totals),
            new(PreviewBlockKind.AddGroup),
        };
        var heights = new double[] { 5, 3, 2 };

        var pages = QuotePreviewPagination.Paginate(blocks, heights, available: 0);

        Assert.Equal(2, pages.Count);
        Assert.Equal([0], pages[0]);
        Assert.Equal([1, 2], pages[1]);
    }

    [Fact]
    public void Paginate_groep_die_niet_meer_past_gaat_volledig_naar_volgend_blad()
    {
        var group = QuoteFactory.NewGroup("Tafel");
        var blocks = new List<PreviewBlock>
        {
            new(PreviewBlockKind.Head),
            new(PreviewBlockKind.Line) { Group = group, First = true, Last = false },
            new(PreviewBlockKind.Line) { Group = group, First = false, Last = true },
        };
        // Kop = 60, de groep (2 regels samen) = 50: samen 110 > 100 beschikbaar, maar de groep alleen (50) past
        // wel op een leeg blad -> moet in zijn geheel naar blad 2 verhuizen, niet gesplitst worden.
        var heights = new double[] { 60, 25, 25 };

        var pages = QuotePreviewPagination.Paginate(blocks, heights, available: 100);

        Assert.Equal(2, pages.Count);
        Assert.Equal([0], pages[0]);
        Assert.Equal([1, 2], pages[1]);
    }

    [Fact]
    public void Paginate_groep_langer_dan_een_volledig_blad_splitst_over_meerdere_bladen()
    {
        var group = QuoteFactory.NewGroup("Grote groep");
        var blocks = new List<PreviewBlock>
        {
            new(PreviewBlockKind.Head),
            new(PreviewBlockKind.Line) { Group = group, First = true, Last = false },
            new(PreviewBlockKind.Line) { Group = group, First = false, Last = false },
            new(PreviewBlockKind.Line) { Group = group, First = false, Last = true },
            new(PreviewBlockKind.Totals),
        };
        // De groep (3 regels van elk 40 = 120) is zelf langer dan een blad (available=100): moet dus bovenaan
        // een nieuw blad beginnen en per regel verderlopen over zoveel bladen als nodig.
        var heights = new double[] { 20, 40, 40, 40, 10 };

        var pages = QuotePreviewPagination.Paginate(blocks, heights, available: 100);

        Assert.Equal(3, pages.Count);
        Assert.Equal([0], pages[0]); // kop alleen (de groep paste er niet meer bij en is in zijn geheel te lang)
        Assert.Equal([1, 2], pages[1]); // eerste 2 regels van de groep (80 <= 100)
        Assert.Equal([3, 4], pages[2]); // laatste regel + totalen
    }

    [Fact]
    public void Paginate_totalen_die_niet_meer_passen_komen_op_een_eigen_blad()
    {
        var blocks = new List<PreviewBlock>
        {
            new(PreviewBlockKind.Head),
            new(PreviewBlockKind.Totals),
        };
        var heights = new double[] { 90, 20 };

        var pages = QuotePreviewPagination.Paginate(blocks, heights, available: 100);

        Assert.Equal(2, pages.Count);
        Assert.Equal([0], pages[0]);
        Assert.Equal([1], pages[1]);
    }

    [Fact]
    public void Paginate_opeenvolgende_regels_van_verschillende_groepen_blijven_aparte_eenheden()
    {
        var groupA = QuoteFactory.NewGroup("A");
        var groupB = QuoteFactory.NewGroup("B");
        var blocks = new List<PreviewBlock>
        {
            new(PreviewBlockKind.Line) { Group = groupA, First = true, Last = true },
            new(PreviewBlockKind.Line) { Group = groupB, First = true, Last = true },
        };
        // Groep A alleen past nog net; groep B (apart, want andere groep) niet meer op hetzelfde blad.
        var heights = new double[] { 60, 60 };

        var pages = QuotePreviewPagination.Paginate(blocks, heights, available: 100);

        Assert.Equal(2, pages.Count);
        Assert.Equal([0], pages[0]);
        Assert.Equal([1], pages[1]);
    }

    [Fact]
    public void PagesEqual_vergelijkt_inhoud_niet_enkel_referentie()
    {
        List<List<int>> a = [[0, 1], [2]];
        List<List<int>> b = [[0, 1], [2]];
        List<List<int>> c = [[0], [1, 2]];

        Assert.True(QuotePreviewPagination.PagesEqual(a, b));
        Assert.False(QuotePreviewPagination.PagesEqual(a, c));
    }
}
