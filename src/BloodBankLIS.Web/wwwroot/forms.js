// Quicker entry: a time box that understands "1430" and "-20 min", choices kept from last time, and steps in a long form.
// These fill fields only. Saving stays a press by the person.

window.bbWhen = (function () {
    var zone = null, wall = null, open = null;
    function clock() {
        var c = document.querySelector('[data-facility-now]');
        if (!c) return null;
        if (zone !== c.dataset.facilityZone) {
            zone = c.dataset.facilityZone;
            try { wall = new Intl.DateTimeFormat('sv-SE', { timeZone: zone, year: 'numeric', month: '2-digit', day: '2-digit', hour: '2-digit', minute: '2-digit' }); } catch (e) { wall = null; }
        }
        return wall ? Number(c.dataset.facilityNow) : null;
    }
    // Facility time, in the form a date and time field takes.
    function at(ms) { return wall.format(ms).replace(' ', 'T').slice(0, 16); }
    function day(ms, days) { return new Date(Date.parse(at(ms).slice(0, 10) + 'T00:00Z') + days * 86400000).toISOString().slice(0, 10); }
    var units = { m: 60000, h: 3600000, d: 86400000 };

    // Null when the text is not understood. nowMs is given so this can be checked without a clock.
    function parse(text, nowMs) {
        var t = text.trim().toLowerCase().replace(/\s+/g, ' '), m;
        if (t === 'now' || t === 'n') return at(nowMs);
        if ((m = /^([+-]) ?(\d{1,4}) ?(m|min|mins|minutes|h|hr|hrs|hours?|d|days?)$/.exec(t))) return at(nowMs + (m[1] === '-' ? -1 : 1) * Number(m[2]) * units[m[3][0]]);
        var date = day(nowMs, 0), rest = t;
        if ((m = /^(today|t|yesterday|y|tomorrow|tom) /.exec(t))) { date = day(nowMs, m[1][0] === 'y' ? -1 : m[1] === 't' || m[1] === 'today' ? 0 : 1); rest = t.slice(m[0].length); }
        else if ((m = /^(?:(\d{4})-)?(\d{1,2})-(\d{1,2}) /.exec(t))) { date = (m[1] || date.slice(0, 4)) + '-' + m[2].padStart(2, '0') + '-' + m[3].padStart(2, '0'); rest = t.slice(m[0].length); }
        if (!(m = /^(\d{1,2}):?(\d{2}) ?(am|pm|a|p)?$/.exec(rest))) return null;
        var h = Number(m[1]), min = Number(m[2]);
        if (m[3]) { if (h < 1 || h > 12) return null; h = h % 12 + (m[3][0] === 'p' ? 12 : 0); }
        if (h > 23 || min > 59) return null;
        var check = new Date(date + 'T00:00Z');
        if (isNaN(check) || check.toISOString().slice(0, 10) !== date) return null;
        return date + 'T' + String(h).padStart(2, '0') + ':' + String(min).padStart(2, '0');
    }

    // "Wed, 2 h ago": a wrong day or a swapped morning and evening stands out.
    function say(value, nowMs) {
        if (!value || value.length < 16) return '';
        var there = Date.parse(value.slice(0, 16) + 'Z'), here = Date.parse(at(nowMs) + 'Z'), m = Math.round((there - here) / 60000), a = Math.abs(m);
        var far = a < 60 ? a + ' min' : a < 2880 ? Math.round(a / 60) + ' h' : Math.round(a / 1440) + ' days';
        return new Date(there).toLocaleDateString('en-US', { weekday: 'short', timeZone: 'UTC' }) + ', ' + (a < 1 ? 'now' : m > 0 ? 'in ' + far : far + ' ago');
    }

    function set(input, value) {
        input.value = value;
        input.dispatchEvent(new Event('input', { bubbles: true }));
        input.dispatchEvent(new Event('change', { bubbles: true }));
        bbPage.schedule();
    }

    function button(text, act) { var b = document.createElement('button'); b.type = 'button'; b.className = 'btn btn-ghost btn-sm'; b.textContent = text; b.addEventListener('click', act); return b; }
    function close(back) { if (!open) return; var o = open; open = null; o.panel.remove(); o.more.setAttribute('aria-expanded', 'false'); if (back && o.more.isConnected) o.more.focus(); }

    function quick(input) {
        var name = (input.closest('.field')?.querySelector('label')?.textContent || '').toLowerCase();
        if (/expir/.test(name)) return [];
        return /need|due|until|promis|deadline|pickup by|scheduled/.test(name)
            ? [['In 30 min', '+30m'], ['In 1 h', '+1h'], ['In 2 h', '+2h'], ['In 4 h', '+4h'], ['In 24 h', '+24h'], ['Tomorrow 07:00', 'tom 07:00']]
            : [['5 min ago', '-5m'], ['15 min ago', '-15m'], ['30 min ago', '-30m'], ['1 h ago', '-1h'], ['2 h ago', '-2h'], ['4 h ago', '-4h']];
    }

    function show(input, tools, more) {
        if (open && open.more === more) { close(true); return; }
        close(false);
        var panel = document.createElement('div'), box = document.createElement('input'), note = document.createElement('div');
        panel.className = 'bb-when-panel';
        quick(input).forEach(function (q) { panel.append(button(q[0], function () { set(input, parse(q[1], clock())); close(true); })); });
        box.type = 'text'; box.autocomplete = 'off'; box.placeholder = '1430, y 2210, -20 min'; box.setAttribute('aria-label', 'Type a time; Enter sets it'); box.setAttribute('data-no-draft', '');
        note.className = 'sub'; note.setAttribute('role', 'status'); note.textContent = 'Type a time and press Enter. y is yesterday, 12-30 0915 is a date.';
        box.addEventListener('input', function (e) { e.stopPropagation(); var v = parse(box.value, clock()); note.textContent = v ? v.replace('T', ' ') + ' \u00b7 ' + say(v, clock()) : box.value.trim() ? 'Not understood yet' : 'Type a time and press Enter.'; });
        box.addEventListener('change', function (e) { e.stopPropagation(); });
        box.addEventListener('keydown', function (e) {
            if (e.key !== 'Enter') return;
            e.preventDefault(); e.stopPropagation();
            var v = parse(box.value, clock());
            if (v) { set(input, v); close(true); } else note.textContent = 'Not understood. Try 1430, y 2210, -20 min, or 2026-12-30 0915.';
        });
        panel.append(box, note); tools.append(panel);
        more.setAttribute('aria-expanded', 'true'); open = { panel: panel, more: more };
        box.focus();
    }
    document.addEventListener('click', function (e) { if (open && !open.panel.contains(e.target) && e.target !== open.more) close(false); });
    document.addEventListener('keydown', function (e) { if (open && e.key === 'Escape') { e.preventDefault(); e.stopPropagation(); close(true); } }, true);

    bbPage.watch(function () {
        var now = clock();
        document.querySelectorAll('.bb-content [data-when]').forEach(function (t) { if (!t.previousElementSibling?.matches('input[type=datetime-local]')) t.remove(); });
        if (now === null) return;
        document.querySelectorAll('.bb-content input[type=datetime-local]').forEach(function (input) {
            var tools = input.nextElementSibling;
            if (!tools || !tools.matches('[data-when]')) {
                tools = document.createElement('span'); tools.className = 'bb-when'; tools.setAttribute('data-when', '');
                var more = button('Other', function () { show(input, tools, more); }), said = document.createElement('span');
                more.setAttribute('aria-haspopup', 'true'); more.setAttribute('aria-expanded', 'false'); more.title = 'Quick choices, or type a time';
                said.className = 'bb-when-said';
                tools.append(button('Now', function () { set(input, at(clock())); }), more, said);
                tools.firstChild.hidden = /expir/i.test(input.closest('.field')?.querySelector('label')?.textContent || '');
                input.after(tools);
            }
            tools.querySelectorAll(':scope > button').forEach(function (b) { if (b.disabled !== input.disabled) b.disabled = input.disabled; });
            var text = say(input.value, now), at0 = tools.querySelector('.bb-when-said');
            if (at0.textContent !== text) at0.textContent = text;
        });
    });
    return { parse: function (text, nowMs) { clock(); return parse(text, nowMs || clock()); } };
})();

// <select data-remember="..."> starts with what this person chose last time. Only for choices that do not concern a patient's care.
window.bbRemember = (function () {
    var host = null, kept = {}, done = new WeakSet();
    document.addEventListener('change', function (e) {
        var s = e.target;
        if (!(s instanceof HTMLSelectElement) || !s.dataset.remember || !e.isTrusted) return;
        done.add(s);
        s.closest('.field')?.removeAttribute('data-remembered');
        kept[s.dataset.remember] = s.value;
        if (host) host.invokeMethodAsync('RememberAsync', s.dataset.remember, s.value).catch(function () { });
    }, true);
    bbPage.watch(function () {
        document.querySelectorAll('.bb-content select[data-remember]').forEach(function (s) {
            var v = kept[s.dataset.remember];
            if (!host || done.has(s) || s.disabled || !v) return;
            if (s.selectedIndex > 0) { done.add(s); return; }
            if (s.value === v || !Array.from(s.options).some(function (o) { return o.value === v && !o.disabled; })) return;
            done.add(s); s.value = v;
            s.dispatchEvent(new Event('change', { bubbles: true }));
            s.closest('.field')?.setAttribute('data-remembered', 'Same as last time');
        });
    });
    return { start: function (dotnet, json) { host = dotnet; try { kept = JSON.parse(json || '{}') || {}; } catch (e) { kept = {}; } bbPage.schedule(); } };
})();

// Moving to another step of a guided form puts the cursor in its first field.
document.addEventListener('click', function (e) {
    var b = e.target instanceof Element ? e.target.closest('[data-step-go]') : null, form = b && b.closest('[data-stepped]');
    if (!form) return;
    setTimeout(function () {
        var first = Array.from(form.querySelectorAll('[data-step-panel] :is(input, select, textarea)')).find(function (c) { return !c.disabled && c.offsetParent !== null && c.type !== 'checkbox'; });
        if (first) first.focus({ preventScroll: true });
        else form.querySelector('[data-step-panel]:not([hidden]) button:not(:disabled)')?.focus({ preventScroll: true });
        var top = form.getBoundingClientRect().top;
        if (top < 0) form.scrollIntoView({ block: 'start' });
    }, 200);
});

// The patient band shows once the chart's heading has scrolled out of view.
(function () {
    function place() {
        var band = document.querySelector('[data-band]'), head = document.querySelector('[data-band-end]'), root = document.documentElement;
        var bar = parseFloat(getComputedStyle(root).getPropertyValue('--bb-topbar-h')) || 0;
        var shown = !!band && !!head && head.getBoundingClientRect().bottom < bar;
        if (band && band.hasAttribute('data-shown') !== shown) band.toggleAttribute('data-shown', shown);
        var height = shown ? band.firstElementChild.offsetHeight + 'px' : '0px';
        if (root.style.getPropertyValue('--bb-band-h') !== height) root.style.setProperty('--bb-band-h', height);
    }
    addEventListener('scroll', place, { passive: true });
    addEventListener('resize', place);
    bbPage.watch(place);
})();
