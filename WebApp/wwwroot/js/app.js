// The few things that the app asks of the browser directly. See Services/Browser.cs.
window.yggdrasil = (function () {
    // The sheets that are open, the innermost last.
    const sheets = [];

    const focusable = 'a[href], button:not([disabled]), input:not([disabled]), select:not([disabled]), [tabindex]:not([tabindex="-1"])';

    // Keeps the Tab key inside a sheet, so that the keyboard cannot reach the page behind it.
    function trapTab(event, panel) {
        if (event.key !== 'Tab') {
            return;
        }
        const items = [...panel.querySelectorAll(focusable)].filter(element => element.getClientRects().length > 0);
        const current = document.activeElement;
        if (items.length === 0) {
            event.preventDefault();
        } else if (event.shiftKey && (current === items[0] || current === panel)) {
            event.preventDefault();
            items[items.length - 1].focus();
        } else if (!event.shiftKey && current === items[items.length - 1]) {
            event.preventDefault();
            items[0].focus();
        }
    }

    return {
        storageGet(key) {
            try {
                return window.localStorage.getItem(key);
            } catch {
                return null;
            }
        },

        storageSet(key, value) {
            try {
                window.localStorage.setItem(key, value);
            } catch {
                // Storage is switched off or full. The app works without it.
            }
        },

        isDark() {
            return document.documentElement.dataset.theme === 'dark';
        },

        setDark(dark) {
            document.documentElement.dataset.theme = dark ? 'dark' : 'light';
            const meta = document.querySelector('meta[name="theme-color"]');
            if (meta) {
                meta.setAttribute('content', dark ? '#12161c' : '#ffffff');
            }
        },

        // A sheet has opened: the page behind it stops scrolling and the keyboard focus moves into the sheet.
        openSheet(panel) {
            const root = document.documentElement;
            if (sheets.length === 0) {
                // The width that the page would gain when its scroll bar goes is taken up by padding (see app.css), so that nothing behind the sheet moves.
                root.style.setProperty('--scrollbar', `${window.innerWidth - root.clientWidth}px`);
                root.classList.add('scroll-locked');
            }
            const onKeyDown = event => trapTab(event, panel);
            panel.addEventListener('keydown', onKeyDown);
            sheets.push({ panel, onKeyDown, returnTo: document.activeElement });

            // Someone at a keyboard wants to type straight away. On a touch screen the keyboard would cover half of the sheet, so it waits for a tap.
            const typing = window.matchMedia('(hover: hover) and (pointer: fine)').matches;
            const first = typing ? panel.querySelector('[data-autofocus]') : null;
            (first || panel).focus({ preventScroll: true });
        },

        // The innermost sheet has closed: the focus goes back to where it was.
        closeSheet() {
            const sheet = sheets.pop();
            if (!sheet) {
                return;
            }
            sheet.panel.removeEventListener('keydown', sheet.onKeyDown);
            if (sheets.length === 0) {
                const root = document.documentElement;
                root.classList.remove('scroll-locked');
                root.style.removeProperty('--scrollbar');
            }
            if (sheet.returnTo && sheet.returnTo.isConnected && sheet.returnTo.focus) {
                sheet.returnTo.focus({ preventScroll: true });
            }
        },

        scrollToTop(element) {
            if (element) {
                element.scrollTop = 0;
            } else {
                window.scrollTo({ top: 0 });
            }
        },
    };
})();
