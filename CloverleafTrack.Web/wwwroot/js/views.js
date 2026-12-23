/**
 * One list at a time: a season on /meets, a team on a meet page. Every list is in the HTML, for the static export and search
 * engines, so this only hides and shows. The choice is the list's id in the URL hash, so Back returns to the same list, and a
 * link to anything inside a hidden list (a month) opens the list it is in.
 */
(function () {
    'use strict';

    var root = document.querySelector('[data-views]');
    if (!root) return;
    var all = function (sel) { return Array.prototype.slice.call(root.querySelectorAll(sel)); };
    var views = all('[data-view]'), select = root.querySelector('[data-show-select]');
    if (views.length === 0) return;

    function show(view) {
        views.forEach(function (v) { v.hidden = v !== view; });
        all('[data-show]').forEach(function (b) { b.setAttribute('aria-pressed', String(b.dataset.show === view.id)); });
        if (select) select.value = view.id;
    }
    function target() { return location.hash.length > 1 ? document.getElementById(decodeURIComponent(location.hash.slice(1))) : null; }
    function fromHash() {
        var el = target(), view = el && el.closest('[data-view]');
        if (view) show(view);
        return view ? el : null;
    }
    function choose(id) {
        show(views.filter(function (v) { return v.id === id; })[0] || views[0]);
        history.replaceState(null, '', '#' + id);
    }

    root.addEventListener('click', function (e) {
        var b = e.target.closest('[data-show]');
        if (b) choose(b.dataset.show);
    });
    if (select) select.addEventListener('change', function () { choose(select.value); });
    window.addEventListener('hashchange', function () {
        var el = fromHash();
        if (el && el.closest('[data-view]') !== el) el.scrollIntoView();
    });

    all('[data-controls]').forEach(function (c) { c.hidden = false; });
    root.classList.add('ct-js');
    show(views[0]);
    fromHash();
}());
