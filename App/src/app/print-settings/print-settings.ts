import { Component, ElementRef, inject, viewChild } from '@angular/core';
import { PrintSettings, PrintSettingsData } from '../services/print-settings';

/** Dialoog met de afdrukinstellingen (marges + verschuiving) en de afdrukbare testpagina. */
@Component({
  selector: 'app-print-settings',
  templateUrl: './print-settings.html',
  styleUrl: './print-settings.scss',
})
export class PrintSettingsDialog {
  protected readonly settings = inject(PrintSettings);
  private readonly dialog = viewChild.required<ElementRef<HTMLDialogElement>>('dlg');

  /** Labels langs de randen van de testpagina (mm). */
  protected readonly xs = [20, 40, 60, 80, 100, 120, 140, 160, 180];
  protected readonly ys = [20, 40, 60, 80, 100, 120, 140, 160, 180, 200, 220, 240, 260, 280];

  open(): void {
    this.dialog().nativeElement.showModal();
  }

  protected close(): void {
    this.dialog().nativeElement.close();
  }

  protected reset(keys?: (keyof PrintSettingsData)[]): void {
    const what = keys ? 'deze instellingen' : 'alle afdrukinstellingen';
    if (confirm(`Ben je zeker dat je ${what} wilt terugzetten naar de standaardwaarden?`)) this.settings.reset(keys);
  }

  protected set(key: keyof PrintSettingsData, event: Event): void {
    this.settings.set(key, (event.target as HTMLInputElement).valueAsNumber);
  }

  /** Drukt enkel de testpagina af (de rest van de pagina wordt via een klasse op <body> verborgen). */
  protected printTest(): void {
    this.close();
    document.body.classList.add('printing-test');
    const done = () => {
      document.body.classList.remove('printing-test');
      window.removeEventListener('afterprint', done);
    };
    window.addEventListener('afterprint', done);
    window.print();
  }
}
