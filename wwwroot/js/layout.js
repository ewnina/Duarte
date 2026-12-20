(function () {
    var body = document.body;
    var KEY = 'sidebar-collapsed';
    var isDesktop = function () { return window.innerWidth >= 1024; };

    if (document.documentElement.classList.contains('sidebar-collapsed-init')) {
        body.classList.add('sidebar-collapsed');
    }

    document.querySelectorAll('[data-sidebar-toggle]').forEach(function (btn) {
        btn.addEventListener('click', function () {
            if (isDesktop()) {
                var collapsed = body.classList.toggle('sidebar-collapsed');
                localStorage.setItem(KEY, collapsed ? '1' : '0');
            } else {
                body.classList.toggle('sidebar-open');
            }
        });
    });

    var overlay = document.querySelector('[data-sidebar-overlay]');
    if (overlay) overlay.addEventListener('click', function () { body.classList.remove('sidebar-open'); });

    document.querySelectorAll('[data-treeview]').forEach(function (item) {
        var toggle = item.querySelector('[data-treeview-toggle]');
        if (item.querySelector('.nav-tree .nav-link.active')) item.classList.add('open');
        toggle.addEventListener('click', function (e) {
            e.preventDefault();
            item.classList.toggle('open');
        });
    });

    document.querySelectorAll('[data-dropdown-toggle]').forEach(function (btn) {
        btn.addEventListener('click', function (e) {
            e.stopPropagation();
            var dd = btn.closest('.dropdown');
            var wasOpen = dd.classList.contains('open');
            document.querySelectorAll('.dropdown.open').forEach(function (d) { d.classList.remove('open'); });
            if (!wasOpen) dd.classList.add('open');
        });
    });
    document.addEventListener('click', function () {
        document.querySelectorAll('.dropdown.open').forEach(function (d) { d.classList.remove('open'); });
    });

    document.addEventListener('click', function (e) {
        if (!e.target.closest) return;
        if (e.target.closest('[data-print]')) window.print();

        var insertar = e.target.closest('[data-insert]');
        if (insertar) {
            var area = document.querySelector(insertar.getAttribute('data-insert-target'));
            if (!area) return;
            var texto = insertar.getAttribute('data-insert');
            var ini = area.selectionStart, fin = area.selectionEnd;
            area.value = area.value.slice(0, ini) + texto + area.value.slice(fin);
            area.focus();
            area.selectionStart = area.selectionEnd = ini + texto.length;
        }
    });

    function mostrarTab(contenedor, nombre) {
        contenedor.querySelectorAll('[data-tab]').forEach(function (b) {
            b.setAttribute('aria-selected', b.getAttribute('data-tab') === nombre ? 'true' : 'false');
        });
        contenedor.querySelectorAll('[data-tab-panel]').forEach(function (p) {
            p.hidden = p.getAttribute('data-tab-panel') !== nombre;
        });
    }

    document.addEventListener('click', function (e) {
        var btn = e.target.closest('[data-tab]');
        if (btn) mostrarTab(btn.closest('[data-tabs]'), btn.getAttribute('data-tab'));
    });

    document.querySelectorAll('[data-tabs]').forEach(function (c) {
        var conError = c.querySelector('[data-tab-panel] .input-validation-error');
        if (conError) mostrarTab(c, conError.closest('[data-tab-panel]').getAttribute('data-tab-panel'));
    });

    document.addEventListener('invalid', function (e) {
        var panel = e.target.closest && e.target.closest('[data-tab-panel]');
        if (panel && panel.hidden) mostrarTab(panel.closest('[data-tabs]'), panel.getAttribute('data-tab-panel'));
    }, true);

    if (document.querySelector('[data-autoprint]')) {
        window.addEventListener('load', function () { setTimeout(function () { window.print(); }, 300); });
    }

    document.addEventListener('submit', function (e) {
        var msg = (e.submitter && e.submitter.getAttribute('data-confirm')) ||
            (e.target.getAttribute && e.target.getAttribute('data-confirm'));
        if (msg && !confirm(msg)) e.preventDefault();
    });

    document.querySelectorAll('[data-fullscreen-toggle]').forEach(function (btn) {
        btn.addEventListener('click', function () {
            if (document.fullscreenElement) document.exitFullscreen();
            else document.documentElement.requestFullscreen();
        });
    });
})();
