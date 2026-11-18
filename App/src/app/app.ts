import { Component, ElementRef, inject, signal, viewChild } from '@angular/core';
import { PrintSettingsDialog } from './print-settings/print-settings';
import { QuoteForm } from './quote-form/quote-form';
import { PrintMode, QuotePreview } from './quote-preview/quote-preview';
import { downloadBlob, sheetsToPdf } from './services/pdf-export';
import { QuoteStore } from './services/quote-store';
import { QuoteIssue, validateQuote } from './services/quote-validation';

const A4_PX = 794; // 210mm bij 96 dpi
const SPREAD_GAP_PX = 12;
/** Vanaf deze breedte van het voorbeeldvak passen voor- en achterzijde samen in beeld (zonder te klein te worden). */
const SPREAD_MIN_WIDTH = 1200;

const sleep = (ms: number) => new Promise<void>((r) => setTimeout(r, ms));

@Component({
  imports: [QuoteForm, QuotePreview, PrintSettingsDialog],
  selector: 'app-root',
  styleUrl: './app.scss',
  templateUrl: './app.html',
  host: { '(document:keydown)': 'onKeydown($event)' },
})
export class App {
  protected readonly store = inject(QuoteStore);
  protected readonly mode = signal<PrintMode>('blank');
  /** Op smalle schermen: tabblad Formulier of Voorbeeld. */
  protected readonly view = signal<'form' | 'preview'>('form');
  /** Achterzijde met de algemene voorwaarden tonen en afdrukken. */
  protected readonly showBack = signal(true);
  protected readonly zoom = signal(this.fitZoom());

  /** Verborgen kopie van de preview waaruit de PDF gemaakt wordt (altijd volledig, zonder zoom). */
  protected readonly exporting = signal(false);
  protected readonly status = signal('');

  private readonly settingsDialog = viewChild.required(PrintSettingsDialog);

  /** Resultaat van de controle vóór afdrukken, PDF of mailen. */
  protected readonly issues = signal<QuoteIssue[]>([]);
  protected readonly checkedAction = signal('');
  private readonly checkDialog = viewChild.required<ElementRef<HTMLDialogElement>>('check');

  /** Controleert of alles ingevuld is. Zo niet: toont wat er ontbreekt en geeft false terug. */
  private checkComplete(action: string, forMail = false): boolean {
    const issues = validateQuote(this.store.quote(), this.store.groupCatalog(), { forMail });
    if (issues.length === 0) return true;
    this.issues.set(issues);
    this.checkedAction.set(action);
    this.view.set('form');
    this.checkDialog().nativeElement.showModal();
    return false;
  }

  protected closeCheck(): void {
    this.checkDialog().nativeElement.close();
  }
  private statusTimer?: ReturnType<typeof setTimeout>;

  /** Ctrl+S bewaart de offerte in plaats van de pagina op te slaan. */
  protected onKeydown(event: KeyboardEvent): void {
    if ((event.ctrlKey || event.metaKey) && event.key.toLowerCase() === 's') {
      event.preventDefault();
      void this.store.save();
    }
  }

  protected toggleBack(checked: boolean): void {
    this.showBack.set(checked);
    this.fit();
  }

  protected setZoom(delta: number): void {
    this.zoom.update((z) => Math.min(1.5, Math.max(0.3, Math.round((z + delta) * 100) / 100)));
  }

  protected fit(): void {
    this.zoom.set(this.fitZoom());
  }

  protected openSettings(): void {
    this.settingsDialog().open();
  }

  protected print(): void {
    if (!this.checkComplete('afdrukt')) return;
    // De documenttitel wordt de bestandsnaam bij "Opslaan als PDF" in het afdrukvenster.
    const previous = document.title;
    document.title = this.store.quote().number || 'Offerte';
    const restore = () => {
      document.title = previous;
      window.removeEventListener('afterprint', restore);
    };
    window.addEventListener('afterprint', restore);
    window.print();
  }

  protected async savePdf(): Promise<void> {
    if (!this.checkComplete('een PDF maakt')) return;
    try {
      this.say('PDF wordt gemaakt…', 0);
      const { blob, filename } = await this.buildPdf();
      downloadBlob(blob, filename);
      this.say(`PDF opgeslagen: ${filename}`);
    } catch (e) {
      console.error(e);
      this.say('De PDF kon niet gemaakt worden.');
    }
  }

  /** Mailen: via het deelmenu van het toestel (met de PDF als bijlage); anders PDF opslaan en een nieuwe mail openen. */
  protected async mail(): Promise<void> {
    if (!this.checkComplete('mailt', true)) return;
    const q = this.store.quote();
    const subject = `Offerte Aldente Interieur${q.number ? ' ' + q.number : ''}`;
    const body =
      `Beste ${q.customerName || ''},\n\nIn bijlage vindt u onze offerte.\n` +
      `Bij vragen of opmerkingen kunt u ons altijd contacteren.\n\nMet vriendelijke groeten,\nAldente Interieur\n02 460 84 86`;

    try {
      this.say('PDF wordt gemaakt…', 0);
      const { blob, filename } = await this.buildPdf();
      const file = new File([blob], filename, { type: 'application/pdf' });

      if (navigator.canShare?.({ files: [file] })) {
        try {
          await navigator.share({ files: [file], title: subject, text: body });
          this.say('');
          return;
        } catch (e) {
          if ((e as Error).name === 'AbortError') {
            this.say('');
            return;
          }
          /* delen mislukt: val terug op downloaden + mailto */
        }
      }

      downloadBlob(blob, filename);
      const to = q.email?.trim() ?? '';
      window.location.href = `mailto:${encodeURIComponent(to)}?subject=${encodeURIComponent(subject)}&body=${encodeURIComponent(body)}`;
      this.say(`PDF opgeslagen als ${filename}: voeg hem toe als bijlage aan de e-mail.`, 15000);
    } catch (e) {
      console.error(e);
      this.say('De PDF kon niet gemaakt worden.');
    }
  }

  private async buildPdf(): Promise<{ blob: Blob; filename: string }> {
    this.exporting.set(true);
    try {
      await sleep(0);
      await document.fonts?.ready;
      const sheets = await this.stableSheets();
      const blob = await sheetsToPdf(sheets);
      return { blob, filename: `${this.store.quote().number || 'offerte'}.pdf` };
    } finally {
      this.exporting.set(false);
    }
  }

  /** Wacht tot de verborgen preview klaar is met pagineren (aantal bladen blijft constant). */
  private async stableSheets(): Promise<HTMLElement[]> {
    const read = () => Array.from(document.querySelectorAll<HTMLElement>('.export-stage .sheet'));
    let count = -1;
    let stableFor = 0;
    for (let i = 0; i < 40 && stableFor < 3; i++) {
      await sleep(100);
      const n = read().length;
      stableFor = n === count ? stableFor + 1 : 0;
      count = n;
    }
    return read();
  }

  private say(message: string, clearAfterMs = 6000): void {
    clearTimeout(this.statusTimer);
    this.status.set(message);
    if (message && clearAfterMs > 0) this.statusTimer = setTimeout(() => this.status.set(''), clearAfterMs);
  }

  private fitZoom(): number {
    const wide = window.innerWidth >= 900;
    const available = wide ? window.innerWidth - 480 - 48 : window.innerWidth - 24;
    // Groot scherm: twee bladen naast elkaar (voor- en achterzijde, of zonder achterzijde twee voorpagina's);
    // anders één blad per keer.
    const spread = available >= SPREAD_MIN_WIDTH;
    const needed = spread ? 2 * A4_PX + SPREAD_GAP_PX : A4_PX;
    return Math.min(1, Math.max(0.3, Math.floor((available / needed) * 100) / 100));
  }
}
