// The frame around every page: the menu, starred screens, headings that stay in view, and save bars.
// It only shows, hides, or moves what is already on the page. It never saves or changes a record.
window.bbPage = (function () {
    // One watcher for everything here: a burst of page changes runs each task once.
    var tasks = [], waiting = false;
    function run() { waiting = false; tasks.forEach(function (task) { task(); }); }
    function schedule() { if (!waiting) { waiting = true; setTimeout(run, 60); } }
    function start() {
        new MutationObserver(schedule).observe(document.body, { childList: true, subtree: true });
        window.addEventListener('resize', schedule);
        schedule();
    }
    if (document.body) start(); else document.addEventListener('DOMContentLoaded', start);
    return { watch: function (task) { tasks.push(task); schedule(); }, schedule: schedule };
})();

window.bbMenu = (function () {
    var host = null, filtering = false, before = [];
    function store(key, value) { try { localStorage.setItem(key, value); } catch (e) { /* not remembered */ } }
    function read(key) { try { return localStorage.getItem(key); } catch (e) { return null; } }
    function nav() { return document.querySelector('.bb-nav'); }
    function here() { return location.pathname.replace(/^\/+|\/+$/g, ''); }
    function path(a) { return new URL(a.href).pathname.replace(/^\/+|\/+$/g, ''); }
    function links() { return Array.from(document.querySelectorAll('.bb-nav a[href]')); }
    function own() { return links().filter(function (a) { return !a.closest('.nav-starred'); }); }
    function name(section) { return section.querySelector('summary').textContent.trim(); }

    // A starred screen with no menu link (a permission was taken away) is not offered.
    function sync() {
        var button = document.querySelector('[data-star]'), menu = nav();
        if (!menu) return;
        var known = new Set(own().map(path));
        menu.querySelectorAll('.nav-starred a').forEach(function (a) { a.hidden = !known.has(path(a)); });
        if (!button) return;
        var on = Array.from(menu.querySelectorAll('.nav-starred a')).some(function (a) { return path(a) === here(); });
        button.hidden = !known.has(here());
        button.setAttribute('aria-pressed', on ? 'true' : 'false');
        button.title = on ? 'Remove this screen from the top of the menu' : 'Star this screen to keep it at the top of the menu';
        button.setAttribute('aria-label', on ? 'Unstar this screen' : 'Star this screen');
    }

    function remember() {
        if (filtering) return;
        store('bb-menu-open', JSON.stringify(Array.from(document.querySelectorAll('.bb-nav details[open]')).map(name)));
    }

    function reopen() {
        try {
            var open = JSON.parse(read('bb-menu-open') || '[]');
            document.querySelectorAll('.bb-nav details').forEach(function (d) { if (open.indexOf(name(d)) >= 0) d.open = true; });
        } catch (e) { /* the menu starts folded */ }
    }

    function filter(text) {
        var menu = nav();
        if (!menu) return;
        var words = text.trim().toLowerCase().split(/\s+/).filter(Boolean), sections = menu.querySelectorAll('details');
        if (words.length && !filtering) { before = Array.from(sections).map(function (d) { return d.open; }); filtering = true; }
        var found = 0;
        links().forEach(function (a) {
            var section = a.closest('details'), all = (a.textContent + ' ' + (section ? name(section) : '')).toLowerCase();
            var show = words.every(function (w) { return all.indexOf(w) >= 0; }) && !(words.length && a.closest('.nav-starred'));
            a.toggleAttribute('data-filtered', !show);
            if (show) found++;
        });
        sections.forEach(function (d, i) {
            d.toggleAttribute('data-filtered', words.length > 0 && !d.querySelector('a:not([data-filtered])'));
            if (words.length) d.open = true; else if (filtering) d.open = before[i];
        });
        menu.toggleAttribute('data-filtering', words.length > 0);
        var none = menu.querySelector('.bb-nav-none');
        if (none) none.hidden = found > 0;
        if (!words.length) setTimeout(function () { filtering = false; }, 0);
    }

    function narrow(on) {
        document.documentElement.toggleAttribute('data-menu-narrow', on);
        store('bb-menu-narrow', on ? '1' : '0');
    }

    document.addEventListener('input', function (e) { if (e.target.matches?.('[data-menu-filter]')) filter(e.target.value); });
    document.addEventListener('keydown', function (e) {
        if (e.key === 'Escape') document.querySelectorAll('details[data-popup-menu][open]').forEach(function (d) { d.open = false; });
        if (!e.target.matches?.('[data-menu-filter]')) return;
        if (e.key === 'Escape') { e.target.value = ''; filter(''); }
        if (e.key === 'Enter' && e.target.value.trim()) {
            var first = own().find(function (a) { return !a.hasAttribute('data-filtered'); });
            if (first) { e.preventDefault(); first.click(); e.target.value = ''; filter(''); }
        }
    });
    document.addEventListener('click', function (e) {
        if (!(e.target instanceof Element)) return;
        if (e.target.closest('[data-fold-menu]')) narrow(!document.documentElement.hasAttribute('data-menu-narrow'));
        var star = e.target.closest('[data-star]');
        if (star && host) {
            var link = own().find(function (a) { return path(a) === here(); });
            if (link) host.invokeMethodAsync('ToggleStarAsync', link.getAttribute('href'), link.textContent.trim()).catch(function () { });
        }
        // On the folded menu a section heading opens the full menu first.
        var heading = e.target.closest('.bb-nav summary');
        if (heading && document.documentElement.hasAttribute('data-menu-narrow')) {
            e.preventDefault(); narrow(false); heading.parentElement.open = true;
        }
        // A small menu closes when something in it is chosen or the person clicks elsewhere.
        document.querySelectorAll('details[data-popup-menu][open]').forEach(function (d) {
            if (!d.contains(e.target) || e.target.closest('a, button')) d.open = false;
        });
        if (e.target.closest('.bb-nav a')) {
            var box = document.querySelector('[data-menu-filter]');
            if (box && box.value) { box.value = ''; filter(''); }
        }
    });
    document.addEventListener('toggle', function (e) { if (e.target.closest?.('.bb-nav')) remember(); }, true);
    bbPage.watch(sync);
    return { start: function (dotnet) { host = dotnet; reopen(); sync(); } };
})();

// Headings stay in view. A list that fits its card sticks to the page; a wider one scrolls inside its card,
// so there the headings and the first column stick to the card.
bbPage.watch(function () {
    var bar = document.querySelector('.bb-topbar');
    if (bar) document.documentElement.style.setProperty('--bb-topbar-h', bar.offsetHeight + 'px');
    var boxes = Array.from(document.querySelectorAll('.table-scroll')).map(function (box) { return [box, box.scrollWidth <= box.clientWidth + 1]; });
    boxes.forEach(function (b) { b[0].toggleAttribute('data-fits', b[1]); });
});

// In a form longer than the window, the row with the save button stays at the bottom of the window.
bbPage.watch(function () {
    document.querySelectorAll('.bb-content [data-scroll-on-show]').forEach(function (card) {
        var bar = null;
        Array.from(card.children).forEach(function (row) {
            row.removeAttribute('data-save-bar');
            if (!row.matches('.btn, table, .table-scroll') && row.querySelector(':scope > .btn-primary')) bar = row;
        });
        if (bar && bar.offsetHeight < 120 && card.offsetHeight > window.innerHeight * 0.9) bar.setAttribute('data-save-bar', '');
    });
});
