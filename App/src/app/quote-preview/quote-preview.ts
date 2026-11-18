import { NgTemplateOutlet } from '@angular/common';
import { Component, ElementRef, afterRenderEffect, computed, inject, input, signal, viewChild } from '@angular/core';
import { PrintSettings } from '../services/print-settings';
import { CONDITIONS } from '../models/conditions';
import { Quote, QuoteGroup, QuoteLine, computeTotals, formatDimensions, lineTotal } from '../models/quote';

/**
 * 'blank'      : volledig blanco papier -> logo, voettekst en voorwaarden worden mee afgedrukt.
 * 'preprinted' : voorgedrukt papier -> enkel de offertetekst wordt afgedrukt.
 */
export type PrintMode = 'blank' | 'preprinted';

/** Een ondeelbaar stuk offertetekst; blokken worden over de bladen verdeeld. */
export type Block =
  | { kind: 'head' }
  | { kind: 'line'; group: QuoteGroup; line: QuoteLine; first: boolean; last: boolean }
  | { kind: 'totals' };

function buildBlocks(q: Quote): Block[] {
  const blocks: Block[] = [{ kind: 'head' }];
  for (const group of q.groups) {
    group.lines.forEach((line, i) =>
      blocks.push({ kind: 'line', group, line, first: i === 0, last: i === group.lines.length - 1 }),
    );
  }
  blocks.push({ kind: 'totals' });
  return blocks;
}

@Component({
  selector: 'app-quote-preview',
  imports: [NgTemplateOutlet],
  templateUrl: './quote-preview.html',
  styleUrl: './quote-preview.scss',
  host: {
    '[class.preprinted]': "mode() === 'preprinted'",
    '[class.no-back]': '!showBack()',
    '[style.--body-top]': "settings.data().top + 'mm'",
    '[style.--body-bottom]': "settings.data().bottom + 'mm'",
    '[style.--body-side]': "settings.data().side + 'mm'",
    '[style.--front-x]': "settings.data().frontX + 'mm'",
    '[style.--front-y]': "settings.data().frontY + 'mm'",
    '[style.--back-x]': "settings.data().backX + 'mm'",
    '[style.--back-y]': "settings.data().backY + 'mm'",
  },
})
export class QuotePreview {
  readonly quote = input.required<Quote>();
  /** Verandert telkens de (muteerbare) offerte gewijzigd is. */
  readonly rev = input(0);
  readonly mode = input<PrintMode>('blank');
  /** Achterzijde met de algemene voorwaarden tonen (en afdrukken). */
  readonly showBack = input(true);

  protected readonly settings = inject(PrintSettings);
  protected readonly conditions = CONDITIONS;
  protected readonly blocks = computed(() => {
    this.rev();
    return buildBlocks(this.quote());
  });

  /** Per offertepagina de indexen van de blokken die erop staan. */
  protected readonly pages = signal<number[][]>([[]]);

  private readonly measure = viewChild<ElementRef<HTMLElement>>('measure');
  private readonly fontsReady = signal(false);

  constructor() {
    document.fonts?.ready.then(() => this.fontsReady.set(true));

    afterRenderEffect({
      read: () => {
        this.blocks();
        this.fontsReady();
        this.settings.data(); // marges gewijzigd -> opnieuw pagineren
        const el = this.measure()?.nativeElement;
        if (el) this.paginate(el);
      },
    });
  }

  private paginate(el: HTMLElement): void {
    const available = el.clientHeight;
    const blocks = this.blocks();
    const heights = Array.from(el.children).map((c) => parseFloat(getComputedStyle(c).height) || 0);

    // Eenheden: een groep (al zijn regels samen), de kop, of de totalen.
    const units: { idx: number[]; h: number }[] = [];
    blocks.forEach((blk, i) => {
      const prev = units[units.length - 1];
      const prevBlk = prev && blocks[prev.idx[0]];
      if (blk.kind === 'line' && prevBlk?.kind === 'line' && prevBlk.group === blk.group) {
        prev.idx.push(i);
        prev.h += heights[i] ?? 0;
      } else {
        units.push({ idx: [i], h: heights[i] ?? 0 });
      }
    });

    const pages: number[][] = [[]];
    let used = 0;
    const newPage = () => {
      pages.push([]);
      used = 0;
    };
    const place = (i: number) => {
      pages[pages.length - 1].push(i);
      used += heights[i] ?? 0;
    };

    for (const u of units) {
      const pageHasContent = pages[pages.length - 1].length > 0;
      if (used + u.h <= available) {
        u.idx.forEach(place);
      } else if (u.h <= available) {
        // Past niet meer op dit blad, wel op een leeg blad: de hele groep gaat naar het volgende blad.
        if (pageHasContent) newPage();
        u.idx.forEach(place);
      } else {
        // Groep is langer dan een volledig blad: begint bovenaan een nieuw blad en loopt daarna door.
        if (pageHasContent) newPage();
        for (const i of u.idx) {
          if (used + (heights[i] ?? 0) > available && pages[pages.length - 1].length) newPage();
          place(i);
        }
      }
    }

    const key = (p: number[][]) => p.map((x) => x.join(',')).join('|');
    if (key(pages) !== key(this.pages())) this.pages.set(pages);
  }

  protected totals() {
    return computeTotals(this.quote());
  }

  protected lineTotal = lineTotal;

  protected money(n: number): string {
    const neg = n < 0;
    const s = Math.abs(n).toLocaleString('nl-BE', { minimumFractionDigits: 0, maximumFractionDigits: 2 });
    return `${neg ? '- ' : ''}€ ${s}`;
  }

  protected showUnit(l: QuoteLine): boolean {
    return l.qty > 1 && l.unitPrice !== null;
  }

  protected hasTotal(l: QuoteLine): boolean {
    return l.unitPrice !== null;
  }

  protected dimText = formatDimensions;

  /** "Merk - Model" */
  protected title(l: QuoteLine): string {
    return [l.brand?.trim(), l.description?.trim()].filter(Boolean).join(' - ');
  }

  protected formattedDate(): string {
    const d = new Date(this.quote().date + 'T00:00:00');
    return isNaN(d.getTime())
      ? ''
      : d.toLocaleDateString('nl-BE', { day: 'numeric', month: 'long', year: 'numeric' });
  }
}
