window.bbUi = {
    scrollIntoView: function (id) {
        var el = document.getElementById(id);
        if (el) el.scrollIntoView({ behavior: 'smooth', block: 'nearest' });
    },
    // Focus a field and select its text, so a barcode scan replaces a suggested value.
    focusSelect: function (id, preventScroll) {
        var el = document.getElementById(id);
        if (!el) return;
        el.focus({ preventScroll: !!preventScroll });
        if (el.select) el.select();
    },
    // Live refresh waits while nobody is looking or something typed is not saved yet.
    canRefresh: function () { return !document.hidden && !bbUnsaved.any(); },
    confirmLeave: function () {
        return !bbUnsaved.any() || window.confirm('You have entries that are not saved. Leave this page and lose them?');
    }
};

// Tracks typing in editors (every editor card carries data-scroll-on-show, others data-unsaved).
// Pressing a save button clears the mark; an error shown afterwards puts it back.
var bbUnsaved = (function () {
    var scope = '[data-scroll-on-show], [data-unsaved]';
    var dirty = new Set();
    var saving = new Map();
    function owner(node) { return node instanceof Element ? node.closest(scope) : null; }
    function mark(e) {
        // Only real typing counts, not values a script fills in.
        if (!e.isTrusted || !e.target.matches('input, select, textarea') || e.target.type === 'search') return;
        var el = owner(e.target);
        if (el) dirty.add(el);
    }
    document.addEventListener('input', mark, true);
    document.addEventListener('change', mark, true);
    function save(el) {
        if (el && dirty.delete(el)) saving.set(el, Date.now());
    }
    document.addEventListener('click', function (e) {
        var button = e.target instanceof Element ? e.target.closest('button, a.btn') : null;
        if (button && !button.disabled && button.matches('.btn-primary, .btn-danger, [type=submit], [data-saves]')) save(owner(button));
        else if (button && /^(cancel|close|discard)/i.test(button.textContent.trim())) dirty.delete(owner(button));
    }, true);
    document.addEventListener('submit', function (e) { save(owner(e.target)); }, true);
    window.addEventListener('beforeunload', function (e) {
        if (api.any()) e.preventDefault();
    });
    var api = {
        any: function () {
            dirty.forEach(function (el) { if (!el.isConnected) dirty.delete(el); });
            return dirty.size > 0;
        },
        failed: function () {
            saving.forEach(function (at, el) {
                if (el.isConnected && Date.now() - at < 15000) dirty.add(el);
            });
            saving.clear();
        }
    };
    return api;
})();

// Keyboard shortcuts. "g" then a letter follows the matching menu link, so a screen the
// signed-in user has no link for is never opened this way.
(function () {
    var go = { d: '', a: 'alerts', p: 'patients', t: 'test-worklist', n: 'inventory', c: 'compatibility',
               i: 'issuing', r: 'reactions', s: 'supervisor', h: 'handoff', l: 'printing' };
    var waiting = 0;
    document.addEventListener('keydown', function (e) {
        var t = e.target;
        if (e.ctrlKey || e.altKey || e.metaKey || e.repeat) return;
        if (t instanceof Element && t.closest('input, select, textarea, [contenteditable=true]')) return;
        if (document.querySelector('dialog[open], [role=dialog]')) return;
        if (e.key === '/') {
            var box = document.getElementById('bb-record-search');
            if (box) { e.preventDefault(); box.focus(); }
        } else if (e.key === '?') {
            var help = document.getElementById('bb-shortcuts');
            if (help) { e.preventDefault(); help.showModal(); }
        } else if (e.key === 'g') {
            waiting = Date.now();
            return;
        } else if (waiting && Date.now() - waiting < 1500 && Object.hasOwn(go, e.key)) {
            var link = document.querySelector('.bb-nav a[href="' + go[e.key] + '"]');
            if (link) { e.preventDefault(); link.click(); }
        }
        waiting = 0;
    });
    document.addEventListener('click', function (e) {
        if (!(e.target instanceof Element)) return;
        if (e.target.closest('[data-open-shortcuts]')) document.getElementById('bb-shortcuts')?.showModal();
        if (e.target.closest('[data-close-dialog]')) e.target.closest('dialog')?.close();
    });
})();

// Bring newly shown editors and new error messages into view. Without this, a "New..."
// form opened below a long table, or a save error rendered at the top of the page,
// appears off-screen and the click looks like it did nothing.
(function () {
    function offScreen(el) {
        var r = el.getBoundingClientRect();
        return r.top < 0 || r.top > window.innerHeight - 40;
    }

    function check(node) {
        if (!(node instanceof Element)) return;
        var target = null;
        if (node.matches('[data-scroll-on-show], .alert-danger')) target = node;
        else target = node.querySelector('[data-scroll-on-show], .alert-danger');
        if (node.matches('.alert-danger') || node.querySelector('.alert-danger')) bbUnsaved.failed();
        if (target && offScreen(target)) {
            target.scrollIntoView({ behavior: 'smooth', block: target.hasAttribute('data-scroll-on-show') ? 'start' : 'center' });
        }
    }

    function start() {
        new MutationObserver(function (mutations) {
            for (var i = 0; i < mutations.length; i++) {
                var added = mutations[i].addedNodes;
                for (var j = 0; j < added.length; j++) check(added[j]);
            }
        }).observe(document.body, { childList: true, subtree: true });
    }

    if (document.body) start();
    else document.addEventListener('DOMContentLoaded', start);
})();
