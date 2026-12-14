/* Kurum formu (_GrantIssuerForm) Programlar listesinde de kullanılır; diğerleri kurum sayfasınındır. */
$(function () {
    var service = apya.platform.grants.grantIssuer;
    var l = abp.localization.getResource('Platform');
    var id = $('#GrantIssuer').data('id');

    function run($button, promise, done) {
        $button.prop('disabled', true);
        promise.then(done, function () { $button.prop('disabled', false); });
    }

    $('#IssuerForm').on('submit', function (e) {
        e.preventDefault();
        var existing = $(this).data('id');
        var input = { name: $('#IssuerName').val(), kind: Number($('#IssuerKind').val()) };
        run($(this).find('[type="submit"]'), existing ? service.update(existing, input) : service.create(input), function (issuer) {
            location.href = '/Grants/Issuer?id=' + issuer.id;
        });
    });

    $('#IssuerApprove').on('click', function () {
        run($(this), service.approve(id), function () { location.reload(); });
    });

    $('#IssuerMerge').on('submit', function (e) {
        e.preventDefault();
        var $button = $(this).find('[type="submit"]');
        var target = $('#MergeTarget').val();
        var name = $('#MergeTarget option:selected').text();
        abp.message.confirm(l('Grants:Issuer:Merge:Confirm', name)).then(function (confirmed) {
            if (confirmed) { run($button, service.merge(id, target), function () { location.href = '/Grants/Issuer?id=' + target; }); }
        });
    });

    $('#IssuerDelete').on('click', function () {
        var $button = $(this);
        abp.message.confirm(l('Grants:Issuer:Delete:Confirm')).then(function (confirmed) {
            if (confirmed) { run($button, service['delete'](id), function () { location.href = '/Grants/Programs'; }); }
        });
    });
});
