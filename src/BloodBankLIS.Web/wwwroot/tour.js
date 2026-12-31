// A short tour of the frame around every page. It points at things and changes nothing.
(function () {
    var steps = [
        ['.bb-nav', 'The menu', 'Every screen you may open is here, in groups. Type in the box above it to find one by name.'],
        ['[data-star]', 'Star a screen', 'Star the screens you use most. They move to the top of the menu.'],
        ['.bb-lookup-input', 'Find a record', 'Scan or type an MRN, a unit number, an accession, or a name. Press / to come here from anywhere.'],
        ['.bb-topbar-end', 'Alerts, lock, and help', 'Alerts shows what needs attention. Lock covers the screen and keeps your work. Help opens the page about this screen.'],
        ['.bb-user', 'Your account', 'Change text size, colors, and spacing under Preferences. This tour, What\u2019s new, and Colors and marks are here too.'],
        ['.bb-content', 'Your work', 'The page itself. A red star marks a field you must fill in, and the page says what is still needed before you can save.']
    ];
    var at = -1, card = null, from = null;
    function target() { var t = at < 0 ? null : document.querySelector(steps[at][0]); return t && t.offsetParent !== null ? t : null; }
    function clear() { document.querySelectorAll('.bb-tour-target').forEach(function (e) { e.classList.remove('bb-tour-target'); }); }
    function end() { clear(); at = -1; if (card) { card.remove(); card = null; } if (from && from.isConnected) from.focus(); }
    function button(text, kind, act) { var b = document.createElement('button'); b.type = 'button'; b.className = 'btn btn-sm ' + kind; b.textContent = text; b.addEventListener('click', act); return b; }
    function go(by) {
        clear();
        do { at += by; } while (at >= 0 && at < steps.length && !target());
        if (at < 0) at = 0;
        if (at >= steps.length) { end(); return; }
        var t = target();
        if (t) { t.classList.add('bb-tour-target'); t.scrollIntoView({ block: 'nearest' }); }
        if (!card) {
            card = document.createElement('div'); card.className = 'bb-tour'; card.tabIndex = -1;
            card.setAttribute('role', 'dialog'); card.setAttribute('aria-labelledby', 'bb-tour-title'); card.setAttribute('aria-describedby', 'bb-tour-text');
            document.body.append(card);
        }
        var title = document.createElement('h2'), text = document.createElement('p'), row = document.createElement('div');
        title.id = 'bb-tour-title'; title.textContent = steps[at][1]; text.id = 'bb-tour-text'; text.textContent = steps[at][2]; row.className = 'flex gap';
        row.append(button('End tour', 'btn-ghost', end));
        if (at > 0) row.append(button('Back', 'btn-secondary', function () { go(-1); }));
        row.append(button(at === steps.length - 1 ? 'Done' : 'Next', 'btn-primary', function () { go(1); }));
        card.replaceChildren(title, text, row);
        card.focus();
    }
    document.addEventListener('click', function (e) {
        var b = e.target instanceof Element ? e.target.closest('[data-start-tour]') : null;
        if (!b) return;
        end(); from = b.closest('[data-popup-menu]')?.querySelector('summary') || null;
        b.closest('details[data-popup-menu]')?.removeAttribute('open');
        go(1);
    });
    document.addEventListener('keydown', function (e) { if (card && e.key === 'Escape') { e.preventDefault(); end(); } });
})();
