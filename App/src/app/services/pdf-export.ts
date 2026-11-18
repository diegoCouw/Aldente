/**
 * Zet de A4-bladen van de preview om naar één PDF (elke pagina als afbeelding op 2x resolutie).
 * De libraries worden pas geladen als er echt een PDF gemaakt wordt.
 *
 * html2canvas tekent de tekst op de posities die de browser al berekend heeft, zodat de PDF dezelfde regelafbreking
 * heeft als het voorbeeld (SVG-gebaseerde alternatieven rekenen de regels opnieuw uit en wijken daardoor af).
 */
export async function sheetsToPdf(sheets: HTMLElement[]): Promise<Blob> {
  const [{ default: html2canvas }, { jsPDF }] = await Promise.all([import('html2canvas'), import('jspdf')]);
  const pdf = new jsPDF({ unit: 'mm', format: 'a4', orientation: 'portrait', compress: true });

  for (let i = 0; i < sheets.length; i++) {
    const canvas = await html2canvas(sheets[i], {
      scale: 2,
      backgroundColor: '#ffffff',
      useCORS: true,
      logging: false,
      onclone: (_doc, el) => {
        el.style.margin = '0';
        el.style.boxShadow = 'none';
      },
    });
    if (i > 0) pdf.addPage();
    pdf.addImage(canvas.toDataURL('image/jpeg', 0.92), 'JPEG', 0, 0, 210, 297, undefined, 'FAST');
  }
  return pdf.output('blob');
}

export function downloadBlob(blob: Blob, filename: string): void {
  const url = URL.createObjectURL(blob);
  const a = document.createElement('a');
  a.href = url;
  a.download = filename;
  document.body.appendChild(a);
  a.click();
  a.remove();
  setTimeout(() => URL.revokeObjectURL(url), 10_000);
}
