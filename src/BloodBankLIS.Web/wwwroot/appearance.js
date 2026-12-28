// Runs in <head> so the saved theme is in place before the first paint.
window.bbAppearance = {
    keys: { theme: ['bb-theme', 'light'], size: ['bb-text', 'normal'], touch: ['bb-touch', 'auto'], scan: ['bb-scan', 'sound'] },
    apply: function (theme, size, touch, scan) {
        var values = { theme: theme, size: size, touch: touch, scan: scan };
        try {
            for (var name in this.keys) localStorage.setItem(this.keys[name][0], values[name] || this.keys[name][1]);
        } catch (e) { /* storage may be blocked; the choice still applies to this page */ }
        this.set(values);
    },
    set: function (v) {
        var dark = v.theme === 'dark' || (v.theme !== 'light' && matchMedia('(prefers-color-scheme: dark)').matches);
        var root = document.documentElement;
        root.setAttribute('data-bs-theme', dark ? 'dark' : 'light');
        root.setAttribute('data-text', v.size || 'normal');
        root.setAttribute('data-touch', v.touch === 'on' || (v.touch !== 'off' && matchMedia('(pointer: coarse)').matches) ? 'on' : 'off');
        root.setAttribute('data-scan', v.scan || 'sound');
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
matchMedia('(prefers-color-scheme: dark)').addEventListener('change', function () { window.bbAppearance.restore(); });
