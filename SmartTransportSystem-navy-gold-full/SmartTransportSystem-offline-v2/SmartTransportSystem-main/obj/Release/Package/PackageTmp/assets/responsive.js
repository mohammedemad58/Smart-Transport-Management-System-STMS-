/* responsive.js - wraps wide tables so they scroll sideways on small screens.
   Works with ASP.NET UpdatePanel partial postbacks too. */
(function () {
    'use strict';
    var SKIP = 'rt-scroll';

    function shouldSkip(table) {
        if (table.classList.contains('no-scroll-wrap')) return true;
        if (table.closest('.' + SKIP)) return true;
        if (table.closest('.table-responsive, .mobile-sidebar, .navbar, nav, header, footer')) return true;
        if (table.parentElement && table.parentElement.tagName === 'TD') return true;   // nested table
        return false;
    }

    function wrapTables(root) {
        var tables = (root || document).querySelectorAll('table');
        for (var i = 0; i < tables.length; i++) {
            var t = tables[i];
            if (shouldSkip(t)) continue;
            var wrap = document.createElement('div');
            wrap.className = SKIP;
            t.parentNode.insertBefore(wrap, t);
            wrap.appendChild(t);
        }
    }

    function init() {
        wrapTables(document);
        if (window.Sys && Sys.WebForms && Sys.WebForms.PageRequestManager) {
            var prm = Sys.WebForms.PageRequestManager.getInstance();
            prm.add_endRequest(function () { wrapTables(document); });
        }
    }

    if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', init);
    else init();
    window.addEventListener('load', function () { wrapTables(document); });
})();
