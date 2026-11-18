import { Injectable, signal } from '@angular/core';
import { Quote } from '../models/quote';

export interface SavedQuote {
  id: string;
  /** ISO-tijdstip van de laatste keer opslaan */
  savedAt: string;
  quote: Quote;
}

const KEY = 'aldente.quotes';

/**
 * Bewaart de opgeslagen offertes.
 * Nu in de browser van dit toestel; de methodes zijn bewust asynchroon zodat hier later een .NET API
 * (gedeeld tussen pc's en gsm's) achter kan zonder dat de rest van de app verandert.
 */
@Injectable({ providedIn: 'root' })
export class QuoteRepository {
  /** Alle opgeslagen offertes, laatst opgeslagen eerst. */
  readonly items = signal<SavedQuote[]>(this.load());

  async list(): Promise<SavedQuote[]> {
    return this.items();
  }

  /** Bewaart (of overschrijft) een offerte; kent een id toe als die er nog niet is. */
  async save(quote: Quote): Promise<SavedQuote> {
    quote.id ??= crypto.randomUUID();
    const record: SavedQuote = { id: quote.id, savedAt: new Date().toISOString(), quote: structuredClone(quote) };
    this.persist([record, ...this.items().filter((r) => r.id !== record.id)]);
    return record;
  }

  async remove(id: string): Promise<void> {
    this.persist(this.items().filter((r) => r.id !== id));
  }

  /** Voegt offertes uit een back-upbestand samen met de bestaande; bij dezelfde id wint de recentste. */
  async merge(records: SavedQuote[]): Promise<{ added: number; updated: number }> {
    const byId = new Map(this.items().map((r) => [r.id, r]));
    let added = 0;
    let updated = 0;
    for (const r of records) {
      const existing = byId.get(r.id);
      if (!existing) {
        byId.set(r.id, r);
        added++;
      } else if (r.savedAt > existing.savedAt) {
        byId.set(r.id, r);
        updated++;
      }
    }
    this.persist([...byId.values()]);
    return { added, updated };
  }

  private persist(list: SavedQuote[]): void {
    const sorted = [...list].sort((a, b) => b.savedAt.localeCompare(a.savedAt));
    try {
      localStorage.setItem(KEY, JSON.stringify(sorted));
    } catch {
      throw new Error('De offerte kon niet bewaard worden: de opslag van de browser is niet beschikbaar of vol.');
    }
    this.items.set(sorted);
  }

  private load(): SavedQuote[] {
    try {
      const raw = localStorage.getItem(KEY);
      return raw ? (JSON.parse(raw) as SavedQuote[]) : [];
    } catch {
      return [];
    }
  }
}
