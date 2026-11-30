$(function () {
    var service = apya.platform.ai.providers.aiProvider;
    var l = abp.localization.getResource('Platform');
    // "Kendi modelimiz" (OpenAI uyumlu uç): adres host'ta tanımlanır, anahtar isteğe bağlıdır.
    var ownModel = 'OpenAiCompatible';

    var createModal = new abp.ModalManager(abp.appPath + 'AiCenter/Providers/CreateModal');
    var editModal = new abp.ModalManager(abp.appPath + 'AiCenter/Providers/EditModal');

    var dataTable = $('#AiProviderConfigsTable').DataTable(
        abp.libs.datatables.normalizeConfiguration({
            serverSide: false,
            paging: true,
            order: [[1, 'asc']],
            searching: false,
            scrollX: true,
            // createAjax: son-istek bileti + yükleme hatasında tablo kartı (apya-latest.js).
            ajax: abp.libs.datatables.createAjax(function () { return service.getList(); }, null, function (result) {
                return { data: result };
            }),
            columnDefs: [
                {
                    title: 'İşlemler',
                    rowAction: {
                        items: [
                            {
                                text: 'Düzenle',
                                visible: function () { return abp.auth.isGranted('Ai.Providers.Manage'); },
                                action: function (data) { editModal.open({ id: data.record.id }); }
                            },
                            {
                                text: l('AiProviders:Test'),
                                visible: function (data) {
                                    return abp.auth.isGranted('Ai.Providers.Manage') && data.record.providerName === ownModel;
                                },
                                action: function (data) {
                                    service.testConnection(data.record.id).then(function (result) {
                                        var title = l(result.success ? 'AiProviders:Test.Success' : 'AiProviders:Test.Failure', result.durationMs);
                                        (result.success ? abp.message.success : abp.message.error)(result.message, title);
                                    });
                                }
                            },
                            {
                                text: 'Varsayılan Yap',
                                visible: function (data) {
                                    return abp.auth.isGranted('Ai.Providers.Manage') && !data.record.isDefault;
                                },
                                action: function (data) {
                                    service.setDefault(data.record.id).then(function () {
                                        abp.notify.success('Varsayılan sağlayıcı güncellendi.');
                                        dataTable.ajax.reload();
                                    });
                                }
                            },
                            {
                                text: 'Sil',
                                visible: function () { return abp.auth.isGranted('Ai.Providers.Manage'); },
                                confirmMessage: function (data) {
                                    return '"' + data.record.displayName + '" yapılandırmasını silmek istiyor musunuz?';
                                },
                                action: function (data) {
                                    service.delete(data.record.id).then(function () {
                                        abp.notify.success('Sağlayıcı silindi.');
                                        dataTable.ajax.reload();
                                    });
                                }
                            }
                        ]
                    }
                },
                { title: 'Sağlayıcı', data: 'providerName' },
                { title: 'Görünen Ad', data: 'displayName' },
                { title: 'Model', data: 'model' },
                {
                    title: 'API Anahtarı',
                    data: 'hasApiKey',
                    render: function (data, type, row) {
                        if (!data && row.providerName === ownModel) {
                            return '<span class="apya-chip apya-chip-neutral">' + l('AiProviders:KeyOptional') + '</span>';
                        }
                        return data
                            ? '<span class="apya-chip apya-chip-positive">Tanımlı</span>'
                            : '<span class="apya-chip apya-chip-warning">Eksik</span>';
                    }
                },
                {
                    title: 'Varsayılan',
                    data: 'isDefault',
                    render: function (data) {
                        return data ? '<i class="fa fa-star text-warning"></i>' : '';
                    }
                },
                {
                    title: 'Durum',
                    data: 'isEnabled',
                    render: function (data) {
                        return data
                            ? '<span class="apya-chip apya-chip-positive">Aktif</span>'
                            : '<span class="apya-chip apya-chip-neutral">Pasif</span>';
                    }
                }
            ]
        })
    );

    createModal.onResult(function () {
        dataTable.ajax.reload();
        abp.notify.success('Sağlayıcı eklendi.');
    });

    editModal.onResult(function () {
        dataTable.ajax.reload();
        abp.notify.success('Sağlayıcı güncellendi.');
    });

    $('#NewProviderButton').click(function (e) {
        e.preventDefault();
        createModal.open();
    });
});
