/* "Sıradaki iş" ve "kimde" metinleri. Dosya başlığı ile dosya listesi aynı cümleyi kurar. */
window.apyaGrantFileText = function (keys, isConsultant) {
    var l = abp.localization.getResource('Platform');
    var role = isConsultant ? 'Danisman' : 'Firma';

    // Görüntüleyenin kendi işi "Sizde" yazar; karşı taraf adıyla.
    function partyText(a) {
        var key = keys.party[a.party];
        if (keys.action[a.action] === 'Done') { return '—'; }
        return l('Grants:File:Party:' + (key === role ? 'Siz' : key));
    }

    // Kendi işi "yükleyin", karşı tarafınki "firma yükleyecek" diye yazılır. Konusu olan iş
    // (ör. rapor adı) ayrı cümledir: adsız biçimde boş ayraç kalmasın.
    function actionText(a) {
        var party = keys.party[a.party];
        var isOther = (party === 'Firma' || party === 'Danisman') && party !== role;
        var key = 'Grants:File:Action:' + keys.action[a.action] +
            (a.subject ? ':Subject' : '') + (isOther ? ':Other' : '');
        return l(key, a.subject || a.value);
    }

    // Görüntüleyenin yapacağı iş var mı: rapor beklemeden yürüyen proje ve biten dosya iş değildir.
    function isMine(a) {
        var party = keys.party[a.party];
        var action = keys.action[a.action];
        return (party === role || party === 'Ortak') && action !== 'Done' && action !== 'InProject';
    }

    return { role: role, partyText: partyText, actionText: actionText, isMine: isMine };
};
