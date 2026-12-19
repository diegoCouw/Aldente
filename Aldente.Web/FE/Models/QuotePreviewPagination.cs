namespace Aldente.Web.Models;

public enum PreviewBlockKind { Head, Line, Totals, AddGroup }

/// Een ondeelbaar stuk offertetekst; blokken worden over de bladen verdeeld.
public sealed class PreviewBlock(PreviewBlockKind kind)
{
    public PreviewBlockKind Kind { get; } = kind;
    public QuoteGroup? Group { get; init; }
    public QuoteLine? Line { get; init; }
    public bool First { get; init; }
    public bool Last { get; init; }
}

/// Zuivere (geen UI/JS-interop) pagineringslogica voor <c>QuotePreview</c>, los van meting/rendering zodat ze met
/// unit tests te controleren is: de offertetekst wordt in blokken opgedeeld (kop, per regel, totalen) en op basis
/// van hun (in de browser gemeten) hoogte over zo veel bladen verdeeld als nodig.
public static class QuotePreviewPagination
{
    public static List<PreviewBlock> BuildBlocks(Quote q)
    {
        var blocks = new List<PreviewBlock> { new(PreviewBlockKind.Head) };
        foreach (var group in q.Groups)
        {
            for (var i = 0; i < group.Lines.Count; i++)
            {
                blocks.Add(new PreviewBlock(PreviewBlockKind.Line)
                {
                    Group = group,
                    Line = group.Lines[i],
                    First = i == 0,
                    Last = i == group.Lines.Count - 1,
                });
            }
        }
        // "+ Groep toevoegen" (roadmap-stap 16): een eigen, klein blok net onder de laatste groep en boven de
        // totalen/extra regels - enkel op het scherm, nooit afgedrukt (zie QuotePreview.razor.css), maar wel
        // mee gepagineerd zodat er altijd plaats voor voorzien is op het blad waar het staat.
        blocks.Add(new PreviewBlock(PreviewBlockKind.AddGroup));
        blocks.Add(new PreviewBlock(PreviewBlockKind.Totals));
        return blocks;
    }

    /// Verdeelt de blokken over bladen: een groep (al zijn regels samen), de kop en de totalen zijn de eenheden
    /// die bij elkaar blijven, tenzij een eenheid langer is dan een volledig blad (<paramref name="available"/>) -
    /// dan begint ze bovenaan een nieuw blad en loopt ze daarna, blok per blok, verder over meerdere bladen door.
    /// Op elk blad waar zo'n groep verdergaat, komt bovenaan de titel "(vervolg)" (zie QuotePreview): daarvoor
    /// wordt <paramref name="vervolgHoogte"/> gereserveerd - voorheen telde die titel niet mee, waardoor het
    /// vervolgblad overliep (bevinding M5 van de audit van 2026-12-19).
    public static List<List<int>> Paginate(IReadOnlyList<PreviewBlock> blocks, IReadOnlyList<double> heights, double available, double vervolgHoogte = 0)
    {
        // Een meting van 0 (of minder) betekent dat het blad nog niet goed gemeten kon worden (bv. nog niet
        // zichtbaar in de DOM): zonder ondergrens zou elk blok hier als "langer dan een volledig blad" gelden en
        // op zijn eigen blad belanden, voor een offerte met veel regels dus tientallen lege bladen (bevinding uit
        // de "Laag"-lijst van de audit van 2026-12-18). Neem in dat geval de hoogste gemeten blokhoogte als
        // ondergrens, zodat op zijn minst elke eenheid die alleen staat nog op één blad past.
        if (available <= 0)
        {
            available = heights.Count > 0 ? heights.Max() : 1;
        }

        double HeightOf(int i) => i < heights.Count ? heights[i] : 0;

        var units = new List<(List<int> Idx, double Height)>();
        for (var i = 0; i < blocks.Count; i++)
        {
            var blk = blocks[i];
            var h = HeightOf(i);
            if (units.Count > 0)
            {
                var prevIdx = units[^1].Idx;
                var prevBlk = blocks[prevIdx[0]];
                if (blk.Kind == PreviewBlockKind.Line && prevBlk.Kind == PreviewBlockKind.Line && prevBlk.Group == blk.Group)
                {
                    prevIdx.Add(i);
                    units[^1] = (prevIdx, units[^1].Height + h);
                    continue;
                }
            }
            units.Add((new List<int> { i }, h));
        }

        var pages = new List<List<int>> { new() };
        double used = 0;
        void NewPage()
        {
            pages.Add(new List<int>());
            used = 0;
        }
        void Place(int i)
        {
            pages[^1].Add(i);
            used += HeightOf(i);
        }

        foreach (var u in units)
        {
            var pageHasContent = pages[^1].Count > 0;
            if (used + u.Height <= available)
            {
                foreach (var i in u.Idx) Place(i);
            }
            else if (u.Height <= available)
            {
                // Past niet meer op dit blad, wel op een leeg blad: de hele groep gaat naar het volgende blad.
                if (pageHasContent) NewPage();
                foreach (var i in u.Idx) Place(i);
            }
            else
            {
                // Groep is langer dan een volledig blad: begint bovenaan een nieuw blad en loopt daarna door.
                if (pageHasContent) NewPage();
                foreach (var i in u.Idx)
                {
                    if (used + HeightOf(i) > available && pages[^1].Count > 0)
                    {
                        NewPage();
                        used = vervolgHoogte;
                    }

                    Place(i);
                }
            }
        }

        return pages;
    }

    public static bool PagesEqual(IReadOnlyList<List<int>> a, IReadOnlyList<List<int>> b)
    {
        if (a.Count != b.Count) return false;
        for (var i = 0; i < a.Count; i++)
        {
            if (!a[i].SequenceEqual(b[i])) return false;
        }
        return true;
    }
}
