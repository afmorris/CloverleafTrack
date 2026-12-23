/**
 * Site search, backed by /search-index.json. Two views of the same results: a panel under the header box,
 * and on phones a full-screen sheet opened from the Search tab. ⌘K / Ctrl+K opens whichever one is on screen.
 */
(function () {
    'use strict';

    var MAX = 4;
    var GROUPS = [['athlete', 'Athletes'], ['event', 'Records'], ['meet', 'Meets'], ['season', 'Seasons']];
    var CHEVRON = '<svg class="ct-chevron" aria-hidden="true" width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.4" stroke-linecap="round" stroke-linejoin="round"><path d="m9.5 6 6 6-6 6"/></svg>';

    var index = null, failed = false, pending = null;

    function norm(s) {
        return String(s || '').toLowerCase().replace(/[\u2013\u2014]/g, '-').replace(/[\u2018\u2019\u2032]/g, "'");
    }
    function escapeHtml(s) {
        return String(s).replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;');
    }
    function load() {
        if (index) return Promise.resolve();
        if (!pending) {
            failed = false;
            pending = fetch('/search-index.json')
                .then(function (r) { if (!r.ok) throw new Error(r.status); return r.json(); })
                .then(function (data) {
                    index = data.map(function (r) { return { r: r, t: ' ' + norm(r.label + ' ' + r.subLabel).replace(/[(]/g, ' ') }; });
                })
                .catch(function () { failed = true; })
                .finally(function () { pending = null; });
        }
        return pending;
    }

    // Every word typed must start a word in the name or the line under it, so "nev" finds Neville and "800" finds 800M.
    function render(query) {
        var words = norm(query).split(/\s+/).filter(Boolean);
        if (!words.length) return '';
        if (failed) return '<p class="ct-none">Search didn\u2019t load. Check your connection and try again.</p>';
        if (!index) return '<p class="ct-none">Loading\u2026</p>';
        var html = GROUPS.map(function (g) {
            var hits = index.filter(function (x) {
                return x.r.type === g[0] && words.every(function (w) { return x.t.indexOf(' ' + w) !== -1; });
            });
            if (!hits.length) return '';
            return '<h2>' + g[1] + '</h2><ul>' + hits.slice(0, MAX).map(function (x) {
                return '<li><a href="' + escapeHtml(x.r.url) + '"><span><b>' + escapeHtml(x.r.label) + '</b><small>' +
                    escapeHtml(x.r.subLabel) + '</small></span>' + CHEVRON + '</a></li>';
            }).join('') + '</ul>' + (hits.length > MAX ? '<p>' + (hits.length - MAX) + ' more. Keep typing to narrow it.</p>' : '');
        }).join('');
        return html || '<p class="ct-none">Nothing matches. Try a last name, an event like \u201c800M\u201d, a meet or a year.</p>';
    }

    // Shared by both views: arrow keys move through results, Enter opens the first one.
    function wire(root, input, results, show, close) {
        function update() {
            results.innerHTML = render(input.value);
            show(results.innerHTML !== '');
        }
        input.addEventListener('focus', function () { load().then(update); });
        input.addEventListener('input', function () { update(); if (!index) load().then(update); });
        root.addEventListener('keydown', function (e) {
            var links = Array.prototype.slice.call(results.querySelectorAll('a'));
            var at = links.indexOf(document.activeElement);
            if (e.key === 'Escape') { e.preventDefault(); close(); }
            else if (e.key === 'ArrowDown' && links.length) { e.preventDefault(); links[Math.min(at + 1, links.length - 1)].focus(); }
            else if (e.key === 'ArrowUp' && links.length) { e.preventDefault(); (at > 0 ? links[at - 1] : input).focus(); }
            else if (e.key === 'Enter' && document.activeElement === input && links.length) { e.preventDefault(); links[0].click(); }
        });
        return update;
    }

    var find = document.getElementById('site-find');
    var box = document.getElementById('site-search');
    var panel = document.getElementById('site-search-results');
    var sheet = document.getElementById('site-search-sheet');
    var sheetInput = document.getElementById('site-search-sheet-input');
    var sheetResults = document.getElementById('site-search-sheet-results');
    var openBtn = document.getElementById('site-search-open');
    var closeBtn = document.getElementById('site-search-close');
    if (!find || !sheet) return;

    function hidePanel() { panel.hidden = true; }
    wire(find, box, panel, function (any) { panel.hidden = !any || !find.contains(document.activeElement); },
        function () { hidePanel(); box.focus(); box.select(); });
    document.addEventListener('click', function (e) { if (!find.contains(e.target)) hidePanel(); });
    find.addEventListener('focusout', function (e) { if (e.relatedTarget && !find.contains(e.relatedTarget)) hidePanel(); });

    function openSheet() {
        sheet.hidden = false;
        document.body.style.overflow = 'hidden';
        sheetInput.value = '';
        sheetResults.innerHTML = '';
        sheetInput.focus();
    }
    function closeSheet() {
        if (sheet.hidden) return;
        sheet.hidden = true;
        document.body.style.overflow = '';
        openBtn.focus();
    }
    wire(sheet, sheetInput, sheetResults, function () {}, closeSheet);
    openBtn.addEventListener('click', openSheet);
    closeBtn.addEventListener('click', closeSheet);
    sheet.addEventListener('keydown', function (e) {
        if (e.key !== 'Tab') return;
        var stops = sheet.querySelectorAll('input,button,a'), first = stops[0], last = stops[stops.length - 1];
        if (e.shiftKey && document.activeElement === first) { e.preventDefault(); last.focus(); }
        else if (!e.shiftKey && document.activeElement === last) { e.preventDefault(); first.focus(); }
    });
    // The sheet only exists below 760px (track.css); don't leave the page locked if the window grows past that.
    var phone = window.matchMedia('(max-width: 759px)');
    phone.addEventListener('change', function () { if (!phone.matches) closeSheet(); });

    document.addEventListener('keydown', function (e) {
        if ((e.metaKey || e.ctrlKey) && !e.shiftKey && !e.altKey && e.key.toLowerCase() === 'k') {
            e.preventDefault();
            if (phone.matches) openSheet(); else { box.focus(); box.select(); }
        }
    });
}());
