// Event page: season, class and best-per-person filters for the full list. Places are counted again within what is shown.
(() => {
    const root = document.querySelector('[data-marks]');
    if (!root) return;

    const rows = [...root.querySelectorAll('tbody tr')].map(tr => ({ tr, cell: tr.cells[0], mark: tr.cells[tr.cells.length - 1].textContent, ...tr.dataset }));
    const selects = [...root.querySelectorAll('select')];
    const best = root.querySelector('[data-best]');

    const paint = () => {
        const want = Object.fromEntries(selects.map(s => [s.dataset.filter, s.value]));
        const seen = best.getAttribute('aria-pressed') === 'true' ? new Set() : null;
        let shown = 0, place = 0, last = null;
        rows.forEach(row => {
            const on = (!want.season || row.season === want.season) && (!want.class || row.class === want.class) && !(seen && seen.has(row.who));
            row.tr.hidden = !on;
            if (!on) return;
            if (seen) seen.add(row.who);
            shown++;
            if (row.mark !== last) { place = shown; last = row.mark; }
            row.cell.textContent = place;
        });
        root.querySelector('table').hidden = shown === 0;
        root.querySelector('[data-none]').hidden = shown > 0;
    };

    selects.forEach(s => s.addEventListener('change', paint));
    best.addEventListener('click', () => {
        best.setAttribute('aria-pressed', String(best.getAttribute('aria-pressed') !== 'true'));
        paint();
    });
    root.querySelector('[data-controls]').hidden = false;
    paint();
})();
