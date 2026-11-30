/* =============================================================================
   APYA REPEATER — "+ Ekle" ile çoğalan satırlar
   -----------------------------------------------------------------------------
   Kurumsal Veriler'deki kayıt listeleri ve host'un sütun düzenleyicisi kullanır.

     <div data-repeater>
       <div data-repeater-rows> …satırlar [data-repeater-row]… </div>
       <template data-repeater-template> tek satır </template>
       <button type="button" data-repeater-add>Ekle</button>
     </div>

   Satırdaki alanlar ad/kimlik KALIBINI taşır: data-name="Items[3].Records[#][year]".
   "#" satırın sırasıyla değişir. Ekleme ve silmeden sonra bütün satırlar yeniden
   numaralanır: ASP.NET Core liste bağlaması 0'dan KESİNTİSİZ sıra ister, aradaki
   boşlukta durur ve sonraki satırlar sessizce kaybolurdu.

   Şablondaki alanların "name"i YOKTUR (yalnız data-name): şablon form verisine
   karışmaz. Son satır silinince boş bir satır bırakılır.
   ============================================================================= */
(function () {
    var PAIRS = [
        ['data-name', 'name'],
        ['data-id', 'id'],
        ['data-for', 'for'],
        ['data-aria-label', 'aria-label']
    ];

    function rowsOf(root) {
        return root.querySelectorAll('[data-repeater-rows] > [data-repeater-row]');
    }

    function renumber(root) {
        rowsOf(root).forEach(function (row, index) {
            PAIRS.forEach(function (pair) {
                row.querySelectorAll('[' + pair[0] + ']').forEach(function (el) {
                    el.setAttribute(pair[1], el.getAttribute(pair[0]).split('#').join(String(index)));
                });
            });
        });
    }

    function add(root) {
        var template = root.querySelector('template[data-repeater-template]');
        var rows = root.querySelector('[data-repeater-rows]');
        if (!template || !rows || !template.content.firstElementChild) { return; }
        var row = template.content.firstElementChild.cloneNode(true);
        rows.appendChild(row);
        renumber(root);
        var first = row.querySelector('input:not([type=hidden]), select, textarea');
        if (first) { first.focus(); }
    }

    document.addEventListener('click', function (event) {
        var addButton = event.target.closest('[data-repeater-add]');
        if (addButton) {
            var addRoot = addButton.closest('[data-repeater]');
            if (addRoot) { add(addRoot); }
            return;
        }

        var removeButton = event.target.closest('[data-repeater-remove]');
        if (!removeButton) { return; }
        var row = removeButton.closest('[data-repeater-row]');
        var root = removeButton.closest('[data-repeater]');
        if (!row || !root) { return; }
        row.remove();
        if (rowsOf(root).length === 0) {
            add(root);
        } else {
            renumber(root);
        }
    });
})();
