// Athlete page: event buttons, and the marker that follows the mouse, finger or arrow keys along a chart.
(() => {
    const root = document.querySelector('[data-progress]');
    if (!root) return;

    const buttons = [...root.querySelectorAll('[data-event]')];
    const panels = [...root.querySelectorAll('[data-event-panel]')];
    buttons.forEach(button => button.addEventListener('click', () => {
        buttons.forEach(b => b.setAttribute('aria-pressed', String(b === button)));
        panels.forEach(p => { p.hidden = p.dataset.eventPanel !== button.dataset.event; });
        button.scrollIntoView({ block: 'nearest', inline: 'nearest' });
    }));

    const make = (name, attributes, parent) => {
        const el = document.createElementNS('http://www.w3.org/2000/svg', name);
        for (const key in attributes) el.setAttribute(key, attributes[key]);
        parent.append(el);
        return el;
    };

    root.querySelectorAll('.ct-chart svg').forEach(svg => {
        const dots = [...svg.querySelectorAll('circle')].map(c => ({ x: +c.getAttribute('cx'), y: +c.getAttribute('cy'), text: c.dataset.t }));
        const best = [...svg.querySelectorAll('circle')].findIndex(c => c.classList.contains('ct-best'));
        const { width, height } = svg.viewBox.baseVal;
        const read = svg.parentElement.querySelector('[data-read]');
        const labelWidth = 158, labelTop = height - 22;

        const marker = make('g', { class: 'ct-marker', visibility: 'hidden', 'pointer-events': 'none' }, svg);
        const line = make('line', { y2: labelTop }, marker);
        const dot = make('circle', { r: 8 }, marker);
        const pill = make('rect', { y: labelTop, width: labelWidth, height: 22, rx: 11 }, marker);
        const label = make('text', { y: height - 7, 'text-anchor': 'middle' }, marker);
        let at = null;

        const show = index => {
            if (index === at) return;
            at = index;
            const i = index ?? best, d = dots[i];
            marker.setAttribute('visibility', index === null ? 'hidden' : 'visible');
            read.textContent = index === null ? read.dataset.read : d.text;
            svg.setAttribute('aria-valuenow', i + 1);
            svg.setAttribute('aria-valuetext', d.text);
            const left = Math.max(0, Math.min(width - labelWidth, d.x - labelWidth / 2));
            line.setAttribute('x1', d.x); line.setAttribute('x2', d.x); line.setAttribute('y1', d.y);
            dot.setAttribute('cx', d.x); dot.setAttribute('cy', d.y);
            pill.setAttribute('x', left);
            label.setAttribute('x', left + labelWidth / 2);
            label.textContent = d.text;
        };
        const follow = event => {
            const box = svg.getBoundingClientRect(), x = (event.clientX - box.left) / box.width * width;
            show(dots.reduce((near, d, i) => Math.abs(d.x - x) < Math.abs(dots[near].x - x) ? i : near, 0));
        };

        svg.setAttribute('role', 'slider');
        svg.setAttribute('tabindex', '0');
        svg.setAttribute('aria-valuemin', 1);
        svg.setAttribute('aria-valuemax', dots.length);
        svg.setAttribute('aria-valuenow', best + 1);
        svg.setAttribute('aria-valuetext', dots[best].text);
        svg.addEventListener('pointerdown', follow);
        svg.addEventListener('pointermove', follow);
        svg.addEventListener('pointerleave', event => { if (event.pointerType === 'mouse') show(null); });
        svg.addEventListener('blur', () => show(null));
        svg.addEventListener('keydown', event => {
            const i = at ?? best;
            const next = { ArrowLeft: i - 1, ArrowDown: i - 1, ArrowRight: i + 1, ArrowUp: i + 1, Home: 0, End: dots.length - 1 }[event.key];
            if (next === undefined) return;
            event.preventDefault();
            show(Math.max(0, Math.min(dots.length - 1, next)));
        });
    });
})();
