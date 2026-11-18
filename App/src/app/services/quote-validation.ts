import { Quote } from '../models/quote';

export interface QuoteIssue {
  /** Waar het probleem zit, bv. "Klant" of "Groep 2 (Ladeblok), regel 1" */
  where: string;
  message: string;
}

const blank = (s: string | null | undefined): boolean => !s || !s.trim();

/**
 * Controleert of de offerte volledig ingevuld is vóór ze afgedrukt, als PDF gemaakt of gemaild wordt.
 * - Klant: naam, adres, telefoon, plaats, datum en onderwerp (e-mail enkel bij mailen).
 * - Groepen: naam (uit de lijst met groepen), en per regel aantal, merk en prijs.
 * - Voorwaarden: betalingsvoorwaarden, geldigheid en leveringstermijn.
 */
export function validateQuote(q: Quote, groupCatalog: string[], opts: { forMail?: boolean } = {}): QuoteIssue[] {
  const issues: QuoteIssue[] = [];
  const add = (where: string, message: string) => issues.push({ where, message });

  // ---- klant ----
  if (blank(q.customerName)) add('Klant', 'naam ontbreekt');
  if (blank(q.street)) add('Klant', 'straat en nummer ontbreken');
  if (blank(q.postalCode)) add('Klant', 'postcode ontbreekt');
  if (blank(q.city)) add('Klant', 'gemeente ontbreekt');
  if (blank(q.phone)) add('Klant', 'telefoonnummer ontbreekt');
  if (opts.forMail) {
    if (blank(q.email)) add('Klant', 'e-mailadres ontbreekt (nodig om te mailen)');
    else if (!/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(q.email!.trim())) add('Klant', 'het e-mailadres is ongeldig');
  }
  if (blank(q.place)) add('Offerte', 'plaats ontbreekt');
  if (blank(q.date)) add('Offerte', 'datum ontbreekt');
  if (blank(q.subject)) add('Offerte', 'het onderwerp (Betreft) ontbreekt');

  // ---- groepen en regels ----
  if (q.groups.length === 0) add('Groepen', 'er is nog geen groep toegevoegd');
  const known = new Set(groupCatalog.map((g) => g.trim().toLowerCase()));
  q.groups.forEach((g, gi) => {
    const label = `Groep ${gi + 1}${g.name.trim() ? ` (${g.name.trim()})` : ''}`;
    if (blank(g.name)) {
      add(label, 'de groepsnaam ontbreekt');
    } else {
      // "Kunstwerk: Rayes Vardy" mag: het deel voor de dubbele punt moet in de lijst staan.
      const base = g.name.split(':')[0].trim().toLowerCase();
      if (!known.has(base)) add(label, `"${g.name.trim()}" staat niet in de lijst met groepen`);
    }
    if (g.lines.length === 0) add(label, 'de groep heeft geen regels');
    g.lines.forEach((l, li) => {
      const where = `${label}, regel ${li + 1}`;
      if (!(Number(l.qty) > 0)) add(where, 'aantal ontbreekt');
      if (blank(l.brand)) add(where, 'merk ontbreekt');
      if (l.unitPrice === null || l.unitPrice === undefined || Number.isNaN(Number(l.unitPrice))) {
        add(where, 'prijs ontbreekt');
      }
    });
  });

  // ---- voorwaarden ----
  if (blank(q.paymentTerms)) add('Voorwaarden', 'betalingsvoorwaarden ontbreken');
  if (blank(q.validity)) add('Voorwaarden', 'geldigheid ontbreekt');
  if (blank(q.deliveryTerm)) add('Voorwaarden', 'leveringstermijn ontbreekt');

  return issues;
}
