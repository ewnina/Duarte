(function () {
    // Autocomplete de cliente
    document.querySelectorAll('[data-autocomplete]').forEach(function (root) {
        var input = root.querySelector('[data-ac-input]');
        var idField = root.querySelector('[data-ac-id]');
        var list = root.querySelector('[data-ac-list]');
        var url = root.getAttribute('data-url');
        var timer = null, items = [], active = -1, seq = 0;

        function close() { list.hidden = true; list.innerHTML = ''; items = []; active = -1; }

        function select(item) {
            input.value = item.nombre;
            idField.value = item.id;
            close();
        }

        function highlight() {
            Array.prototype.forEach.call(list.children, function (li, i) {
                li.classList.toggle('active', i === active);
            });
        }

        function render() {
            list.innerHTML = '';
            if (!items.length) {
                var empty = document.createElement('li');
                empty.className = 'ac-empty';
                empty.textContent = 'Sin resultados';
                list.appendChild(empty);
            }
            items.forEach(function (item, i) {
                var li = document.createElement('li');
                li.className = 'ac-item';
                var name = document.createElement('span');
                name.textContent = item.nombre;
                li.appendChild(name);
                if (item.telefono) {
                    var tel = document.createElement('span');
                    tel.className = 'ac-sub';
                    tel.textContent = item.telefono;
                    li.appendChild(tel);
                }
                li.addEventListener('mousedown', function (e) { e.preventDefault(); select(item); });
                list.appendChild(li);
            });
            list.hidden = false;
            active = -1;
        }

        function search() {
            var term = input.value.trim();
            if (!term) { close(); return; }
            var mine = ++seq;
            fetch(url + '?term=' + encodeURIComponent(term), { headers: { 'Accept': 'application/json' } })
                .then(function (r) { return r.json(); })
                .then(function (data) { if (mine === seq) { items = data; render(); } })
                .catch(close);
        }

        input.addEventListener('input', function () {
            idField.value = '';
            clearTimeout(timer);
            timer = setTimeout(search, 250);
        });

        input.addEventListener('keydown', function (e) {
            if (list.hidden || !items.length) return;
            if (e.key === 'ArrowDown') { e.preventDefault(); active = (active + 1) % items.length; highlight(); }
            else if (e.key === 'ArrowUp') { e.preventDefault(); active = (active - 1 + items.length) % items.length; highlight(); }
            else if (e.key === 'Enter' && active >= 0) { e.preventDefault(); select(items[active]); }
            else if (e.key === 'Escape') { close(); }
        });

        input.addEventListener('blur', close);
    });

    // Cuota = monto x interés %
    var monto = document.querySelector('[data-monto]');
    var interes = document.querySelector('[data-interes]');
    var cuota = document.querySelector('[data-cuota]');
    if (monto && interes && cuota) {
        var update = function () {
            var m = parseFloat(monto.value) || 0;
            var i = parseFloat(interes.value) || 0;
            var c = Math.round((m * i / 100 + Number.EPSILON) * 100) / 100;
            cuota.value = c.toLocaleString('en-US', { minimumFractionDigits: 2, maximumFractionDigits: 2 });
        };
        monto.addEventListener('input', update);
        interes.addEventListener('input', update);
        update();
    }
})();
