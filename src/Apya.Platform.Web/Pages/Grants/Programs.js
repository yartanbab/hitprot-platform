$(function () {
    function fold(text) { return String(text || '').toLocaleLowerCase('tr-TR'); }

    // Liste tek seferde gelir; arama program ve kurum adında, sayfada yapılır.
    $('#ProgramSearch').on('input', function () {
        var term = fold(this.value).trim();
        $('[data-issuer]').each(function () {
            var issuerMatches = fold(this.dataset.issuer).includes(term);
            var $rows = $(this).find('tr[data-name]');
            $rows.each(function () {
                $(this).toggleClass('d-none', !issuerMatches && !fold(this.dataset.name).includes(term));
            });
            // Programı olmayan kurum yalnız kendi adıyla bulunur.
            $(this).toggleClass('d-none', !issuerMatches && $rows.not('.d-none').length === 0);
        });
        $('#ProgramsEmpty').toggleClass('d-none', $('[data-issuer]').not('.d-none').length > 0);
    });
});
