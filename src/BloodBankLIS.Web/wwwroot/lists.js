// Tools for every list: choose columns, cards on a phone, "in 5 h", a More menu for row buttons, and a side preview.
// Nothing here changes a record.

window.bbLists = (function () {
    var host = null, choices = {}, zone = null, wall = null;

    function own(table) { return !table.parentElement.closest('table'); }
    function words(node) { return node.textContent.replace(/\s+/g, ' ').trim(); }
    function rowsOf(table) { return Array.from(table.tBodies).flatMap(function (b) { return Array.from(b.rows); }); }
    function wide(row) { return row.cells.length === 1; }

    // ---- Columns -------------------------------------------------------------------------------------------------
    // A heading and the cells under it always move and hide together. Columns a person needs for a safe decision stay on.
    var needed = /alert|antibod|requirement|abo|rh\b|type|status|result|expir|problem|warning|severity|notice|hold|due|exm|antigen|crossmatch|compat/i;
    var before = new WeakMap(); // cell -> its place in the page's own order

    // The row's cells in the page's own order. A cell the page added since stands before the cell it was put in front of.
    function original(row) {
        var cells = Array.from(row.cells), known = cells.filter(function (c) { return before.has(c); });
        if (known.length !== cells.length || cells.some(function (c) { return before.get(c) >= cells.length; })) {
            if (known.length) {
                var groups = [], loose = [];
                cells.forEach(function (c) { if (before.has(c)) { groups.push({ at: before.get(c), cells: loose.concat(c) }); loose = []; } else loose.push(c); });
                groups.sort(function (a, b) { return a.at - b.at; });
                cells = groups.flatMap(function (g) { return g.cells; }).concat(loose);
            }
            cells.forEach(function (c, i) { before.set(c, i); });
            return cells;
        }
        return cells.sort(function (a, b) { return before.get(a) - before.get(b); });
    }

    function plain(table) {
        var head = table.tHead;
        if (!own(table) || !head || head.rows.length !== 1 || table.tFoot) return false;
        var n = head.rows[0].cells.length;
        return Array.from(head.rows[0].cells).every(function (c) { return c.colSpan === 1 && c.rowSpan === 1; })
            && rowsOf(table).every(function (r) { return wide(r) || (r.cells.length === n && Array.from(r.cells).every(function (c) { return c.colSpan === 1 && c.rowSpan === 1; })); });
    }

    function keyOf(names) { return location.pathname.replace(/\d+/g, '#') + '|' + names.filter(Boolean).slice(0, 3).join('/').slice(0, 60) + '|' + names.length; }

    function plan(names, choice) {
        var first = names.findIndex(Boolean), free = names.map(function (n, i) { return i; }).filter(function (i) { return names[i] && i !== first; });
        var wanted = (choice.o || []).map(function (n) { return names.indexOf(n); }).filter(function (i) { return free.indexOf(i) >= 0; });
        wanted = wanted.concat(free.filter(function (i) { return wanted.indexOf(i) < 0; }));
        var order = names.map(function (n, i) { return free.indexOf(i) >= 0 ? wanted.shift() : i; });
        var off = names.map(function (n, i) { return i !== first && !needed.test(n) && (choice.h || []).indexOf(n) >= 0; });
        return { order: order, off: off, first: first };
    }

    function arrange(row, p) {
        var cells = original(row), now = Array.from(row.cells);
        var want = p ? p.order.map(function (i) { return cells[i]; }) : cells;
        if (want.some(function (c, i) { return c !== now[i]; })) want.forEach(function (c) { row.appendChild(c); });
        cells.forEach(function (c, i) { var off = !!p && p.off[i]; if (c.hasAttribute('data-col-off') !== off) c.toggleAttribute('data-col-off', off); });
    }

    var moved = new Set();
    function settle(table) {
        if (!table.tHead || !own(table)) return;
        var ok = plain(table), names = ok ? original(table.tHead.rows[0]).map(words) : null, choice = ok ? choices[keyOf(names)] : null;
        if (!choice && !moved.has(table)) return;
        var p = choice ? plan(names, choice) : null;
        if (p) moved.add(table); else moved.delete(table);
        [table.tHead.rows[0]].concat(rowsOf(table)).forEach(function (r) { if (!wide(r)) arrange(r, p); });
    }

    // Runs before the page is drawn, so a new row is never seen in another order than its headings.
    new MutationObserver(function (all) {
        if (!Object.keys(choices).length && !moved.size) return;
        var tables = new Set();
        all.forEach(function (m) {
            var t = m.target instanceof Element ? m.target.closest('table.bb') : null;
            if (t) tables.add(t);
            m.addedNodes.forEach(function (n) { if (n instanceof Element) { if (n.matches('table.bb')) tables.add(n); n.querySelectorAll('table.bb').forEach(function (x) { tables.add(x); }); } });
        });
        tables.forEach(settle);
    }).observe(document.body, { childList: true, subtree: true });

    function choose(table) {
        var names = original(table.tHead.rows[0]).map(words), key = keyOf(names), saved = choices[key], choice = saved || {}, p = plan(names, choice);
        var box = document.createElement('dialog'), title = document.createElement('h2'), help = document.createElement('p'), list = document.createElement('ul'), row = document.createElement('div');
        box.className = 'bb-confirm bb-columns'; box.setAttribute('aria-labelledby', 'bb-columns-title');
        title.id = 'bb-columns-title'; title.textContent = 'Columns of this list';
        help.className = 'muted'; help.textContent = 'Only your own view changes. Columns needed for safe decisions cannot be turned off.';
        var items = p.order.filter(function (i) { return names[i]; }).map(function (i) { return { i: i, on: !p.off[i] }; });

        function use() {
            choices[key] = { o: items.slice(1).map(function (x) { return names[x.i]; }), h: items.filter(function (x) { return !x.on; }).map(function (x) { return names[x.i]; }) };
            settle(table);
        }
        function draw(focus) {
            list.replaceChildren.apply(list, items.map(function (x, at) {
                var li = document.createElement('li'), label = document.createElement('label'), check = document.createElement('input');
                check.type = 'checkbox'; check.checked = x.on; check.disabled = at === 0 || needed.test(names[x.i]);
                check.addEventListener('change', function () { x.on = check.checked; use(); });
                label.append(check, ' ' + names[x.i]); li.append(label);
                [['Up', -1], ['Down', 1]].forEach(function (d) {
                    var b = document.createElement('button');
                    b.type = 'button'; b.className = 'btn btn-ghost btn-sm'; b.textContent = d[0]; b.setAttribute('aria-label', 'Move ' + names[x.i] + ' ' + d[0].toLowerCase());
                    b.disabled = at === 0 || at + d[1] < 1 || at + d[1] >= items.length;
                    b.addEventListener('click', function () { items.splice(at, 1); items.splice(at + d[1], 0, x); use(); draw(b.getAttribute('aria-label')); });
                    li.append(b);
                });
                return li;
            }));
            if (focus) (Array.from(list.querySelectorAll('button')).find(function (b) { return b.getAttribute('aria-label') === focus && !b.disabled; }) || list.querySelector('input:not(:disabled)'))?.focus();
        }
        draw();
        function button(text, look, act) { var b = document.createElement('button'); b.type = 'button'; b.className = 'btn ' + look; b.textContent = text; b.addEventListener('click', act); return b; }
        row.className = 'bb-confirm-buttons';
        row.append(button('Use the usual columns', 'btn-ghost', function () { delete choices[key]; settle(table); box.close(); }), button('Done', 'btn-primary', function () { box.close(); }));
        box.append(title, help, list, row);
        box.addEventListener('close', function () {
            box.remove(); bbPage.schedule();
            if (host) host.invokeMethodAsync('SaveColumnsAsync', JSON.stringify(choices)).catch(function () { });
        });
        document.body.append(box); box.showModal();
    }

    function columnButtons() {
        document.querySelectorAll('.bb-content table.bb').forEach(function (table) {
            var can = host && plain(table) && Array.from(table.tHead.rows[0].cells).filter(words).length >= 5 && !table.closest('[data-no-columns], dialog');
            var b = table.querySelector(':scope > caption > [data-columns]');
            if (!can) { if (b) b.remove(); return; }
            var caption = bbTables.tools(table);
            if (!caption) return;
            if (!b) {
                b = document.createElement('button');
                b.type = 'button'; b.className = 'btn btn-ghost btn-sm'; b.setAttribute('data-columns', ''); b.title = 'Choose and order the columns of this list';
                b.addEventListener('click', function () { choose(table); });
                caption.prepend(b);
            }
            var off = table.tHead.querySelectorAll('[data-col-off]').length, text = off ? 'Columns (' + off + ' hidden)' : 'Columns';
            if (b.textContent !== text) b.textContent = text;
        });
    }

    // ---- Cards on a phone or a small tablet ----------------------------------------------------------------------
    var small = matchMedia('(max-width: 760px)');
    function cards() {
        document.querySelectorAll('.bb-content table.bb').forEach(function (table) {
            var on = small.matches && plain(table) && table.tHead.rows[0].cells.length >= 3 && !table.querySelector('th.antigen') && !table.closest('[data-no-cards]');
            if (table.hasAttribute('data-cards') !== on) table.toggleAttribute('data-cards', on);
            if (!on) return;
            var names = Array.from(table.tHead.rows[0].cells).map(words);
            rowsOf(table).forEach(function (r) {
                if (!wide(r)) Array.from(r.cells).forEach(function (c, i) { if (c.getAttribute('data-label') !== names[i]) c.setAttribute('data-label', names[i]); });
            });
        });
    }
    small.addEventListener('change', function () { bbPage.schedule(); });

    // ---- "in 5 h", "2 d ago" -------------------------------------------------------------------------------------
    // Every time on screen is facility time, so the difference is worked out with the server's clock and zone.
    var stamp = /^(\d{4})-(\d\d)-(\d\d) (\d\d):(\d\d)$/, ends = /due|expir|needed|by$|deadline/i, over = /\b(done|closed|completed|returned|transfused|cancelled|canceled|received|resolved|finished|discarded)\b/i;
    function offset(ms) {
        var p = {}; wall.formatToParts(ms).forEach(function (x) { p[x.type] = Number(x.value); });
        return Date.UTC(p.year, p.month - 1, p.day, p.hour, p.minute, p.second) - Math.floor(ms / 1000) * 1000;
    }
    function difference(minutes) {
        var m = Math.abs(minutes), text = m < 60 ? m + ' min' : m < 48 * 60 ? Math.round(m / 60) + ' h' : Math.round(m / 1440) + ' d';
        return m < 1 ? 'now' : minutes > 0 ? 'in ' + text : text + ' ago';
    }
    function relative() {
        var clock = document.querySelector('[data-facility-now]');
        if (!clock) return;
        if (zone !== clock.dataset.facilityZone) {
            zone = clock.dataset.facilityZone;
            try { wall = new Intl.DateTimeFormat('en-US', { timeZone: zone, hourCycle: 'h23', year: 'numeric', month: 'numeric', day: 'numeric', hour: 'numeric', minute: 'numeric', second: 'numeric' }); } catch (e) { wall = null; }
        }
        if (!wall) return;
        var now = Number(clock.dataset.facilityNow);
        document.querySelectorAll('.bb-content table.bb tbody td, .bb-content table.bb tbody td :is(span, div, strong)').forEach(function (n) {
            var own = n.childElementCount === 0 && n.textContent.length < 40 ? n.textContent.trim() : '', m = stamp.exec(own), text = '', late = false;
            if (n.tagName === 'TD') { var day = /^\d{4}-\d\d-\d\d$/.test(own); if (n.hasAttribute('data-day') !== day) n.toggleAttribute('data-day', day); }
            if (m) {
                var guess = Date.UTC(m[1], m[2] - 1, m[3], m[4], m[5]), at = guess - offset(guess);
                at = guess - offset(at);
                var minutes = Math.round((at - now) / 60000), cell = n.closest('td'), head = cell.closest('table').tHead?.rows[0]?.cells[cell.cellIndex];
                if (Math.abs(minutes) < 90 * 1440) {
                    text = difference(minutes);
                    late = minutes < 0 && !!head && ends.test(words(head)) && !over.test(words(cell.parentElement));
                }
            }
            if ((n.getAttribute('data-rel') || '') !== text) { if (text) n.setAttribute('data-rel', text); else n.removeAttribute('data-rel'); }
            if (n.hasAttribute('data-rel-late') !== late) n.toggleAttribute('data-rel-late', late);
        });
    }
    setInterval(function () { bbPage.schedule(); }, 30000);

    // ---- More menu for row buttons -------------------------------------------------------------------------------
    var menu = null, menuFor = null;
    function closeMenu(back) {
        if (!menu) return;
        var b = menuFor; menu.remove(); menu = menuFor = null;
        if (b) { b.setAttribute('aria-expanded', 'false'); if (back && b.isConnected) b.focus(); }
    }
    function openMenu(b) {
        closeMenu(false);
        menuFor = b; b.setAttribute('aria-expanded', 'true');
        menu = document.createElement('div'); menu.className = 'bb-more-menu'; menu.setAttribute('role', 'menu');
        Array.from(b.parentElement.querySelectorAll('[data-in-more]')).forEach(function (hidden) {
            var i = document.createElement('button');
            i.type = 'button'; i.setAttribute('role', 'menuitem'); i.textContent = words(hidden) || hidden.getAttribute('aria-label');
            i.title = hidden.title; i.disabled = hidden.disabled === true;
            i.addEventListener('click', function () { closeMenu(true); hidden.click(); });
            menu.append(i);
        });
        document.body.append(menu);
        var r = b.getBoundingClientRect(), h = menu.offsetHeight;
        menu.style.left = Math.max(8, r.right - menu.offsetWidth) + 'px';
        menu.style.top = (r.bottom + h + 8 > innerHeight && r.top > h ? r.top - h - 4 : r.bottom + 4) + 'px';
        menu.querySelector('button:not(:disabled)')?.focus();
    }
    document.addEventListener('click', function (e) {
        var b = e.target instanceof Element ? e.target.closest('[data-more]') : null;
        if (b) { if (menuFor === b) closeMenu(true); else openMenu(b); }
        else if (menu && !menu.contains(e.target)) closeMenu(false);
    });
    document.addEventListener('scroll', function () { closeMenu(false); }, true);
    document.addEventListener('keydown', function (e) {
        if (!menu) return;
        var all = Array.from(menu.querySelectorAll('button:not(:disabled)')), at = all.indexOf(document.activeElement);
        if (e.key === 'Escape' || e.key === 'Tab') { closeMenu(true); if (e.key === 'Escape') { e.preventDefault(); e.stopPropagation(); } }
        else if (e.key === 'ArrowDown' || e.key === 'ArrowUp') { e.preventDefault(); all[(at + (e.key === 'ArrowDown' ? 1 : all.length - 1)) % all.length]?.focus(); }
    }, true);

    // Two buttons and every colored one stay on the row; four or more become two and a menu.
    function more() {
        var places = new Set();
        document.querySelectorAll('.bb-content table.bb tbody .btn').forEach(function (b) { places.add(b.parentElement); });
        document.querySelectorAll('.bb-content [data-more]').forEach(function (b) { places.add(b.parentElement); });
        document.querySelectorAll('.bb-content [data-fold-buttons]').forEach(function (b) { places.add(b); });
        places.forEach(function (box) {
            var old = box.querySelector(':scope > [data-more]');
            var all = Array.from(box.children).filter(function (c) { return c.matches('button.btn:not([data-more]), a.btn'); }), away = [];
            var form = box.querySelector(':scope > .field, :scope > input, :scope > select, :scope > textarea') || box.closest('.in-row-form, [data-scroll-on-show], .toolbar');
            if (all.length >= 4 && !form) {
                var stay = all.filter(function (b) { return b.matches('.btn-primary, .btn-danger, [data-bench-toggle], [data-stay]'); });
                all.forEach(function (b) { if (stay.length < 2 && stay.indexOf(b) < 0) stay.push(b); });
                away = all.filter(function (b) { return stay.indexOf(b) < 0; });
                if (away.length < 2) away = [];
            }
            all.forEach(function (b) { var hide = away.indexOf(b) >= 0; if (b.hasAttribute('data-in-more') !== hide) b.toggleAttribute('data-in-more', hide); });
            if (!away.length) { if (old) { if (menuFor === old) closeMenu(false); old.remove(); } return; }
            if (!old) {
                old = document.createElement('button');
                old.type = 'button'; old.className = 'btn btn-ghost btn-sm'; old.textContent = 'More';
                old.setAttribute('data-more', ''); old.setAttribute('aria-haspopup', 'menu'); old.setAttribute('aria-expanded', 'false');
                box.append(old);
            }
        });
    }

    // ---- Side preview --------------------------------------------------------------------------------------------
    var record = /^\/(patients|inventory\/units)\/(\d+)(?:[?#].*)?$/;
    function previews() {
        document.querySelectorAll('.bb-content table.bb tbody tr').forEach(function (row) {
            var link = null, there = row.querySelector(':scope [data-preview]');
            if (host) link = Array.from(row.querySelectorAll('td a[href]:not(.btn, .badge)')).find(function (a) { var m = record.exec(a.getAttribute('href')); return m && !location.pathname.startsWith('/' + m[1] + '/' + m[2]); });
            if (!link) { if (there) there.remove(); return; }
            var m = record.exec(link.getAttribute('href')), id = m[1] + '/' + m[2];
            if (there && there.previousElementSibling === link && there.dataset.preview === id) return;
            if (there) there.remove();
            var b = document.createElement('button');
            b.type = 'button'; b.className = 'bb-peek'; b.dataset.preview = id; b.title = 'Preview without leaving this list'; b.setAttribute('aria-label', 'Preview ' + words(link));
            link.after(b);
        });
    }
    document.addEventListener('click', function (e) {
        var b = e.target instanceof Element ? e.target.closest('[data-preview]') : null;
        if (!b || !host) return;
        var p = b.dataset.preview.split('/');
        host.invokeMethodAsync('PreviewAsync', p[0] === 'patients', Number(p[p.length - 1])).catch(function () { });
    });

    bbPage.watch(function () { columnButtons(); cards(); more(); previews(); relative(); });

    return {
        start: function (dotnet, saved) {
            host = dotnet;
            try { choices = JSON.parse(saved || '{}') || {}; } catch (e) { choices = {}; }
            document.querySelectorAll('table.bb').forEach(settle);
            bbPage.schedule();
        },
        stop: function () { host = null; choices = {}; document.querySelectorAll('table.bb').forEach(settle); bbPage.schedule(); }
    };
})();
