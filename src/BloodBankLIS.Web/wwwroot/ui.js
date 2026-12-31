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
        if (!bbUnsaved.any()) return true;
        return bbConfirm.ask({ question: 'You have entries that are not saved. Leave this page and lose them?', yes: 'Leave and lose them', no: 'Stay here' }).then(function (leave) {
            if (leave) { bbUnsaved.forget(); bbDrafts.drop(); }
            return leave;
        });
    },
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
        cards: function () { return api.any() ? Array.from(dirty) : []; },
        add: function (el) { dirty.add(el.closest(scope) || el); },
        // A save that has not been answered yet.
        saving: function () {
            saving.forEach(function (at, el) { if (!el.isConnected || Date.now() - at > 15000) saving.delete(el); });
            return saving.size > 0;
        },
        forget: function () { dirty.clear(); saving.clear(); },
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
        if (e.key === '?') {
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
        var opener = e.target.closest('[data-open-dialog]');
        if (opener) document.getElementById(opener.dataset.openDialog)?.showModal();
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

// Sort and export for every ordinary list. A list with more than one heading row, spanning cells
// that are not a detail row, or data-no-sort is left alone. Sorting moves the rows already on the
// screen; it asks the server for nothing and changes no record.
window.bbTables = (function () {
    var host = null;
    var sorted = new Map(); // table -> { cell, dir, original }
    var watcher = new MutationObserver(function () { schedule(); });
    var pending = 0;

    function text(cell) {
        if (!cell) return '';
        var copy = cell.cloneNode(true);
        copy.querySelectorAll('button, .row-actions-bar, script').forEach(function (n) { n.remove(); });
        // Values typed or chosen live in properties, which a copy does not carry.
        var live = cell.querySelectorAll('input, select, textarea'), cloned = copy.querySelectorAll('input, select, textarea');
        cloned.forEach(function (n, i) {
            var from = live[i];
            var value = from.type === 'checkbox' || from.type === 'radio' ? (from.checked ? 'Yes' : 'No')
                : from.type === 'password' || from.type === 'file' ? '' : from.tagName === 'SELECT' ? (from.selectedOptions[0]?.textContent || '') : from.value;
            n.replaceWith(document.createTextNode(' ' + value + ' '));
        });
        copy.querySelectorAll('.sub, div, p, br, li').forEach(function (n) { n.before(' '); });
        return copy.textContent.replace(/\s+/g, ' ').trim();
    }

    // One group is a row and any detail rows under it, or a whole tbody when a list has one per record.
    function groups(table) {
        if (table.tBodies.length > 1) return Array.from(table.tBodies).map(function (b) { return { parent: table, nodes: [b], row: b.rows[0] }; });
        var body = table.tBodies[0], list = [];
        if (!body) return list;
        Array.from(body.rows).forEach(function (row) {
            var detail = row.cells.length === 1 && row.cells[0].colSpan > 1;
            if (detail && list.length) list[list.length - 1].nodes.push(row);
            else list.push({ parent: body, nodes: [row], row: row });
        });
        return list;
    }

    function headings(table) {
        if (!table.tHead || table.tHead.rows.length !== 1 || table.closest('[data-no-sort]')) return null;
        var cells = Array.from(table.tHead.rows[0].cells);
        return cells.some(function (c) { return c.colSpan > 1 || c.rowSpan > 1; }) ? null : cells;
    }

    function sortable(cell) { return cell.textContent.trim() !== '' && !cell.querySelector('button, input, select, a'); }

    // The place for list tools, under the last row. Null for a list inside a list or one with a caption of its own.
    function tools(table) {
        if (table.parentElement.closest('table')) return null;
        if (table.caption) return table.caption.matches('.bb-table-tools') ? table.caption : null;
        var caption = table.createCaption();
        caption.className = 'no-print bb-table-tools';
        return caption;
    }

    function prepare(table) {
        var cells = headings(table);
        if (!cells) return;
        cells.forEach(function (cell) {
            if (!sortable(cell) || cell.classList.contains('bb-sortable')) return;
            cell.classList.add('bb-sortable');
            cell.tabIndex = 0;
            cell.title = 'Sort the rows shown by ' + cell.textContent.trim();
        });
        if (host && !table.querySelector(':scope > caption [data-save-csv]') && tools(table)) {
            var caption = tools(table), button = document.createElement('button');
            button.setAttribute('data-save-csv', '');
            button.type = 'button';
            button.className = 'btn btn-ghost btn-sm';
            button.textContent = 'Save as CSV';
            button.title = 'Save the rows shown to a spreadsheet file';
            button.addEventListener('click', function () { save(table, button); });
            caption.append(button);
        }
    }

    var number = /^[+-]?\d+(\.\d+)?$/;
    function compare(a, b) {
        if (number.test(a) && number.test(b)) return Number(a) - Number(b);
        return a.localeCompare(b, undefined, { numeric: true, sensitivity: 'base' });
    }

    function place(list) {
        var body = list[0].parent;
        list.forEach(function (g) { g.nodes.forEach(function (n) { body.appendChild(n); }); });
    }

    function apply(table) {
        var state = sorted.get(table);
        if (!table.isConnected) { sorted.delete(table); return; }
        // A row being typed in stays where it is.
        if (table.contains(document.activeElement) && document.activeElement.closest('tbody')) return;
        var list = groups(table);
        if (!list.length) return;
        var keyed = list.map(function (g, i) { return { g: g, i: i, key: text(g.row?.cells[state.cell.cellIndex]) }; });
        keyed.sort(function (x, y) {
            var ex = x.key === '' || x.key === '\u2014', ey = y.key === '' || y.key === '\u2014';
            if (ex || ey) return ex === ey ? x.i - y.i : ex ? 1 : -1;
            return (state.dir * compare(x.key, y.key)) || x.i - y.i;
        });
        if (keyed.some(function (k, i) { return k.i !== i; })) place(keyed.map(function (k) { return k.g; }));
    }

    function schedule() {
        if (pending) return;
        pending = requestAnimationFrame(function () {
            pending = 0;
            watcher.disconnect();
            Array.from(sorted.keys()).forEach(function (t) { if (sorted.get(t).dir) apply(t); });
            watch();
        });
    }

    function watch() {
        sorted.forEach(function (state, table) { if (state.dir && table.isConnected) watcher.observe(table, { childList: true, subtree: true, characterData: true }); });
    }

    function sortBy(cell) {
        var table = cell.closest('table'), state = sorted.get(table);
        watcher.disconnect();
        if (!state) sorted.set(table, state = { cell: null, dir: 0, original: new Map(groups(table).map(function (g, i) { return [g.nodes[0], i]; })) });
        if (state.cell !== cell) { state.cell = cell; state.dir = 1; }
        else state.dir = state.dir === 1 ? -1 : 0;
        Array.from(cell.parentElement.cells).forEach(function (c) { c.removeAttribute('aria-sort'); });
        if (state.dir) {
            cell.setAttribute('aria-sort', state.dir === 1 ? 'ascending' : 'descending');
            apply(table);
        } else {
            // Back to the page's own order. A row that arrived since goes first, so new work is not hidden at the end.
            var list = groups(table);
            if (list.length) place(list.map(function (g, i) { return { g: g, at: state.original.has(g.nodes[0]) ? state.original.get(g.nodes[0]) : -1, i: i }; })
                .sort(function (x, y) { return x.at - y.at || x.i - y.i; }).map(function (x) { return x.g; }));
            sorted.delete(table);
        }
        watch();
    }

    // The same protection the server uses: a cell a spreadsheet would run as a formula gets an apostrophe.
    function csv(value) {
        if (/^[=+\-@\t\r]/.test(value) && !number.test(value)) value = "'" + value;
        return /[",\r\n]/.test(value) ? '"' + value.replace(/"/g, '""') + '"' : value;
    }

    async function save(table, button) {
        var cells = Array.from(table.tHead.rows[0].cells);
        var keep = cells.map(function (c, i) { return i; }).filter(function (i) { return cells[i].textContent.trim() !== '' && !cells[i].hasAttribute('data-col-off'); });
        var rows = groups(table).map(function (g) { return keep.map(function (i) { return text(g.row?.cells[i]); }); });
        var names = keep.map(function (i) { return text(cells[i]); });
        button.disabled = true;
        try {
            var problem = await host.invokeMethodAsync('RecordExportAsync', location.pathname, names.join(', '), rows.length);
            if (problem) { window.alert(problem); return; }
        } catch (e) {
            window.alert('The file was not saved because the export could not be recorded. Try again.');
            return;
        } finally { button.disabled = false; }
        var lines = [names].concat(rows).map(function (r) { return r.map(csv).join(','); }).join('\r\n') + '\r\n';
        var link = document.createElement('a');
        link.href = URL.createObjectURL(new Blob(['\ufeff' + lines], { type: 'text/csv;charset=utf-8' }));
        link.download = (location.pathname.replace(/^\/|\/$/g, '').replace(/[^a-z0-9]+/gi, '-') || 'dashboard') + '.csv';
        link.click();
        setTimeout(function () { URL.revokeObjectURL(link.href); }, 10000);
    }

    function find(node) {
        if (!(node instanceof Element)) return;
        if (node.matches('table.bb')) prepare(node);
        else node.querySelectorAll('table.bb').forEach(prepare);
        var owner = node.closest('table.bb');
        if (owner && node.closest('thead')) prepare(owner);
    }

    function start() {
        find(document.body);
        new MutationObserver(function (changes) { changes.forEach(function (c) { c.addedNodes.forEach(find); }); }).observe(document.body, { childList: true, subtree: true });
        document.addEventListener('click', function (e) {
            var cell = e.target instanceof Element && e.target.closest('th.bb-sortable');
            if (cell) sortBy(cell);
        });
        document.addEventListener('keydown', function (e) {
            if ((e.key === 'Enter' || e.key === ' ') && e.target instanceof Element && e.target.matches('th.bb-sortable')) { e.preventDefault(); sortBy(e.target); }
        });
    }
    if (document.body) start();
    else document.addEventListener('DOMContentLoaded', start);

    return {
        // Set only for someone who may run reports. Without it no list offers a file.
        setHost: function (reference) {
            host = reference;
            if (host) find(document.body);
            else document.querySelectorAll('[data-save-csv]').forEach(function (n) { n.remove(); });
        },
        tools: tools
    };
})();

// A tone and a colored frame after a scan, so the person need not look up from the bag.
// The message on the page always says the same thing in words.
window.bbScan = {
    signal: function (kind) {
        var mode = document.documentElement.getAttribute('data-scan') || 'sound';
        if (mode === 'off') return;
        document.querySelector('.bb-scan-flash')?.remove();
        var frame = document.createElement('div');
        frame.className = 'bb-scan-flash ' + kind;
        frame.setAttribute('aria-hidden', 'true');
        document.body.append(frame);
        setTimeout(function () { frame.remove(); }, kind === 'ok' ? 600 : 1500);
        if (mode === 'sound') this.play(kind);
    },
    play: function (kind) {
        try {
            var ctx = this.audio || (this.audio = new AudioContext());
            ctx.resume();
            // One high note when it is right; two low notes when it is not.
            (kind === 'ok' ? [[880, 0, .12]] : [[220, 0, .18], [180, .24, .3]]).forEach(function (n) {
                var tone = ctx.createOscillator(), volume = ctx.createGain(), at = ctx.currentTime + n[1];
                tone.frequency.value = n[0];
                tone.type = kind === 'ok' ? 'sine' : 'square';
                volume.gain.setValueAtTime(.15, at);
                volume.gain.exponentialRampToValueAtTime(.001, at + n[2]);
                tone.connect(volume).connect(ctx.destination);
                tone.start(at);
                tone.stop(at + n[2]);
            });
        } catch (e) { /* no sound device; the color and the message still show */ }
    }
};

// On a tablet the menu slides over the page instead of taking a third of it.
document.addEventListener('click', function (e) {
    if (!(e.target instanceof Element)) return;
    var shell = document.querySelector('.bb-shell');
    if (!shell) return;
    if (e.target.closest('[data-toggle-menu]')) shell.toggleAttribute('data-menu-open');
    else if (e.target.closest('.bb-nav a') || !e.target.closest('.bb-sidebar')) shell.removeAttribute('data-menu-open');
});
document.addEventListener('keydown', function (e) { if (e.key === 'Escape') document.querySelector('.bb-shell')?.removeAttribute('data-menu-open'); });

// Screen lock. Counts minutes without a key, click, touch, or scroll in this window.
window.bbIdle = (function () {
    var host = null, limit = 0, last = Date.now(), timer = 0;
    ['pointerdown', 'pointermove', 'keydown', 'wheel', 'touchstart'].forEach(function (name) {
        document.addEventListener(name, function () { last = Date.now(); }, { capture: true, passive: true });
    });
    return {
        start: function (dotnet, minutes) {
            host = dotnet; limit = minutes * 60000; last = Date.now();
            clearInterval(timer);
            if (limit > 0) timer = setInterval(function () {
                if (Date.now() - last < limit) return;
                last = Date.now();
                host.invokeMethodAsync('LockAsync').catch(function () { });
            }, 5000);
        },
        // An open window from <dialog> would sit above the cover.
        cover: function (id) {
            document.querySelectorAll('dialog[open]').forEach(function (d) { d.close(); });
            document.getElementById(id)?.focus();
        },
        forget: function () { bbUnsaved.forget(); }
    };
})();

// Ties the caption of a field to its box, so a screen reader says it and a click on it goes to the box.
// Pages write <div class="field"><label>Name</label><input></div>; Blazor may replace the box later, so this looks again.
(function () {
    var next = 0, waiting = false;
    function tie() {
        waiting = false;
        document.querySelectorAll('.field > label').forEach(function (label) {
            if (label.htmlFor && !label.dataset.tied) return;
            if (label.querySelector('input, select, textarea')) return;
            var box = null;
            for (var e = label.nextElementSibling; e && !box && e.tagName !== 'LABEL'; e = e.nextElementSibling)
                box = e.matches('input, select, textarea') ? e : e.querySelector('input, select, textarea');
            if (!box) { if (label.dataset.tied) label.removeAttribute('for'); return; }
            if (!box.id) box.id = 'field-' + (++next);
            if (label.htmlFor !== box.id) { label.htmlFor = box.id; label.dataset.tied = '1'; }
        });
    }
    function start() {
        tie();
        new MutationObserver(function () { if (!waiting) { waiting = true; requestAnimationFrame(tie); } }).observe(document.body, { childList: true, subtree: true });
    }
    if (document.body) start(); else document.addEventListener('DOMContentLoaded', start);
})();

// Enter moves to the next step. Inside a [data-enter-flow] container, Enter in an input marked
// [data-enter-step] focuses the next visible, enabled step, so a wristband or unit scan (which ends with
// Enter) flows into the next field instead of submitting. After the last step, focus goes to the
// container itself and NEVER to a button: the next scan's Enter must not issue, receive, or document
// anything. The action stays a deliberate click (or Tab then Enter).
(function () {
    function usable(el) {
        return !el.disabled && !el.readOnly && el.offsetParent !== null;
    }

    document.addEventListener('keydown', function (e) {
        if (e.key !== 'Enter' || e.isComposing || e.shiftKey || e.ctrlKey || e.altKey || e.metaKey) return;
        var el = e.target;
        if (!(el instanceof HTMLInputElement) || !el.hasAttribute('data-enter-step')) return;
        var flow = el.closest('[data-enter-flow]');
        if (!flow) return;

        e.preventDefault();
        var steps = Array.prototype.filter.call(flow.querySelectorAll('input[data-enter-step]'), usable);
        var next = steps[steps.indexOf(el) + 1];
        // Moving focus blurs this field, which fires its change event, so change-bound lookups still run.
        if (next) {
            next.focus();
            if (next.select) next.select();
            return;
        }

        if (!flow.hasAttribute('tabindex')) flow.setAttribute('tabindex', '-1');
        flow.focus({ preventScroll: true });
        flow.classList.add('bb-enter-done');
        setTimeout(function () { flow.classList.remove('bb-enter-done'); }, 1600);
    }, true);
})();

// "?" (outside a text field) shows the keyboard shortcuts; Esc or "?" closes them.
(function () {
    var rows = [
        ['/', 'Focus the find box (also Ctrl+K)'],
        ['Enter', 'In the find box: open the record, or list matches'],
        ['↑ ↓, Enter', 'Choose a match in the find box list'],
        ['Esc', 'Close the find box list or this panel'],
        ['Enter (issue, ward receipt, bedside)', 'Move to the next identifier or unit-label field. After the last field, focus returns to the form; Issue, Receive, and Document are never pressed by Enter alone'],
        ['J / K (test worklist)', 'Open the next or previous test and put the cursor in its first field. Nothing is saved or verified by a shortcut'],
        ['?', 'Show or hide this panel']
    ];
    var panel = null;

    function typing(t) {
        return t && (t.isContentEditable || ['INPUT', 'TEXTAREA', 'SELECT'].indexOf(t.tagName) >= 0);
    }

    function close() {
        if (panel) { panel.remove(); panel = null; }
    }

    function open() {
        panel = document.createElement('div');
        panel.className = 'bb-dialog-backdrop bb-shortcuts';
        var box = document.createElement('div');
        box.className = 'bb-dialog';
        box.setAttribute('role', 'dialog');
        box.setAttribute('aria-modal', 'true');
        box.setAttribute('aria-label', 'Keyboard shortcuts');
        box.style.width = 'min(560px, 100%)';
        var h = document.createElement('h3');
        h.textContent = 'Keyboard shortcuts';
        box.appendChild(h);
        var table = document.createElement('table');
        table.className = 'table';
        rows.forEach(function (r) {
            var tr = document.createElement('tr');
            var k = document.createElement('td');
            var kbd = document.createElement('kbd');
            kbd.textContent = r[0];
            k.appendChild(kbd);
            var d = document.createElement('td');
            d.textContent = r[1];
            tr.appendChild(k);
            tr.appendChild(d);
            table.appendChild(tr);
        });
        box.appendChild(table);
        var btn = document.createElement('button');
        btn.type = 'button';
        btn.className = 'btn btn-secondary btn-sm';
        btn.textContent = 'Close';
        btn.addEventListener('click', close);
        box.appendChild(btn);
        panel.appendChild(box);
        panel.addEventListener('click', function (e) { if (e.target === panel) close(); });
        document.body.appendChild(panel);
        btn.focus();
    }

    document.addEventListener('keydown', function (e) {
        if (e.key === 'Escape' && panel) { close(); return; }
        if (e.key !== '?' || e.ctrlKey || e.altKey || e.metaKey || typing(e.target)) return;
        e.preventDefault();
        if (panel) close(); else open();
    });
})();

// Test worklist: J opens the next test and K the previous one (outside a text field), as clicking the row's own
// Enter/Hide button would, then puts the cursor in the first result field of the opened entry. Only [data-bench-toggle]
// buttons are ever clicked: saving and verifying stay deliberate clicks.
(function () {
    function typing(t) {
        return t && (t.isContentEditable || ['INPUT', 'TEXTAREA', 'SELECT'].indexOf(t.tagName) >= 0);
    }

    document.addEventListener('keydown', function (e) {
        var key = (e.key || '').toLowerCase();
        if ((key !== 'j' && key !== 'k') || e.ctrlKey || e.altKey || e.metaKey || typing(e.target)) return;
        var toggles = Array.prototype.slice.call(document.querySelectorAll('button[data-bench-toggle]'))
            .filter(function (b) { return !b.disabled && b.offsetParent !== null; });
        if (toggles.length === 0) return;
        e.preventDefault();
        var open = toggles.findIndex(function (b) { return b.getAttribute('data-bench-open') === 'true'; });
        var target = open < 0
            ? (key === 'j' ? 0 : toggles.length - 1)
            : open + (key === 'j' ? 1 : -1);
        if (target < 0 || target >= toggles.length) return;
        toggles[target].click();
        toggles[target].closest('tr').scrollIntoView({ block: 'nearest' });
        // Blazor renders the entry row after the click; then the first usable field takes the cursor.
        setTimeout(function () {
            var entry = document.querySelector('[data-bench-entry]');
            if (!entry) return;
            // The result panel's first field, not the line comment editor above it.
            function usable(f) { return !f.disabled && !f.readOnly && f.offsetParent !== null && f.type !== 'hidden'; }
            var result = entry.querySelector('[data-bench-result]') || entry;
            var field = Array.prototype.find.call(result.querySelectorAll('input, select, textarea'), usable);
            if (field) field.focus();
        }, 150);
    });
})();
