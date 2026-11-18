export type DimUnit = 'mm' | 'cm' | 'm';
export const DIM_UNITS: DimUnit[] = ['mm', 'cm', 'm'];
export type DimValues = [number | null, number | null, number | null];

export interface QuoteLine {
  qty: number;
  /** Merk, bv. "Rimadesio" */
  brand?: string;
  /** Meubel/model, bv. "Catifa 46" */
  description: string;
  /** Afmeting (optioneel): tot 3 maten in dezelfde eenheid; lege velden tellen niet mee. */
  dim: DimValues;
  dimUnit: DimUnit;
  /** Afwerking (optioneel), bv. "wit gelakt staal" - verschijnt als "afwerking: ..." */
  finish?: string;
  /** Vrije opmerkingen onder de omschrijving, één per regel */
  details?: string;
  /** Eenheidsprijs excl. btw. null = nog geen prijs. */
  unitPrice: number | null;
  /** Vrije tekst die onder de prijs komt, bv. "in afwachting". */
  priceNote?: string;
}

export interface QuoteGroup {
  name: string;
  lines: QuoteLine[];
}

export interface QuoteExtraLine {
  label: string;
  /** Negatief = korting */
  amount: number;
}

export interface Quote {
  /** Technische sleutel van een opgeslagen offerte (wordt bij het eerste opslaan toegekend). */
  id?: string;
  number: string;
  customerName: string;
  street: string;
  postalCode: string;
  city: string;
  phone?: string;
  /** Enkel voor het mailen van de offerte; komt niet op de offerte zelf. */
  email?: string;
  place: string;
  date: string; // ISO yyyy-mm-dd
  subject: string;
  groups: QuoteGroup[];
  extraLines: QuoteExtraLine[];
  /** Meerregelig, één voorwaarde per regel */
  paymentTerms: string;
  validity: string;
  deliveryTerm: string;
}

export interface QuoteTotals {
  totalExclVat: number;
  netExclVat: number;
}

export const lineTotal = (l: QuoteLine): number => (l.unitPrice ?? 0) * (l.qty ?? 0);

export function computeTotals(q: Quote): QuoteTotals {
  const totalExclVat = q.groups.flatMap((g) => g.lines).reduce((sum, l) => sum + lineTotal(l), 0);
  const netExclVat = totalExclVat + q.extraLines.reduce((s, e) => s + e.amount, 0);
  return { totalExclVat, netExclVat };
}

/** Offertenummer: yyyymmdd_<NaamInCamelCase>, bv. 20240729_KimDannyDeVogel */
export function buildQuoteNumber(isoDate: string, customerName: string): string {
  const name = customerName
    .normalize('NFD')
    .replace(/[̀-ͯ]/g, '')
    .split(/[^A-Za-z0-9]+/)
    .filter(Boolean)
    .map((w) => w[0].toUpperCase() + w.slice(1))
    .join('');
  return `${isoDate.replaceAll('-', '')}_${name}`;
}

/** "12 cm x 7 cm x 8 cm": enkel de ingevulde velden, met een x ertussen. */
export function formatDimensions(l: QuoteLine): string {
  const unit = l.dimUnit ?? 'cm';
  return (l.dim ?? [])
    .filter((v): v is number => v !== null && v !== undefined && !Number.isNaN(Number(v)))
    .map((v) => `${Number(v).toLocaleString('nl-BE', { maximumFractionDigits: 2 })} ${unit}`)
    .join(' x ');
}

/** Telefoonnummer opmaken als "04 87/87 87 27" (tijdens het typen: telkens het deel dat er al is). */
export function formatPhone(raw: string): string {
  const d = raw.replace(/\D/g, '').slice(0, 10);
  const parts = [d.slice(0, 2), d.slice(2, 4), d.slice(4, 6), d.slice(6, 8), d.slice(8, 10)];
  const seps = ['', ' ', '/', ' ', ' '];
  return parts.reduce((out, p, i) => (p ? out + seps[i] + p : out), '');
}

export const newLine = (): QuoteLine => ({
  qty: 1,
  brand: '',
  description: '',
  dim: [null, null, null],
  dimUnit: 'cm',
  finish: '',
  details: '',
  unitPrice: null,
});
export const newGroup = (name: string): QuoteGroup => ({ name, lines: [newLine()] });

const L = (p: Partial<QuoteLine>): QuoteLine => ({ ...newLine(), ...p });

export const SAMPLE_QUOTE: Quote = {
  number: buildQuoteNumber('2024-07-29', 'Kim & Danny De vogel'),
  customerName: 'Kim & Danny De vogel',
  street: 'Eeckelstraat .',
  postalCode: '1755',
  city: 'Gooik',
  phone: '04 87/87 87 27',
  place: 'Dilbeek',
  date: '2024-07-29',
  subject: 'Voorstel, leveren en plaatsen van meubilair bureau:',
  groups: [
    {
      name: 'Tafel',
      lines: [
        L({
          qty: 1,
          brand: 'Zeus',
          description: 'Tavolo',
          dim: [295, 60, 74],
          finish: 'wit gelakt staal',
          unitPrice: 3669,
        }),
        L({ qty: 2, description: 'snoerdoorlaat', unitPrice: 168 }),
        L({ qty: 1, description: 'kabelgoot', unitPrice: null, priceNote: 'in afwachting' }),
      ],
    },
    {
      name: 'Ladeblok',
      lines: [
        L({
          qty: 1,
          brand: 'Rimadesio',
          description: 'glass drawer unit',
          finish: 'Neve Opaco',
          details: 'rolbaar - 3 schuifladen met slot',
          unitPrice: 1781,
        }),
      ],
    },
    {
      name: 'Bureaustoel',
      lines: [
        L({
          qty: 2,
          brand: 'Arper',
          description: 'Catifa 46',
          finish: 'zitting leder - structuur chrome',
          details: 'verstelbaar in hoogte - draaibaar - rolbaar - met armleuning',
          unitPrice: 1470,
        }),
      ],
    },
    {
      name: 'Boekenplank',
      lines: [
        L({
          qty: 5,
          brand: 'Rimadesio',
          dim: [174, 28.5, null],
          finish: 'structuur: Bianco Latte - insert: Litech Piedra',
          unitPrice: 735,
        }),
      ],
    },
    {
      name: 'Mobiele Leeslamp',
      lines: [
        L({
          qty: 1,
          brand: 'Flos',
          description: 'Kelvin EDGE base',
          finish: 'wit poederlak',
          details: 'dimbaar - 2700/3200K verstelbaar',
          unitPrice: 355,
        }),
      ],
    },
    {
      name: 'Kunstwerk: Rayes Vardy',
      lines: [
        L({
          qty: 1,
          description: 'Partitura VII',
          dim: [127, 127, null],
          details: 'mixed technique on canvas - met houten frame\nbuitenmaat',
          unitPrice: 1868,
        }),
      ],
    },
  ],
  extraLines: [
    { label: 'Opmeting, tekening, levering en plaatsing', amount: 0 },
    { label: 'Korting kunstwerk', amount: -1868 },
  ],
  paymentTerms: 'voorschot 30%\nsaldo bij levering',
  validity: 'Deze offerte is 1 week geldig.',
  deliveryTerm: '12 werkweken',
};

const todayIso = (): string => {
  const d = new Date();
  const p = (n: number) => String(n).padStart(2, '0');
  return `${d.getFullYear()}-${p(d.getMonth() + 1)}-${p(d.getDate())}`;
};

export function emptyQuote(): Quote {
  return {
    number: '',
    customerName: '',
    street: '',
    postalCode: '',
    city: '',
    phone: '',
    email: '',
    place: 'Dilbeek',
    date: todayIso(),
    subject: 'Voorstel, leveren en plaatsen van meubilair:',
    groups: [],
    extraLines: [{ label: 'Opmeting, tekening, levering en plaatsing', amount: 0 }],
    paymentTerms: 'voorschot 30%\nsaldo bij levering',
    validity: 'Deze offerte is 1 week geldig.',
    deliveryTerm: '',
  };
}

export const DEFAULT_GROUP_CATALOG = [
  'Tafel',
  'Ladeblok',
  'Bureaustoel',
  'Boekenplank',
  'Mobiele Leeslamp',
  'Kunstwerk',
];

/** Merken met de meubels die er al voor gebruikt zijn (komt later uit de stockdatabank). */
export type BrandCatalog = Record<string, string[]>;

export const DEFAULT_BRAND_CATALOG: BrandCatalog = {
  Zeus: ['Tavolo'],
  Rimadesio: ['glass drawer unit'],
  Arper: ['Catifa 46'],
  'B&B Italia': ['IU5'],
  Flos: ['Kelvin EDGE base'],
};

/** Oudere bewaarde concepten omzetten naar het huidige formaat (adres in losse velden, afmeting in 3 velden). */
export function migrateQuote(raw: Quote & { address?: string }): Quote {
  const q = { ...emptyQuote(), ...raw } as Quote & { address?: string };
  if (q.address !== undefined) {
    if (!raw.street && !raw.postalCode && !raw.city) {
      const [first = '', second = ''] = q.address.split('\n');
      const m = second.trim().match(/^(\d{4})\s+(.*)$/);
      q.street = first.trim();
      q.postalCode = m ? m[1] : '';
      q.city = m ? m[2] : second.trim();
    }
    delete q.address;
  }
  for (const line of q.groups.flatMap((g) => g.lines)) {
    line.dim ??= [null, null, null];
    line.dimUnit ??= 'cm';
  }
  return q;
}
