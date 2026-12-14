namespace Aldente.Web.Models;

/// Overgezet uit App/src/app/models/conditions.ts (algemene voorwaarden, nagelezen en goedgekeurd door Diego).
public static class Conditions
{
    public static readonly IReadOnlyList<ConditionBlock> Blocks =
    [
        new() { Kind = ConditionBlockKind.Title, Text = "ALGEMENE VOORWAARDEN: BESTELBON & FACTUUR" },
        new() { Kind = ConditionBlockKind.P, Text = "Hiernavolgende voorwaarden worden geacht te zijn overeengekomen tussen de verkoper en de koper." },

        new() { Kind = ConditionBlockKind.Article, Text = "Artikel 1: Begrip goederen" },
        new() { Kind = ConditionBlockKind.P, Text = "Onder de begrippen goederen wordt hierna verstaan alle producten die tot het normaal assortiment van de verkoper behoren." },

        new() { Kind = ConditionBlockKind.Article, Text = "Artikel 2: Bestellingen" },
        new() { Kind = ConditionBlockKind.P, Num = "2.1.", Text = "De koper plaatst de bestelling. Enkel de door de verkoper ondertekende orderbevestiging verbindt de verkoper." },
        new() { Kind = ConditionBlockKind.P, Text = "De uitvoering van de overeenkomst zal gebeuren conform de algemene bestel- en verkoopsvoorwaarden. Door het feit van de bestelling door de klant, gaat deze akkoord met deze voorwaarden. Dit met uitsluiting van de eigen voorwaarden van de klant (koper), zelfs al worden deze naderhand meegedeeld." },
        new() { Kind = ConditionBlockKind.P, Text = "De overeenkomst komt, zoals voorzegd, slechts tot stand na de schriftelijke bevestiging door de verkoper. Een begin van uitvoering geldt als bevestiging, tenzij deze onder voorbehoud is geschied." },
        new() { Kind = ConditionBlockKind.P, Num = "2.2.", Text = "De persoon of firma die de bestelling plaatst, wordt beschouwd als de opdrachtgever - klant en staat borg voor de betaling van de factuur, zelfs wanneer deze laatste aan een derde dient worden opgesteld en toegezonden." },
        new() { Kind = ConditionBlockKind.P, Num = "2.3.", Text = "Elke annulering is slechts geldig na schriftelijke aanvaarding door de verkoper. Zonder schriftelijke aanvaarding dient de verkoopovereenkomst te worden uitgevoerd." },
        new() { Kind = ConditionBlockKind.P, Text = "Ingeval van een aanvaarde annulering, is de klant een forfaitaire vergoeding van 30 procent verschuldigd, berekend op de prijs van de totale bestelling. Deze vergoeding dekt de vaste en variabele kosten die met een annulatie gepaard gaan." },
        new() { Kind = ConditionBlockKind.P, Num = "2.4.", Text = "Wijzigingen en/of aanpassingen in de eerder geplaatste en bevestigde bestellingen, hetzij voor de levering, hetzij na de levering, dienen eenzelfde procédé te doorlopen, in die zin dat ook deze aanpassingen / wijzigingen dienen bevestigd door de verkoper. Pas na de bevestiging is de verkoper gebonden. Dit geldt eveneens voor nabestellingen." },

        new() { Kind = ConditionBlockKind.Article, Text = "Artikel 3: omschrijving van de te leveren goederen" },
        new() { Kind = ConditionBlockKind.P, Text = "De goederen worden zoals bepaald in de bestelbon of op de voorzijde van de factuur geleverd." },

        new() { Kind = ConditionBlockKind.Article, Text = "Artikel 4: de prijs" },
        new() { Kind = ConditionBlockKind.P, Num = "4.1.", Text = "De prijs is deze zoals op het bestek en / of factuur vermeld, tenzij de verkoper zicht genoodzaakt ziet deze aan te passen aan de evolutie van den vaste en/of variabele kosten ten gevolge van wijzigingen in de structuur van (grondstoffen, lonen, energie,...) De eventuele prijsherziening zal geschieden overeenkomstig de wettelijk toegelaten normen." },
        new() { Kind = ConditionBlockKind.P, Text = "In dit geval geldt de nieuwe prijs zoals vermeld op de voorzijde van de factuur." },
        new() { Kind = ConditionBlockKind.P, Num = "4.2.", Text = "De prijs is excl. BTW (tenzij anders vermeld)" },
        new() { Kind = ConditionBlockKind.P, Num = "4.3.", Text = "De prijs geldt excl. levering, vervoer en verzekeringskosten (tenzij anders vermeld)" },

        new() { Kind = ConditionBlockKind.Article, Text = "Artikel 5: De leveringstermijnen" },
        new() { Kind = ConditionBlockKind.P, Num = "5.1.", Text = "De goederen worden geleverd binnen de termijn zoals op de bestelbon vermeld, rekening gehouden met de gebruikelijke tolerantie eigen aan de aard van de industrie of de handel." },
        new() { Kind = ConditionBlockKind.P, Text = "Indien de koper de goederen moet afhalen en hij hierbij in gebreke is, kan een bewaarloon worden aangerekend. Inmiddels draagt de koper het risico." },
        new() { Kind = ConditionBlockKind.P, Num = "5.2.", Text = "De exact vermelde leveringstermijnen of data worden echter enkel bij wijze van inlichting verstrekt. De termijn houdt geen resultaatverbintenis in voor de verkoper en is derhalve niet strikt bindend, tenzij dit uitdrukkelijk tussen partijen zou zijn overeengekomen en zo uitdrukkelijk vermeld zou zijn op de voorkant van deze bestelbon. Vertraging in de uitvoering kan nooit aanleiding zijn tot boete, schadevergoeding of ontbinding van de overeenkomst ten nadele van de verkoper." },
        new() { Kind = ConditionBlockKind.P, Text = "Elke ‘fait du prince’ of geval van overmacht ontslaat de verkoper van elke aansprakelijkheid inclusief de te late levering door de leverancier van de verkoper." },
        new() { Kind = ConditionBlockKind.P, Text = "Indien echter de vertraging te wijten is aan een fout in hoofde van de verkoper, dan geldt boven vermeld voorbehoud niet." },
        new() { Kind = ConditionBlockKind.P, Num = "5.3.", Text = "De goederen reizen steeds voor risico van de koper." },

        new() { Kind = ConditionBlockKind.Article, Text = "Artikel 6: Controle" },
        new() { Kind = ConditionBlockKind.P, Num = "6.1.", Text = "De koper hoort de goederen onmiddelijk in ontvangst te nemen en na te zien. Geen klachten worden meer in overweging genomen na acht dagen na de levering of na behandeling ervan." },
        new() { Kind = ConditionBlockKind.P, Num = "6.2.", Text = "Verborgen gebreken kunnen slechts tot vergoeding aanleiding geven, indien zij met bekwame spoed zijn opgespoord en binnen de acht dagen worden ingediend en de goederen inmiddels niet in behandeling werden genomen." },

        new() { Kind = ConditionBlockKind.Article, Text = "Artikel 7: Eigendomsoverdracht" },
        new() { Kind = ConditionBlockKind.P, Num = "7.1.", Text = "De geleverde goederen blijven eigendom van de verkoper tot volledige betaling van hoofdsom, kosten en intresten." },
        new() { Kind = ConditionBlockKind.P, Num = "7.2.", Text = "De levering geschiedt op risico van de koper, die zich tegen mogelijke schadegevallen hoort te verzekeren." },
        new() { Kind = ConditionBlockKind.P, Num = "7.3.", Text = "De koper zal de verkoper verwittigen indien de goederen geplaatst worden in een ruimte die door de koper wordt gehuurd en desgevallend de identiteit en de woonplaats van de verhuurder bekendmaken." },

        new() { Kind = ConditionBlockKind.Article, Text = "Artikel 8: De betalingsmodaliteiten" },
        new() { Kind = ConditionBlockKind.P, Num = "8.1.", Text = "De prijs is behoudens strijdige vermelding op de factuur contant betaalbaar bij ontvangst van de goederen, onverminderd het recht van de verkoper om bij order- of bestelbevestiging een voorschot te vragen. Bij gebreke aan andersluidende vermelding worden de goederen geleverd op de zetel van de verkoper en dient de prijs dan ook daar betaald." },
        new() { Kind = ConditionBlockKind.P, Text = "Ook indien werd overeengekomen dat de goederen worden geleverd ter plaatse, blijft de prijs geacht contant betaalbaar te zijn te Dilbeek op de zetel van de verkoper." },
        new() { Kind = ConditionBlockKind.P, Num = "8.2.", Text = "Ingeval een bestelling in meerdere keren wordt geleverd, om welke reden dan ook, dient bij elke levering minstens de prijs van de alsdan geleverde goederen onmiddellijk betaald. De koper kan m.a.w. in dat geval niet beslissen van slechts tot betaling over te gaan zodra de bestelling geheel wordt geleverd." },
        new() { Kind = ConditionBlockKind.P, Num = "8.3.", Text = "Ingeval van niet betaling of laattijdige betaling zal de prijs worden verhoogd met een vergoeding van 10 procent, wat overeenkomt met de hinder die de verkoper aldus ondergaat, en met de in dit verband gemaakte administratiekosten. Daarenboven is een intrest verschuldigd die 12 procent per jaar bedraagt. Deze verhogingen zijn verschuldigd zonder dat daartoe enige aanmaning wordt vereist. De nalatigheidsintresten worden ter begonnen maand gerekend." },
        new() { Kind = ConditionBlockKind.P, Num = "8.4.", Text = "De niet betaling op de vervaldag van een enkele factuur, maakt het verschuldigd saldo van al de andere, zelfs niet vervallen facturen rechtswege onmiddellijk opeisbaar." },
        new() { Kind = ConditionBlockKind.P, Num = "8.5.", Text = "Evenzo zijn bij gehele of gedeeltelijke niet-tijdige betaling de vergoeding en intresten zoals vermeld onder 8.3. verschuldigd." },
        new() { Kind = ConditionBlockKind.P, Num = "8.6.", Text = "Alle innings-, aanmanings- en vervolgingskosten vallen ten laste van de klant, onverminderd hetgeen bepaald is in art. 8.3." },
        new() { Kind = ConditionBlockKind.P, Num = "8.7.", Text = "Het trekken en/of aanvaarden van wissels of andere verhandelbare documenten, houdt geen schuldvernieuwing in en vormt geen afwijking van de verkoopsvoorwaarden." },
        new() { Kind = ConditionBlockKind.P, Num = "8.8.", Text = "Onverminderd hetgeen bepaald is in artikel 6.1 moet ingeval van betwisting van de factuur geprotesteerd worden binnen de acht dagen na ontvangst." },

        new() { Kind = ConditionBlockKind.Article, Text = "Artikel 9: Waarborgen" },
        new() { Kind = ConditionBlockKind.P, Text = "Indien het vertrouwen van de verkoper in de kredietwaardigheid van de koper geschokt wordt door daden van gerechtelijke uitvoering tegen de koper en/of aanwijsbare andere gebeurtenissen die het vertrouwen in de goede uitvoering van de door de koper aangegane verbintenissen in vraag stellen en/of onmogelijk maken, behoudt de verkoper zich het recht voor van de koper geschikte waarborgen te eisen. Indien de koper weigert hierop in te gaan, behoudt de verkoper zich het recht voor de gehele bestelling of een gedeelte van de annulering, zelfs indien de goederen reeds geheel of gedeeltelijk werden verzonden. In voorkomend geval zal bij wijze van schadevergoeding het bedrag verschuldigd zijn waarvan sprake in artikel 8.2 en zijn ook de eventuele kosten cfr. art 8.5 ten laste van de koper." },
    ];
}
