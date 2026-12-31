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

// Tells this browser to stay signed in after a reload, or to stop. The script handles a one-time ticket, never the session.
window.bbSession = {
    send: function (path, ticket) {
        return fetch(path, { method: 'POST', headers: { 'X-Session-Ticket': ticket }, credentials: 'same-origin', keepalive: true }).then(function () { }, function () { });
    },
    keep: function (ticket) { return bbSession.send('/session/keep', ticket); },
    forget: function () { return bbSession.send('/session/forget', 'none'); }
};

// Counts beside menu links, and a total on a folded section.
bbMenu.counts = (function () {
    var counts = {};
    function show() {
        document.querySelectorAll('.bb-nav a[href]').forEach(function (a) {
            var n = counts[a.getAttribute('href')];
            if (n) a.setAttribute('data-count', n > 99 ? '99+' : n); else a.removeAttribute('data-count');
        });
        document.querySelectorAll('.bb-nav details.nav-section').forEach(function (d) {
            var sum = 0;
            d.querySelectorAll('a[href]').forEach(function (a) { sum += counts[a.getAttribute('href')] || 0; });
            var head = d.querySelector('summary');
            if (sum) head.setAttribute('data-count', sum > 99 ? '99+' : sum); else head.removeAttribute('data-count');
        });
    }
    bbPage.watch(show);
    return function (next) { counts = next || {}; show(); };
})();

// Going back to a list returns to the same place on the page. Positions stay in this window's memory only.
window.bbBack = (function () {
    var places = {}, returning = false, holding = 0;
    function address() { return location.pathname + location.search; }
    function letGo() { holding = 0; }
    window.addEventListener('scroll', function () { if (!holding) places[address()] = window.scrollY; }, { passive: true });
    ['wheel', 'touchstart', 'keydown', 'pointerdown'].forEach(function (n) { window.addEventListener(n, letGo, { passive: true, capture: true }); });

    function restore() {
        var want = places[address()] || 0, turn = holding = Date.now();
        returning = true;
        (function step() {
            if (holding !== turn) return;
            if (Date.now() - turn > 6000) { holding = 0; return; }
            if (want && document.documentElement.scrollHeight >= want + window.innerHeight - 5 && Math.abs(window.scrollY - want) > 2) window.scrollTo(0, want);
            setTimeout(step, 120);
        })();
    }

    window.addEventListener('popstate', restore);
    document.addEventListener('click', function (e) {
        var a = e.target instanceof Element ? e.target.closest('a[href]') : null;
        if (!a || e.ctrlKey || e.metaKey || e.shiftKey) return;
        returning = false;
        if (a.closest('.bb-breadcrumb')) {
            returning = true;
            // The address changes just after this click.
            setTimeout(function () { if (address() === a.getAttribute('href')) restore(); }, 60);
        }
    }, true);
    return { came: function () { return returning; } };
})();

// Ctrl+K: every menu screen this person can open, the common actions, and the record search, in one box.
(function () {
    var shown = [], at = 0;
    function box() { return document.getElementById('bb-commands'); }
    function input() { return document.getElementById('bb-command-text'); }
    function plain(el) { return el.textContent.replace(/\s+/g, ' ').trim(); }

    function all() {
        var list = Array.from(document.querySelectorAll('#bb-command-actions > *')).map(function (el) {
            return { label: plain(el), kind: 'Action', words: (plain(el) + ' ' + (el.dataset.words || '')).toLowerCase(),
                     run: function () { if (el.dataset.click) document.querySelector(el.dataset.click)?.click(); else el.click(); } };
        });
        document.querySelectorAll('.bb-nav a[href]').forEach(function (a) {
            if (a.closest('.nav-starred')) return;
            var section = a.closest('details.nav-section'), group = section ? plain(section.querySelector('summary')) : '';
            list.push({ label: plain(a), kind: group || 'Screen', words: (plain(a) + ' ' + group).toLowerCase(), run: function () { a.click(); } });
        });
        return list;
    }

    function find(text) {
        var words = text.trim().toLowerCase().split(/\s+/).filter(Boolean);
        var hits = all().filter(function (c) { return words.every(function (w) { return c.words.indexOf(w) >= 0; }); });
        hits.sort(function (a, b) { return rank(b) - rank(a); });
        function rank(c) { var l = c.label.toLowerCase(), t = words.join(' '); return !t ? 0 : l === t ? 3 : l.indexOf(t) === 0 ? 2 : l.indexOf(t) > 0 ? 1 : 0; }
        hits = hits.slice(0, 12);
        if (text.trim()) {
            var search = { label: 'Search records for "' + text.trim() + '"', kind: 'Record', run: function () { record(text.trim()); } };
            // Text with a digit is a number off a label more often than a screen name.
            if (/\d/.test(text)) hits.unshift(search); else hits.push(search);
        }
        return hits;
    }

    function record(text) {
        var bar = document.querySelector('.bb-lookup-input');
        if (!bar) return;
        bar.focus();
        bar.value = text;
        bar.dispatchEvent(new Event('input', { bubbles: true }));
        bar.dispatchEvent(new KeyboardEvent('keydown', { key: 'Enter', bubbles: true }));
    }

    function draw() {
        var list = document.getElementById('bb-command-list');
        list.replaceChildren.apply(list, shown.map(function (c, i) {
            var li = document.createElement('li'), kind = document.createElement('span');
            li.id = 'bb-command-' + i;
            li.setAttribute('role', 'option');
            li.setAttribute('aria-selected', i === at ? 'true' : 'false');
            li.textContent = c.label;
            kind.className = 'muted';
            kind.textContent = c.kind;
            li.append(kind);
            li.addEventListener('click', function () { choose(i); });
            return li;
        }));
        if (shown.length) input().setAttribute('aria-activedescendant', 'bb-command-' + at); else input().removeAttribute('aria-activedescendant');
        list.children[at]?.scrollIntoView({ block: 'nearest' });
    }

    function refresh() { shown = find(input().value); at = 0; draw(); }
    function choose(i) { var c = shown[i]; box().close(); if (c) c.run(); }
    function open() {
        if (!box() || box().open || document.querySelector('.bb-lock, dialog[open]')) return;
        input().value = '';
        box().showModal();
        input().focus();
        refresh();
    }

    document.addEventListener('keydown', function (e) {
        if ((e.ctrlKey || e.metaKey) && !e.shiftKey && !e.altKey && e.key.toLowerCase() === 'k' && box()) { e.preventDefault(); open(); return; }
        if (e.target.id !== 'bb-command-text') return;
        if (e.key === 'ArrowDown' || e.key === 'ArrowUp') {
            e.preventDefault();
            if (shown.length) { at = (at + (e.key === 'ArrowDown' ? 1 : shown.length - 1)) % shown.length; draw(); }
        } else if (e.key === 'Enter') { e.preventDefault(); choose(at); }
    });
    document.addEventListener('input', function (e) { if (e.target.id === 'bb-command-text') refresh(); });
    document.addEventListener('click', function (e) {
        if (!(e.target instanceof Element)) return;
        if (e.target.closest('[data-open-commands]')) open();
        else if (e.target.id === 'bb-commands') box().close();
    });
})();
