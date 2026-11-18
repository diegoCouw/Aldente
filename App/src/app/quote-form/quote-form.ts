import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { DIM_UNITS, QuoteGroup, computeTotals, formatPhone, lineTotal } from '../models/quote';
import { QuoteLibrary } from '../quote-library/quote-library';
import { QuoteRepository } from '../services/quote-repository';
import { QuoteStore } from '../services/quote-store';

@Component({
  selector: 'app-quote-form',
  imports: [FormsModule, QuoteLibrary],
  templateUrl: './quote-form.html',
  styleUrl: './quote-form.scss',
})
export class QuoteForm {
  protected readonly store = inject(QuoteStore);
  protected readonly repo = inject(QuoteRepository);
  protected readonly newCatalogName = signal('');
  protected lineTotal = lineTotal;
  protected readonly dimUnits = DIM_UNITS;

  /** Ingeklapte groepen (enkel voor het scherm, wordt niet met de offerte bewaard). */
  private readonly collapsed = signal<ReadonlySet<QuoteGroup>>(new Set());

  protected isCollapsed(g: QuoteGroup): boolean {
    return this.collapsed().has(g);
  }

  protected toggle(g: QuoteGroup): void {
    const next = new Set(this.collapsed());
    if (!next.delete(g)) next.add(g);
    this.collapsed.set(next);
  }

  protected collapseAll(collapse: boolean): void {
    this.collapsed.set(collapse ? new Set(this.store.quote().groups) : new Set());
  }

  protected groupTotal(g: QuoteGroup): number {
    return g.lines.reduce((sum, l) => sum + lineTotal(l), 0);
  }

  protected totals() {
    return computeTotals(this.store.quote());
  }

  protected brandNames(): string[] {
    return Object.keys(this.store.brandCatalog()).sort((a, b) => a.localeCompare(b));
  }

  /** Meubels die al eens voor dit merk gebruikt werden (dropdown bij "Meubel"). */
  protected itemsFor(brand: string | undefined): string[] {
    const key = Object.keys(this.store.brandCatalog()).find((b) => b.toLowerCase() === (brand ?? '').trim().toLowerCase());
    return key ? this.store.brandCatalog()[key] : [];
  }

  protected onPhone(event: Event): void {
    const el = event.target as HTMLInputElement;
    el.value = formatPhone(el.value);
    this.store.quote().phone = el.value;
  }

  protected addGroupFromCatalog(select: HTMLSelectElement): void {
    if (!select.value) return;
    this.store.addGroup(select.value);
    select.value = '';
  }

  protected addCatalogName(): void {
    this.store.addCatalogGroup(this.newCatalogName());
    this.newCatalogName.set('');
  }

  protected removeGroup(gi: number): void {
    const g = this.store.quote().groups[gi];
    if (confirm(`Ben je zeker dat je de groep "${g.name || 'zonder naam'}" met alle regels wilt verwijderen?`)) {
      this.store.removeGroup(gi);
    }
  }

  protected removeLine(gi: number, li: number): void {
    if (confirm('Ben je zeker dat je deze regel wilt verwijderen?')) this.store.removeLine(gi, li);
  }

  protected removeExtraLine(ei: number): void {
    if (confirm('Ben je zeker dat je deze regel wilt verwijderen?')) this.store.removeExtraLine(ei);
  }

  protected removeCatalogGroup(name: string): void {
    if (confirm(`Ben je zeker dat je "${name}" uit de lijst met groepen wilt verwijderen?`)) {
      this.store.removeCatalogGroup(name);
    }
  }

  protected removeBrand(brand: string): void {
    if (confirm(`Ben je zeker dat je het merk "${brand}" met al zijn meubels uit de lijst wilt verwijderen?`)) {
      this.store.removeBrand(brand);
    }
  }

  protected removeBrandItem(brand: string, item: string): void {
    if (confirm(`Ben je zeker dat je "${item}" bij ${brand} uit de lijst wilt verwijderen?`)) {
      this.store.removeBrandItem(brand, item);
    }
  }

  /**
   * Dubbele bevestiging voor het terugzetten van een lijst: eerst een bevestiging met wat er verloren gaat,
   * daarna moet het woord HERSTEL getypt worden. Zo gebeurt dit nooit per ongeluk.
   */
  private confirmReset(what: string, consequence: string): boolean {
    if (!confirm(`${what}\n\n${consequence}\n\nDit kan niet ongedaan gemaakt worden. Doorgaan?`)) return false;
    return (prompt('Typ HERSTEL (in hoofdletters) om te bevestigen:') ?? '').trim() === 'HERSTEL';
  }

  protected resetGroupCatalog(): void {
    const n = this.store.groupCatalog().length;
    if (
      this.confirmReset(
        `De lijst met groepen terugzetten naar de standaardlijst?`,
        `Je huidige lijst (${n} groepen) wordt vervangen door de standaardgroepen. Opgeslagen offertes blijven ongewijzigd.`,
      )
    ) {
      this.store.resetGroupCatalog();
    }
  }

  protected resetBrandCatalog(): void {
    const brands = this.brandNames().length;
    if (
      this.confirmReset(
        `De lijst met merken en meubels terugzetten naar de standaardlijst?`,
        `Je huidige lijst (${brands} merken met hun meubels) wordt vervangen door de standaardmerken. Opgeslagen offertes blijven ongewijzigd.`,
      )
    ) {
      this.store.resetBrandCatalog();
    }
  }

  // ---- merken en meubels toevoegen ----
  protected readonly newBrandName = signal('');
  private readonly newItems = signal<Record<string, string>>({});

  protected newItem(brand: string): string {
    return this.newItems()[brand] ?? '';
  }

  protected setNewItem(brand: string, value: string): void {
    this.newItems.update((m) => ({ ...m, [brand]: value }));
  }

  protected addBrand(): void {
    this.store.addBrand(this.newBrandName());
    this.newBrandName.set('');
  }

  protected addBrandItem(brand: string): void {
    this.store.addBrandItem(brand, this.newItem(brand));
    this.setNewItem(brand, '');
  }

  // Typen in het lijstbeheer is geen wijziging aan de offerte.
  protected onInput(event: Event): void {
    if (!(event.target as HTMLElement).closest('[data-catalog]')) this.store.touch();
  }

  protected onChange(event: Event): void {
    if ((event.target as HTMLElement).closest('[data-catalog]')) return;
    this.store.touch();
    this.store.learnBrands();
  }

  protected save(): void {
    void this.store.save();
  }

  /** Alleen vragen als er wijzigingen verloren zouden gaan. */
  private canLeave(): boolean {
    return !this.store.dirty() || confirm('De offerte heeft niet-opgeslagen wijzigingen. Die gaan verloren. Doorgaan?');
  }

  protected confirmNew(): void {
    if (this.canLeave()) this.store.newQuote();
  }

  protected confirmSample(): void {
    if (this.canLeave()) this.store.loadSample();
  }
}
