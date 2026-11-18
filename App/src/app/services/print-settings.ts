import { Injectable, signal } from '@angular/core';

/** Alle maten in millimeter. */
export interface PrintSettingsData {
  /** Waar de offertetekst begint (afstand van de bovenrand): onder het logo van het voorgedrukte papier. */
  top: number;
  /** Waar de offertetekst eindigt (afstand van de onderrand): boven de voettekst. */
  bottom: number;
  /** Linker- en rechtermarge van de offertetekst. */
  side: number;
  /** Verschuiving van de voorzijde, om de afwijking van de printer op te vangen. */
  frontX: number;
  frontY: number;
  /** Verschuiving van de achterzijde (de printer wijkt bij dubbelzijdig vaak anders af). */
  backX: number;
  backY: number;
}

export const DEFAULT_PRINT_SETTINGS: PrintSettingsData = {
  top: 55,
  bottom: 25,
  side: 20,
  frontX: 0,
  frontY: 0,
  backX: 0,
  backY: 0,
};

const KEY = 'aldente.print';

@Injectable({ providedIn: 'root' })
export class PrintSettings {
  readonly data = signal<PrintSettingsData>(this.load());

  set(key: keyof PrintSettingsData, value: number): void {
    if (!Number.isFinite(value)) return;
    this.data.update((d) => ({ ...d, [key]: value }));
    this.save();
  }

  /** Zet alles (of enkel de opgegeven instellingen) terug naar de standaardwaarden. */
  reset(keys?: (keyof PrintSettingsData)[]): void {
    if (!keys) {
      this.data.set({ ...DEFAULT_PRINT_SETTINGS });
    } else {
      this.data.update((d) => ({ ...d, ...Object.fromEntries(keys.map((k) => [k, DEFAULT_PRINT_SETTINGS[k]])) }));
    }
    this.save();
  }

  private load(): PrintSettingsData {
    try {
      const raw = localStorage.getItem(KEY);
      return { ...DEFAULT_PRINT_SETTINGS, ...(raw ? JSON.parse(raw) : {}) };
    } catch {
      return { ...DEFAULT_PRINT_SETTINGS };
    }
  }

  private save(): void {
    try {
      localStorage.setItem(KEY, JSON.stringify(this.data()));
    } catch {
      /* opslag niet beschikbaar: de instellingen gelden dan enkel tijdens deze sessie */
    }
  }
}
