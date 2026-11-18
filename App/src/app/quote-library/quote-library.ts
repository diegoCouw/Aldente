import { Component, ElementRef, computed, inject, signal, viewChild } from '@angular/core';
import { BrandCatalog, computeTotals } from '../models/quote';
import { downloadBlob } from '../services/pdf-export';
import { QuoteRepository, SavedQuote } from '../services/quote-repository';
import { QuoteStore } from '../services/quote-store';

interface Backup {
  app: 'aldente-offertes';
  version: 1;
  exportedAt: string;
  quotes: SavedQuote[];
  groupCatalog: string[];
  brandCatalog: BrandCatalog;
}

/** Dialoog "Mijn offertes": zoeken, openen, dupliceren, verwijderen en een back-up maken of terugzetten. */
@Component({
  selector: 'app-quote-library',
  templateUrl: './quote-library.html',
  styleUrl: './quote-library.scss',
})
export class QuoteLibrary {
  protected readonly store = inject(QuoteStore);
  protected readonly repo = inject(QuoteRepository);

  private readonly dialog = viewChild.required<ElementRef<HTMLDialogElement>>('dlg');
  protected readonly query = signal('');
  protected readonly message = signal('');

  protected readonly filtered = computed(() => {
    const terms = this.query().toLowerCase().split(/\s+/).filter(Boolean);
    return this.repo.items().filter((r) => {
      const q = r.quote;
      const hay = [q.number, q.customerName, q.city, q.postalCode, q.street, q.subject, q.phone, q.email]
        .join(' ')
        .toLowerCase();
      return terms.every((t) => hay.includes(t));
    });
  });

  open(): void {
    this.message.set('');
    this.dialog().nativeElement.showModal();
  }

  protected close(): void {
    this.dialog().nativeElement.close();
  }

  protected net(r: SavedQuote): number {
    return computeTotals(r.quote).netExclVat;
  }

  protected money(n: number): string {
    return `${n < 0 ? '- ' : ''}€ ${Math.abs(n).toLocaleString('nl-BE', { maximumFractionDigits: 2 })}`;
  }

  protected date(iso: string): string {
    const d = new Date(iso + 'T00:00:00');
    return isNaN(d.getTime()) ? '' : d.toLocaleDateString('nl-BE', { day: 'numeric', month: 'short', year: 'numeric' });
  }

  protected savedAt(iso: string): string {
    return new Date(iso).toLocaleString('nl-BE', { day: 'numeric', month: 'short', hour: '2-digit', minute: '2-digit' });
  }

  private confirmLeave(): boolean {
    return !this.store.dirty() || confirm('De offerte op het scherm heeft niet-opgeslagen wijzigingen. Die gaan verloren. Doorgaan?');
  }

  protected openQuote(r: SavedQuote): void {
    if (!this.confirmLeave()) return;
    this.store.openSaved(r);
    this.close();
  }

  protected async duplicate(r: SavedQuote): Promise<void> {
    if (!this.confirmLeave()) return;
    await this.store.duplicate(r);
    this.close();
  }

  protected async remove(r: SavedQuote): Promise<void> {
    const name = r.quote.customerName || 'zonder naam';
    if (confirm(`Ben je zeker dat je de offerte van "${name}" (${r.quote.number || 'zonder nummer'}) definitief wilt verwijderen?`)) {
      await this.store.deleteSaved(r);
    }
  }

  // ---- back-up: nodig om offertes van het ene toestel naar het andere te brengen ----
  protected exportAll(): void {
    const backup: Backup = {
      app: 'aldente-offertes',
      version: 1,
      exportedAt: new Date().toISOString(),
      quotes: this.repo.items(),
      groupCatalog: this.store.groupCatalog(),
      brandCatalog: this.store.brandCatalog(),
    };
    const day = new Date().toISOString().slice(0, 10).replaceAll('-', '');
    downloadBlob(new Blob([JSON.stringify(backup, null, 2)], { type: 'application/json' }), `aldente-offertes-${day}.json`);
    this.message.set(`${backup.quotes.length} offertes geëxporteerd.`);
  }

  protected async importFile(input: HTMLInputElement): Promise<void> {
    const file = input.files?.[0];
    input.value = '';
    if (!file) return;
    try {
      const data = JSON.parse(await file.text()) as Partial<Backup>;
      if (data.app !== 'aldente-offertes' || !Array.isArray(data.quotes)) {
        throw new Error('Dit is geen back-upbestand van Aldente Offertes.');
      }
      const { added, updated } = await this.repo.merge(data.quotes);
      if (data.groupCatalog) this.store.mergeGroupCatalog(data.groupCatalog);
      if (data.brandCatalog) this.store.mergeBrands(data.brandCatalog);
      this.message.set(`Back-up ingelezen: ${added} nieuwe offertes, ${updated} bijgewerkt.`);
    } catch (e) {
      this.message.set((e as Error).message || 'Het bestand kon niet gelezen worden.');
    }
  }
}
