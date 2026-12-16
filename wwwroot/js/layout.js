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
        if (e.target.closest && e.target.closest('[data-print]')) window.print();
    });

    if (document.querySelector('[data-autoprint]')) {
        window.addEventListener('load', function () { setTimeout(function () { window.print(); }, 300); });
    }

    document.addEventListener('submit', function (e) {
        var msg = e.target.getAttribute && e.target.getAttribute('data-confirm');
        if (msg && !confirm(msg)) e.preventDefault();
    });

    document.querySelectorAll('[data-fullscreen-toggle]').forEach(function (btn) {
        btn.addEventListener('click', function () {
            if (document.fullscreenElement) document.exitFullscreen();
            else document.documentElement.requestFullscreen();
        });
    });
})();
