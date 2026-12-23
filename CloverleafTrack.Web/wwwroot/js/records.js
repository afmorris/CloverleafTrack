/**
 * /events filters. All four lists (boys and girls, outdoor and indoor) are in the HTML, for the static export and search
 * engines, so this only hides and shows. The choice is kept in the URL hash, so Back from an event returns to the same list.
 */
(function () {
    'use strict';

    var root = document.querySelector('[data-records]');
    if (!root) return;
    var all = function (sel, el) { return Array.prototype.slice.call((el || root).querySelectorAll(sel)); };
    var views = all('[data-view]'), state = {};

    // December to February the team is indoors.
    var month = new Date().getMonth(), start = { team: 'boys', env: month === 11 || month < 2 ? 'indoor' : 'outdoor', group: '' };

    function read() {
        var h = new URLSearchParams(location.hash.slice(1));
        var pick = function (key, value) {
            state[key] = all('[data-set="' + key + '"]').some(function (b) { return b.value === value; }) ? value : start[key];
        };
        pick('team', h.get('team') || h.get('gender'));   // links to the old page said "gender"
        pick('env', h.get('env'));
        pick('group', h.get('group') || '');
    }
    function paint() {
        var view = views.filter(function (v) { return v.dataset.view === state.team + ' ' + state.env; })[0];
        views.forEach(function (v) { v.hidden = v !== view; });
        var have = view ? all('[data-group]', view).map(function (g) { return g.dataset.group; }) : [];
        if (have.indexOf(state.group) < 0) state.group = '';
        // A class, not hidden: only phones have the group buttons, so only the phone styles act on it.
        if (view) all('[data-group]', view).forEach(function (g) { g.classList.toggle('ct-off', !!state.group && g.dataset.group !== state.group); });
        all('[data-set]').forEach(function (b) {
            b.setAttribute('aria-pressed', String(state[b.dataset.set] === b.value));
            if (b.dataset.set === 'group') b.hidden = !!b.value && have.indexOf(b.value) < 0;
        });
        return view;
    }

    root.addEventListener('click', function (e) {
        var b = e.target.closest('[data-set]');
        if (!b) return;
        state[b.dataset.set] = b.value;
        var view = paint();
        var p = new URLSearchParams({ team: state.team, env: state.env });
        if (state.group) p.set('group', state.group);
        history.replaceState(null, '', '#' + p);
        if (view && view.getBoundingClientRect().top < 0) view.scrollIntoView();
    });
    window.addEventListener('hashchange', function () { read(); paint(); });

    all('[data-controls]').forEach(function (c) { c.hidden = false; });
    root.classList.add('ct-js');
    read();
    paint();
    // On a phone the chosen group's button can be off the right edge.
    all('.ct-chips [aria-pressed=true]').forEach(function (b) {
        var right = b.offsetLeft + b.offsetWidth + 20 - b.parentNode.clientWidth;
        if (right > 0) b.parentNode.scrollLeft = right;
    });
}());
