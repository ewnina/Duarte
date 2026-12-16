(function () {
    var tip = document.createElement('div');
    tip.className = 'viz-tip';
    tip.hidden = true;
    document.body.appendChild(tip);

    function row(color, value, label) {
        var r = document.createElement('div');
        r.className = 'viz-tip-row';
        var key = document.createElement('span');
        key.className = 'viz-tip-key';
        key.style.background = color;
        var v = document.createElement('strong');
        v.textContent = value;
        var l = document.createElement('span');
        l.className = 'viz-tip-label';
        l.textContent = label;
        r.appendChild(key); r.appendChild(v); r.appendChild(l);
        return r;
    }

    function show(col, x, y) {
        tip.textContent = '';
        var title = document.createElement('div');
        title.className = 'viz-tip-title';
        title.textContent = col.getAttribute('data-tip-title');
        tip.appendChild(title);
        tip.appendChild(row('var(--viz-1)', col.getAttribute('data-tip-interes'), 'Interés'));
        tip.appendChild(row('var(--viz-2)', col.getAttribute('data-tip-capital'), 'Capital'));
        var total = document.createElement('div');
        total.className = 'viz-tip-total';
        total.textContent = 'Total ' + col.getAttribute('data-tip-total');
        tip.appendChild(total);
        tip.hidden = false;
        move(x, y);
    }

    function move(x, y) {
        var w = tip.offsetWidth, h = tip.offsetHeight;
        var left = Math.min(x + 14, window.innerWidth - w - 8);
        var top = y - h - 14 < 8 ? y + 18 : y - h - 14;
        tip.style.left = Math.max(8, left) + 'px';
        tip.style.top = top + 'px';
    }

    document.querySelectorAll('[data-viz] .viz-col').forEach(function (col) {
        col.addEventListener('pointerenter', function (e) { show(col, e.clientX, e.clientY); });
        col.addEventListener('pointermove', function (e) { move(e.clientX, e.clientY); });
        col.addEventListener('pointerleave', function () { tip.hidden = true; });
        col.addEventListener('focus', function () {
            var r = col.getBoundingClientRect();
            show(col, r.left + r.width / 2, r.top + 24);
        });
        col.addEventListener('blur', function () { tip.hidden = true; });
    });
})();
