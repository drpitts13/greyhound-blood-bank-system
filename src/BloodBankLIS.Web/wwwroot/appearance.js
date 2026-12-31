// Runs in <head> so the saved theme is in place before the first paint.
window.bbAppearance = {
    // A window as narrow as a phone gets the folding menu too, whatever it is pointed at with.
    handheld: '(pointer: coarse), (max-width: 760px)',
    keys: { theme: ['bb-theme', 'light'], size: ['bb-text', 'normal'], touch: ['bb-touch', 'auto'], scan: ['bb-scan', 'sound'], density: ['bb-density', 'normal'] },
    apply: function (theme, size, touch, scan, density) {
        var values = { theme: theme, size: size, touch: touch, scan: scan, density: density };
        try {
            for (var name in this.keys) localStorage.setItem(this.keys[name][0], values[name] || this.keys[name][1]);
        } catch (e) { /* storage may be blocked; the choice still applies to this page */ }
        this.set(values);
    },
    set: function (v) {
        var dark = v.theme === 'dark' || (v.theme === 'system' && matchMedia('(prefers-color-scheme: dark)').matches);
        var root = document.documentElement;
        root.setAttribute('data-bs-theme', dark ? 'dark' : 'light');
        root.setAttribute('data-text', v.size || 'normal');
        root.setAttribute('data-touch', v.touch === 'on' || (v.touch !== 'off' && matchMedia(this.handheld).matches) ? 'on' : 'off');
        root.setAttribute('data-scan', v.scan || 'sound');
        root.setAttribute('data-density', v.density || 'normal');
        root.toggleAttribute('data-contrast', v.theme === 'contrast');
    },
    restore: function () {
        var values = {};
        for (var name in this.keys) {
            values[name] = this.keys[name][1];
            try { values[name] = localStorage.getItem(this.keys[name][0]) || values[name]; } catch (e) { /* default */ }
        }
        this.set(values);
    }
};
window.bbAppearance.restore();
try { document.documentElement.toggleAttribute('data-menu-narrow', localStorage.getItem('bb-menu-narrow') === '1'); } catch (e) { /* the full menu */ }
matchMedia(window.bbAppearance.handheld).addEventListener('change', function () { window.bbAppearance.restore(); });
matchMedia('(prefers-color-scheme: dark)').addEventListener('change', function () { window.bbAppearance.restore(); });
