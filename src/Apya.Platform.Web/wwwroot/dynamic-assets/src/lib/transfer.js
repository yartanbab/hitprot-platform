/**
 * İçe/dışa aktarma yalnız host'ta (sunucu kuralı: Transfer/TransferAccess). Bayrağı tema başlığı
 * yazar (`window.apyaTransfer`); sunucu uçları kurumda zaten reddeder, bu yalnız düğmeyi gizler.
 * Bayrak yoksa (birim testleri, başlıksız sayfa) açık sayılır.
 *
 * @param {'export' | 'import'} direction
 */
export const canTransfer = (direction) => window?.apyaTransfer?.[direction] !== false;
