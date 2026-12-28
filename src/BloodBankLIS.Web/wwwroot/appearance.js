// Runs in <head> so the saved theme is in place before the first paint.
window.bbAppearance = {
    apply: function (theme, size) {
        try {
            localStorage.setItem('bb-theme', theme);
            localStorage.setItem('bb-text', size);
        } catch (e) { /* storage may be blocked; the choice still applies to this page */ }
        this.set(theme, size);
    },
    set: function (theme, size) {
        var dark = theme === 'dark' || (theme !== 'light' && matchMedia('(prefers-color-scheme: dark)').matches);
        var root = document.documentElement;
        root.setAttribute('data-bs-theme', dark ? 'dark' : 'light');
        root.setAttribute('data-text', size || 'normal');
    },
    restore: function () {
        var theme = 'light', size = 'normal';
        try {
            theme = localStorage.getItem('bb-theme') || 'light';
            size = localStorage.getItem('bb-text') || 'normal';
        } catch (e) { /* defaults */ }
        this.set(theme, size);
    }
};
window.bbAppearance.restore();
matchMedia('(prefers-color-scheme: dark)').addEventListener('change', function () { window.bbAppearance.restore(); });
