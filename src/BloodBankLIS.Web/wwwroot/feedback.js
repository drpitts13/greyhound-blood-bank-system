// What the page says back: one confirmation window, busy buttons, what a form still needs, unsaved entries,
// and the next step in an empty list. Nothing here saves or changes a record.

window.bbConfirm = (function () {
    var open = null;
    // question and yes are required; the answer is a promise of true or false. Closing the window any other way is no.
    function ask(o) {
        if (open) return Promise.resolve(false);
        return new Promise(function (answer) {
            var box = document.createElement('dialog'), text = document.createElement('p'), row = document.createElement('div');
            var yes = document.createElement('button'), no = document.createElement('button'), result = false, back = document.activeElement;
            box.className = 'bb-confirm'; box.setAttribute('aria-labelledby', 'bb-confirm-text');
            text.id = 'bb-confirm-text'; text.textContent = o.question;
            box.append(text);
            if (o.detail) { var more = document.createElement('p'); more.className = 'muted'; more.textContent = o.detail; box.append(more); }
            yes.type = no.type = 'button';
            yes.className = 'btn ' + (o.danger === false ? 'btn-primary' : 'btn-danger'); yes.textContent = o.yes;
            no.className = 'btn btn-secondary'; no.textContent = o.no || 'Cancel';
            row.className = 'bb-confirm-buttons'; row.append(no, yes); box.append(row);
            yes.addEventListener('click', function () { result = true; box.close(); });
            no.addEventListener('click', function () { box.close(); });
            box.addEventListener('close', function () { open = null; box.remove(); if (back && back.isConnected) back.focus(); answer(result); });
            document.body.append(box); open = box; box.showModal();
            // Enter must not agree to something by habit.
            no.focus();
        });
    }

    // <button data-confirm="Reject this workup?" data-confirm-yes="Reject"> asks first, then presses the button.
    var agreed = null;
    document.addEventListener('click', function (e) {
        var b = e.target instanceof Element ? e.target.closest('[data-confirm]') : null;
        if (!b || b.disabled) return;
        if (agreed === b) { agreed = null; return; }
        e.preventDefault(); e.stopImmediatePropagation();
        ask({ question: b.dataset.confirm, yes: b.dataset.confirmYes || b.textContent.trim() }).then(function (ok) {
            if (ok && b.isConnected) { agreed = b; b.click(); agreed = null; }
        });
    }, true);
    return { ask: ask };
})();

// A second press on a save button does nothing while the first is on its way, and the button shows it is working.
(function () {
    var last = null, at = 0;
    // Typing between two presses makes the second one a new step.
    document.addEventListener('input', function () { last = null; }, true);
    document.addEventListener('click', function (e) {
        var b = e.target instanceof Element ? e.target.closest('button.btn-primary, button.btn-danger, button[type=submit], button[data-saves]') : null;
        if (!b || !b.closest('.bb-content, .bb-login-card') || b.disabled || b.dataset.confirm) return;
        if (last === b && Date.now() - at < 600) { e.preventDefault(); e.stopImmediatePropagation(); return; }
        last = b; at = Date.now();
        setTimeout(function () { if (b.isConnected && b.disabled) b.setAttribute('data-busy', ''); }, 250);
    }, true);
    bbPage.watch(function () {
        document.querySelectorAll('button[data-busy]').forEach(function (b) { if (!b.disabled) b.removeAttribute('data-busy'); });
    });
    new MutationObserver(function (all) {
        all.forEach(function (m) { if (!m.target.disabled) m.target.removeAttribute('data-busy'); });
    }).observe(document.documentElement, { subtree: true, attributes: true, attributeFilter: ['disabled'] });
})();

window.bbForms = (function () {
    function field(label) { return label.closest('.field') || label.parentElement; }
    function control(label) { var f = field(label); return f && f.querySelector('input:not([type=hidden]), select, textarea'); }
    function name(label) { return label.textContent.replace(/\(.*?\)/g, '').replace(/[*:]/g, '').replace(/\s+/g, ' ').trim(); }
    function empty(c) {
        if (!c || c.type === 'checkbox' || c.type === 'radio') return false;
        if (c.tagName === 'SELECT') return c.value === '' || c.value === '0' || /^[\u2014-]*\s*(select|choose|pick)/i.test(c.selectedOptions[0]?.textContent.trim() || '');
        return c.value.trim() === '';
    }

    // Under a gray save button: the marked fields that are still empty.
    function needs() {
        document.querySelectorAll('.bb-content label.req').forEach(function (l) { var c = control(l); if (c) c.setAttribute('aria-required', 'true'); });
        document.querySelectorAll('.bb-content button.btn-primary, .bb-content button.btn-danger').forEach(function (b) {
            var row = b.parentElement, text = '';
            if (b.disabled && !b.hasAttribute('data-busy')) {
                var box = b.closest('.bb-card, dialog, [data-scroll-on-show], td, form') || row, missing = [];
                box.querySelectorAll('label.req').forEach(function (l) {
                    if (l.offsetParent && empty(control(l)) && missing.indexOf(name(l)) < 0) missing.push(name(l));
                });
                if (missing.length) text = 'Still needed: ' + missing.slice(0, 5).join(', ') + (missing.length > 5 ? ', and more' : '');
            }
            if (text) { b.setAttribute('title', text); b.setAttribute('data-needs', text); }
            else if (b.hasAttribute('data-needs')) { b.removeAttribute('data-needs'); b.removeAttribute('title'); }
            // The words stand after the last button of the row.
            var shown = Array.from(row.children).filter(function (x) { return x.hasAttribute('data-needs'); }).map(function (x) { return x.dataset.needs; })[0];
            if (shown) row.setAttribute('data-row-needs', shown); else row.removeAttribute('data-row-needs');
        });
    }

    // An error that names a field marks that field and moves there.
    function point(alert) {
        var box = alert.closest('.bb-card, dialog, [data-scroll-on-show]') || document.querySelector('.bb-content'), words = ' ' + alert.textContent.toLowerCase().replace(/[^a-z0-9()/ ]+/g, ' ') + ' ';
        if (!box) return;
        var hits = Array.from(box.querySelectorAll('.field label, label.req')).filter(function (l) {
            var n = name(l).toLowerCase().replace(/[^a-z0-9()/ ]+/g, ' ').trim();
            return n.length > 2 && l.offsetParent && control(l) && words.indexOf(' ' + n + ' ') >= 0;
        });
        var blank = hits.filter(function (l) { return empty(control(l)); });
        if (blank.length) hits = blank; else if (hits.length > 1) return;
        hits.forEach(function (l) {
            control(l).setAttribute('aria-invalid', 'true');
            field(l).setAttribute('data-field-error', empty(control(l)) ? 'Needed' : 'Check this');
        });
        if (hits[0] && !box.contains(document.activeElement)) control(hits[0]).focus({ preventScroll: true });
    }

    function clear(e) {
        var f = e.target instanceof Element ? e.target.closest('[data-field-error]') : null;
        if (f) { f.removeAttribute('data-field-error'); f.querySelectorAll('[aria-invalid]').forEach(function (c) { c.removeAttribute('aria-invalid'); }); }
        bbPage.schedule();
    }

    new MutationObserver(function (all) {
        all.forEach(function (m) {
            m.addedNodes.forEach(function (n) {
                if (!(n instanceof Element)) return;
                var a = n.matches('.bb-content .alert-danger') ? n : n.querySelector('.alert-danger');
                if (a && a.closest('.bb-content')) setTimeout(function () { if (a.isConnected) point(a); }, 0);
                far(n);
            });
        });
    }).observe(document.body, { childList: true, subtree: true });

    // A success message outside the window also shows at the bottom for a few seconds. The message itself is what screen readers read.
    function far(n) {
        var ok = n.matches('.bb-content .alert-success') ? n : n.querySelector('.bb-content .alert-success, .alert-success');
        if (!ok || !ok.closest('.bb-content')) return;
        setTimeout(function () {
            if (!ok.isConnected) return;
            var r = ok.getBoundingClientRect(), top = document.querySelector('.bb-topbar')?.offsetHeight || 0;
            if (r.bottom > top && r.top < window.innerHeight - 10) return;
            document.querySelector('.bb-toast')?.remove();
            var t = document.createElement('button');
            t.type = 'button'; t.className = 'bb-toast'; t.setAttribute('aria-hidden', 'true'); t.tabIndex = -1;
            t.textContent = ok.firstChild ? ok.firstChild.textContent.trim() || ok.textContent.trim() : '';
            t.title = 'Show the message';
            t.addEventListener('click', function () { ok.scrollIntoView({ behavior: 'smooth', block: 'center' }); t.remove(); });
            document.body.append(t);
            setTimeout(function () { t.remove(); }, 6000);
        }, 400);
    }

    document.addEventListener('input', clear, true);
    document.addEventListener('change', clear, true);
    bbPage.watch(needs);
    return { name: name, control: control };
})();

window.bbDrafts = (function () {
    var host = null, timer = 0, kept = null;
    // Never results, scans, passwords, or search boxes. A pick list with a search box must be chosen again.
    var skip = '[type=password], [type=file], [type=hidden], [type=search], [readonly], [role=combobox], [data-no-draft] *, [data-no-draft], [autocomplete=one-time-code]';
    function address() { return location.pathname + location.search; }
    function usable(c) { return !c.matches(skip) && !/scan/i.test((c.placeholder || '') + ' ' + (c.getAttribute('aria-label') || '')); }
    function title(card) { return ((card.querySelector('h1, h2, h3, h4, legend') || card.closest('.bb-card')?.querySelector('h1, h2, h3, h4, legend'))?.textContent || '').replace(/\s+/g, ' ').trim().slice(0, 200); }

    function rows(card) {
        var seen = {};
        return Array.from(card.querySelectorAll('input, select, textarea')).filter(usable).map(function (c) {
            var l = c.closest('.field')?.querySelector('label') || c.closest('label');
            var key = l ? bbForms.name(l) : c.getAttribute('aria-label') || c.placeholder || c.name || c.type;
            seen[key] = (seen[key] || 0) + 1;
            return { key: key + '#' + seen[key], c: c };
        });
    }

    function value(c) { return c.type === 'checkbox' || c.type === 'radio' ? c.checked : c.value; }

    function keep() {
        var card = bbUnsaved.cards()[0];
        if (!host || !card) return;
        var fields = rows(card).map(function (r) { return { k: r.key, v: value(r.c) }; });
        if (!fields.some(function (f) { return typeof f.v === 'string' && f.v.trim(); })) return;
        var here = address();
        host.invokeMethodAsync('KeepAsync', here, title(card), JSON.stringify({ title: title(card), fields: fields }))
            .then(function (ok) { if (ok) kept = here; }, function () { });
    }

    function drop() {
        if (!kept || !host) return;
        var gone = kept; kept = null;
        host.invokeMethodAsync('DropAsync', gone).catch(function () { });
    }

    document.addEventListener('input', function (e) {
        if (!e.isTrusted) return;
        clearTimeout(timer);
        timer = setTimeout(keep, 2000);
    }, true);
    // Saved or given up. A failed save marks the form unsaved again, which keeps the copy.
    setInterval(function () { if (kept && !bbUnsaved.any() && !bbUnsaved.saving()) drop(); }, 3000);

    async function putBack(json) {
        var draft = JSON.parse(json), cards = Array.from(document.querySelectorAll('.bb-content [data-scroll-on-show], .bb-content [data-unsaved], .bb-content .bb-card'));
        var card = cards.find(function (c) { return title(c) === draft.title && draft.fields.some(function (f) { return rows(c).some(function (r) { return r.key === f.k; }); }); });
        if (!card) return { found: false };
        // Unsaved from the first field on, so leaving meanwhile still asks.
        bbUnsaved.add(card);
        kept = address();
        var i, f, now, r;
        for (i = 0; i < draft.fields.length; i++) {
            f = draft.fields[i];
            // Read again each time: choosing one field can change the others.
            now = card.isConnected ? rows(card) : [];
            r = now.find(function (x) { return x.key === f.k; });
            if (!r || value(r.c) === f.v || r.c.disabled) continue;
            if (r.c.type === 'checkbox' || r.c.type === 'radio') { if (f.v || r.c.type === 'checkbox') r.c.click(); }
            else {
                if (r.c.tagName === 'SELECT' && !Array.from(r.c.options).some(function (o) { return o.value === f.v; })) continue;
                r.c.value = f.v;
                r.c.dispatchEvent(new Event('input', { bubbles: true }));
                r.c.dispatchEvent(new Event('change', { bubbles: true }));
            }
            await new Promise(function (ok) { setTimeout(ok, 80); });
        }
        card.scrollIntoView({ block: 'start', behavior: 'smooth' });
        return { found: true };
    }

    return { start: function (dotnet) { host = dotnet; }, putBack: putBack, drop: drop };
})();

// An empty list offers the page's own "New ..." button, or clears the filter that hides everything.
bbPage.watch(function () {
    document.querySelectorAll('.bb-content .empty').forEach(function (box) {
        var old = box.querySelector(':scope > [data-empty-action]'), make = null, filters = [];
        if (!box.querySelector('a, button:not([data-empty-action])')) {
            var bar = document.querySelectorAll('.bb-content .toolbar input, .bb-content .toolbar select, .bb-content input[type=search]');
            filters = Array.from(bar).filter(function (c) { return !c.closest('[data-scroll-on-show]') && c.type !== 'date' && c.type !== 'checkbox' && (c.tagName === 'SELECT' ? c.selectedIndex > 0 : c.value.trim()); });
            if (!filters.length) make = Array.from(document.querySelectorAll('.bb-content button, .bb-content a.btn')).find(function (b) {
                return !b.disabled && b.offsetParent && b !== old && !b.closest('table, dialog, [data-scroll-on-show]') && /^\+?\s*(new|add|register|create|start|record) /i.test(b.textContent.trim());
            });
        }
        var words = filters.length ? 'Clear the filter' : make ? make.textContent.replace('+', '').trim() : '';
        if (!words) { if (old) old.remove(); return; }
        if (!old) {
            old = document.createElement('button');
            old.type = 'button'; old.className = 'btn btn-secondary btn-sm'; old.setAttribute('data-empty-action', '');
            box.append(old);
        }
        if (old.textContent !== words) old.textContent = words;
        old.onclick = function () {
            if (make) { make.click(); return; }
            filters.forEach(function (c) {
                if (c.tagName === 'SELECT') c.selectedIndex = 0; else c.value = '';
                c.dispatchEvent(new Event('input', { bubbles: true }));
                c.dispatchEvent(new Event('change', { bubbles: true }));
            });
            var go = filters[0].closest('.toolbar')?.querySelector('button');
            if (go && /search|apply|show/i.test(go.textContent)) setTimeout(function () { go.click(); }, 150);
        };
    });
});
