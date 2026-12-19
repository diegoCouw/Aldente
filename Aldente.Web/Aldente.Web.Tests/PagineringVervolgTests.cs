using Aldente.Web.Models;

namespace Aldente.Web.Tests;

/// Bevinding M5 van de audit van 2026-12-19: op een blad waar een (te) lange groep verdergaat, staat bovenaan de
/// titel "(vervolg)". Die telde niet mee in de verdeling over de bladen, waardoor zo'n blad overliep.
public class PagineringVervolgTests
{
    private static List<PreviewBlock> LangeGroep(int regels)
    {
        var group = QuoteFactory.NewGroup("Grote groep");
        var blocks = new List<PreviewBlock> { new(PreviewBlockKind.Head) };
        for (var i = 0; i < regels; i++)
        {
            blocks.Add(new PreviewBlock(PreviewBlockKind.Line) { Group = group, First = i == 0, Last = i == regels - 1 });
        }

        return blocks;
    }

    [Fact]
    public void Een_vervolgblad_reserveert_plaats_voor_de_vervolgtitel()
    {
        // Kop 10, 6 regels van 30, blad 100: blad 1 = kop, blad 2 = 3 regels (90). Op blad 3 komt eerst de
        // vervolgtitel (15): dan passen er nog maar 2 regels (15 + 60 = 75), de laatste gaat naar blad 4.
        var blocks = LangeGroep(6);
        var heights = new double[] { 10, 30, 30, 30, 30, 30, 30 };

        var zonder = QuotePreviewPagination.Paginate(blocks, heights, available: 100);
        var met = QuotePreviewPagination.Paginate(blocks, heights, available: 100, vervolgHoogte: 15);

        Assert.Equal([[0], [1, 2, 3], [4, 5, 6]], zonder);
        Assert.Equal([[0], [1, 2, 3], [4, 5], [6]], met);
    }

    [Fact]
    public void Zonder_vervolgblad_verandert_de_vervolghoogte_niets()
    {
        var blocks = LangeGroep(2);
        var heights = new double[] { 10, 30, 30 };

        Assert.Equal(
            QuotePreviewPagination.Paginate(blocks, heights, available: 100),
            QuotePreviewPagination.Paginate(blocks, heights, available: 100, vervolgHoogte: 15));
    }
}
