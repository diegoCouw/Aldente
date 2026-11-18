import { Injectable, computed, inject, signal } from '@angular/core';
import {
  BrandCatalog,
  DEFAULT_BRAND_CATALOG,
  DEFAULT_GROUP_CATALOG,
  Quote,
  SAMPLE_QUOTE,
  buildQuoteNumber,
  emptyQuote,
  migrateQuote,
  newGroup,
  newLine,
} from '../models/quote';
import { QuoteRepository, SavedQuote } from './quote-repository';

const DRAFT_KEY = 'aldente.draft';
const CATALOG_KEY = 'aldente.groups';
const BRANDS_KEY = 'aldente.brands';

function read<T>(key: string): T | null {
  try {
    const raw = localStorage.getItem(key);
    return raw ? (JSON.parse(raw) as T) : null;
  } catch {
    return null;
  }
}

function write(key: string, value: unknown): void {
  try {
    localStorage.setItem(key, JSON.stringify(value));
  } catch {
    /* opslag niet beschikbaar (privé-modus, vol, ...): de app werkt gewoon verder */
  }
}

/**
 * Houdt de offerte bij die nu bewerkt wordt (concept), de opgeslagen offertes en de lijsten met groepen en merken.
 * De offerte is een gewoon (muteerbaar) object zodat het formulier er rechtstreeks aan kan binden;
 * `rev` verhoogt telkens er iets wijzigt zodat de preview opnieuw pagineert.
 */
@Injectable({ providedIn: 'root' })
export class QuoteStore {
  private readonly repo = inject(QuoteRepository);

  readonly quote = signal<Quote>(this.loadDraft());
  readonly rev = signal(0);
  readonly groupCatalog = signal<string[]>(read<string[]>(CATALOG_KEY) ?? [...DEFAULT_GROUP_CATALOG]);
  /** Merk -> meubels die er al voor gebruikt zijn (voor de dropdowns bij een regel). */
  readonly brandCatalog = signal<BrandCatalog>(read<BrandCatalog>(BRANDS_KEY) ?? structuredClone(DEFAULT_BRAND_CATALOG));

  /** Toestand van de offerte zoals ze laatst opgeslagen (of geopend) is, om niet-opgeslagen wijzigingen te herkennen. */
  private readonly baseline = signal(this.initialBaseline());
  readonly dirty = computed(() => {
    this.rev();
    return JSON.stringify(this.quote()) !== this.baseline();
  });
  /** Melding na opslaan, bv. "Opgeslagen om 14:32". */
  readonly notice = signal('');
  private noticeTimer?: ReturnType<typeof setTimeout>;

  private loadDraft(): Quote {
    const draft = read<Quote>(DRAFT_KEY);
    return draft ? migrateQuote(draft) : emptyQuote();
  }

  private initialBaseline(): string {
    const id = this.quote().id;
    const saved = id ? this.repo.items().find((r) => r.id === id) : undefined;
    return JSON.stringify(saved ? migrateQuote(structuredClone(saved.quote)) : emptyQuote());
  }

  /** Aanroepen na elke wijziging aan de offerte. */
  touch(): void {
    const q = this.quote();
    q.number = q.customerName.trim() ? buildQuoteNumber(q.date, q.customerName) : '';
    this.rev.update((n) => n + 1);
    write(DRAFT_KEY, q);
    // Een wijziging maakt de melding "Opgeslagen om ..." achterhaald.
    if (this.notice()) this.say('');
  }

  // ---- offertes opslaan, openen, dupliceren ----
  /** Bewaart de offerte in "Mijn offertes". */
  async save(): Promise<boolean> {
    const q = this.quote();
    if (!q.customerName.trim()) {
      this.say('Vul eerst de naam van de klant in: die is nodig voor het offertenummer.');
      return false;
    }
    try {
      this.touch();
      const rec = await this.repo.save(q);
      q.id = rec.id;
      write(DRAFT_KEY, q);
      this.baseline.set(JSON.stringify(q));
      const time = new Date(rec.savedAt).toLocaleTimeString('nl-BE', { hour: '2-digit', minute: '2-digit' });
      this.say(`Opgeslagen om ${time}`);
      return true;
    } catch (e) {
      this.say((e as Error).message);
      return false;
    }
  }

  /** Opent een opgeslagen offerte (de huidige offerte wordt vervangen). */
  openSaved(rec: SavedQuote): void {
    const q = migrateQuote(structuredClone(rec.quote));
    q.id = rec.id;
    this.quote.set(q);
    this.touch();
    this.baseline.set(JSON.stringify(q));
    this.say('');
  }

  /** Maakt van een opgeslagen offerte een nieuwe, met de datum van vandaag, en opent die. */
  async duplicate(rec: SavedQuote): Promise<void> {
    const copy = migrateQuote(structuredClone(rec.quote));
    delete copy.id;
    copy.date = emptyQuote().date;
    this.quote.set(copy);
    await this.save();
  }

  async deleteSaved(rec: SavedQuote): Promise<void> {
    await this.repo.remove(rec.id);
    const q = this.quote();
    if (q.id === rec.id) {
      // De offerte op het scherm bestaat niet meer in de lijst: ze is nu een niet-opgeslagen concept.
      delete q.id;
      this.touch();
    }
  }

  newQuote(): void {
    this.quote.set(emptyQuote());
    this.touch();
    this.baseline.set(JSON.stringify(this.quote()));
    this.say('');
  }

  loadSample(): void {
    const q = structuredClone(SAMPLE_QUOTE);
    this.quote.set(q);
    this.touch();
    this.baseline.set(JSON.stringify(emptyQuote()));
  }

  private say(message: string): void {
    clearTimeout(this.noticeTimer);
    this.notice.set(message);
    if (message) this.noticeTimer = setTimeout(() => this.notice.set(''), 6000);
  }

  // ---- merken en meubels ----
  /** Onthoudt nieuwe merken en meubels van de offerte (aanroepen als een invoerveld verlaten wordt). */
  learnBrands(): void {
    const catalog = structuredClone(this.brandCatalog());
    let changed = false;
    for (const line of this.quote().groups.flatMap((g) => g.lines)) {
      const brand = line.brand?.trim();
      if (!brand) continue;
      const key = Object.keys(catalog).find((b) => b.toLowerCase() === brand.toLowerCase()) ?? brand;
      const items = (catalog[key] ??= []);
      const item = line.description?.trim();
      if (!(key in this.brandCatalog())) changed = true;
      if (item && !items.some((i) => i.toLowerCase() === item.toLowerCase())) {
        items.push(item);
        changed = true;
      }
    }
    if (changed) this.setBrands(catalog);
  }

  addBrand(name: string): void {
    const n = name.trim();
    if (!n || Object.keys(this.brandCatalog()).some((b) => b.toLowerCase() === n.toLowerCase())) return;
    this.setBrands({ ...this.brandCatalog(), [n]: [] });
  }

  addBrandItem(brand: string, item: string): void {
    const n = item.trim();
    const current = this.brandCatalog()[brand] ?? [];
    if (!n || current.some((i) => i.toLowerCase() === n.toLowerCase())) return;
    this.setBrands({ ...this.brandCatalog(), [brand]: [...current, n] });
  }

  removeBrand(brand: string): void {
    const catalog = structuredClone(this.brandCatalog());
    delete catalog[brand];
    this.setBrands(catalog);
  }

  removeBrandItem(brand: string, item: string): void {
    const catalog = structuredClone(this.brandCatalog());
    catalog[brand] = (catalog[brand] ?? []).filter((i) => i !== item);
    this.setBrands(catalog);
  }

  resetBrandCatalog(): void {
    this.setBrands(structuredClone(DEFAULT_BRAND_CATALOG));
  }

  /** Voegt merken uit een back-upbestand samen met de bestaande lijst. */
  mergeBrands(other: BrandCatalog): void {
    const catalog = structuredClone(this.brandCatalog());
    for (const [brand, items] of Object.entries(other)) {
      const set = new Set([...(catalog[brand] ?? []), ...items]);
      catalog[brand] = [...set];
    }
    this.setBrands(catalog);
  }

  private setBrands(catalog: BrandCatalog): void {
    this.brandCatalog.set(catalog);
    write(BRANDS_KEY, catalog);
  }

  // ---- groepen op de offerte ----
  addGroup(name: string): void {
    this.quote().groups.push(newGroup(name));
    this.touch();
  }

  removeGroup(i: number): void {
    this.quote().groups.splice(i, 1);
    this.touch();
  }

  moveGroup(i: number, delta: -1 | 1): void {
    this.move(this.quote().groups, i, delta);
  }

  // ---- regels ----
  addLine(gi: number): void {
    this.quote().groups[gi].lines.push(newLine());
    this.touch();
  }

  removeLine(gi: number, li: number): void {
    this.quote().groups[gi].lines.splice(li, 1);
    this.touch();
  }

  moveLine(gi: number, li: number, delta: -1 | 1): void {
    this.move(this.quote().groups[gi].lines, li, delta);
  }

  // ---- extra regels (korting, levering, ...) ----
  addExtraLine(): void {
    this.quote().extraLines.push({ label: '', amount: 0 });
    this.touch();
  }

  removeExtraLine(i: number): void {
    this.quote().extraLines.splice(i, 1);
    this.touch();
  }

  // ---- lijst met beschikbare groepen (dropdown) ----
  addCatalogGroup(name: string): void {
    const n = name.trim();
    if (!n || this.groupCatalog().some((g) => g.toLowerCase() === n.toLowerCase())) return;
    this.setCatalog([...this.groupCatalog(), n]);
  }

  removeCatalogGroup(name: string): void {
    this.setCatalog(this.groupCatalog().filter((g) => g !== name));
  }

  resetGroupCatalog(): void {
    this.setCatalog([...DEFAULT_GROUP_CATALOG]);
  }

  /** Voegt groepen uit een back-upbestand samen met de bestaande lijst. */
  mergeGroupCatalog(other: string[]): void {
    const known = new Set(this.groupCatalog().map((g) => g.toLowerCase()));
    this.setCatalog([...this.groupCatalog(), ...other.filter((g) => !known.has(g.toLowerCase()))]);
  }

  private setCatalog(list: string[]): void {
    this.groupCatalog.set(list);
    write(CATALOG_KEY, list);
  }

  private move<T>(arr: T[], i: number, delta: -1 | 1): void {
    const j = i + delta;
    if (j < 0 || j >= arr.length) return;
    [arr[i], arr[j]] = [arr[j], arr[i]];
    this.touch();
  }
}
