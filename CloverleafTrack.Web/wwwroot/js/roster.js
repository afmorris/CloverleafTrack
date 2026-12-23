/**
 * /roster and /roster/former filters. Every athlete is a real link in the HTML (the static export and search engines need
 * them), so this only hides and shows. The choice is kept in the URL hash, so Back from an athlete returns to the same view.
 */
(function () {
    'use strict';

    function readHash() { return new URLSearchParams(location.hash.slice(1)); }
    function writeHash(state) {
        var p = new URLSearchParams();
        Object.keys(state).forEach(function (k) { if (state[k]) p.set(k, state[k]); });
        history.replaceState(null, '', p.toString() ? '#' + p : location.pathname + location.search);
    }
    function each(root, sel, fn) { Array.prototype.forEach.call(root.querySelectorAll(sel), fn); }

    var team = document.querySelector('[data-roster="team"]');
    if (team) {
        var groups = Array.prototype.map.call(team.querySelectorAll('[data-group]'), function (g) { return g.dataset.group; });
        var h = readHash();
        var state = { group: groups.indexOf(h.get('group')) >= 0 ? h.get('group') : '', team: /^(boys|girls)$/.test(h.get('team')) ? h.get('team') : '' };
        var paint = function () {
            each(team, '[data-group]', function (section) {
                var n = 0;
                each(section, '[data-team]', function (row) {
                    var on = !state.team || row.dataset.team === state.team;
                    row.hidden = !on;
                    if (on) n++;
                });
                section.hidden = n === 0 || (!!state.group && section.dataset.group !== state.group);
                section.querySelector('[data-count]').textContent = n;
            });
            each(team, '[data-set]', function (b) { b.setAttribute('aria-pressed', String(state[b.dataset.set] === b.value)); });
        };
        team.addEventListener('click', function (e) {
            var b = e.target.closest('[data-set]');
            if (!b) return;
            state[b.dataset.set] = b.value;
            paint();
            writeHash(state);
            var first = team.querySelector('[data-group]:not([hidden])');
            if (first && first.getBoundingClientRect().top < 0) first.scrollIntoView();
        });
        each(team, '[data-controls]', function (c) { c.hidden = false; });
        paint();
    }

    var former = document.querySelector('[data-roster="former"]');
    if (former) {
        var norm = function (s) { return ' ' + s.toLowerCase().replace(/[\u2018\u2019]/g, "'"); };
        var input = former.querySelector('input'), select = former.querySelector('select'), status = former.querySelector('[data-status]');
        var sections = Array.prototype.map.call(former.querySelectorAll('[data-class]'), function (s) {
            return { el: s, year: s.dataset.class, rows: Array.prototype.map.call(s.querySelectorAll('li'), function (li) { return { el: li, name: norm(li.querySelector('b').textContent) }; }) };
        });
        var fh = readHash(), years = sections.map(function (s) { return s.year; }), start = select.dataset.default;
        input.value = fh.get('find') || '';
        select.value = years.indexOf(fh.get('class')) >= 0 ? fh.get('class') : start;
        var draw = function () {
            var words = norm(input.value).split(/\s+/).filter(Boolean), total = 0;
            sections.forEach(function (s) {
                var n = 0;
                s.rows.forEach(function (r) {
                    var on = !words.length || words.every(function (w) { return r.name.indexOf(' ' + w) !== -1; });
                    r.el.hidden = !on;
                    if (on) n++;
                });
                s.el.hidden = words.length ? n === 0 : s.year !== select.value;
                s.el.querySelector('[data-count]').textContent = n;
                total += n;
            });
            status.textContent = !words.length ? '' : total === 0 ? 'Nobody by that name. Try just a last name.' : total + (total === 1 ? ' match' : ' matches');
            status.hidden = !status.textContent;
        };
        var save = function () { writeHash({ find: input.value.trim(), 'class': select.value === start ? '' : select.value }); };
        input.addEventListener('input', function () { draw(); save(); });
        select.addEventListener('change', function () { input.value = ''; draw(); save(); });
        each(former, '[data-controls]', function (c) { c.hidden = false; });
        draw();
    }
}());
