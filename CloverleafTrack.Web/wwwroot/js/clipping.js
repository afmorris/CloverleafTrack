/** Opens a newspaper clipping over the meet page, with the paper and the library's copy named above it. Without this the link opens the image. */
(function () {
    'use strict';

    var dialog = document.querySelector('.ct-clipping');
    if (!dialog || !dialog.showModal) return;
    var image = dialog.querySelector('img'), from = dialog.querySelector('span'), link = dialog.querySelector('a');

    document.addEventListener('click', function (e) {
        var clip = e.target.closest('[data-clip]');
        if (!clip || e.ctrlKey || e.metaKey || e.shiftKey) return;
        e.preventDefault();
        var card = clip.closest('.ct-source'), small = clip.querySelector('img'), original = card.querySelector('[data-original]');
        image.src = clip.href;
        image.alt = small.alt;
        image.width = small.getAttribute('width');
        image.height = small.getAttribute('height');
        from.textContent = card.dataset.from;
        link.hidden = !original;
        if (original) { link.href = original.href; link.textContent = original.textContent; }
        dialog.showModal();
        dialog.scrollTop = 0;
    });
    dialog.querySelector('button').addEventListener('click', function () { dialog.close(); });
    // A click on the backdrop lands on the dialog itself.
    dialog.addEventListener('click', function (e) { if (e.target === dialog) dialog.close(); });
})();
