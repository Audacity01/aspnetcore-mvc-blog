// Site-wide behaviour. No inline scripts: the Content-Security-Policy does not allow them.
(() => {
    'use strict';

    // Forms with data-confirm ask before submitting (used by the delete buttons).
    document.addEventListener('submit', (event) => {
        const message = event.target instanceof HTMLFormElement ? event.target.dataset.confirm : undefined;
        if (message && !window.confirm(message)) {
            event.preventDefault();
        }
    });
})();
