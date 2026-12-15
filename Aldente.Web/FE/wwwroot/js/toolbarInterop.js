// Sluit een open dropdown (<details class="dd">, bv. "Openen"/"Meer opties") als er ergens anders
// op de pagina geklikt wordt. Pure JS (geen Blazor-rondreis nodig) zodat dit ook werkt zonder dat
// de toolbar zelf opnieuw gerenderd wordt.
document.addEventListener('click', function (e) {
    document.querySelectorAll('details.dd[open]').forEach(function (dd) {
        if (!dd.contains(e.target)) {
            dd.open = false;
        }
    });
});
