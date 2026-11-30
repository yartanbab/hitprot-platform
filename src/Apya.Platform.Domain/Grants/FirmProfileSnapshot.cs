using System;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace Apya.Platform.Grants;

/// <summary>
/// Kurum profilinin bir andaki DEĞİŞMEZ fotoğrafı — öneri modeli için. Profil zamanla değişir;
/// "kurum bu çağrıyı ilgilenmiyorum diye kapattığında cirosu ve öncelikleri neydi" sonradan
/// yeniden kurulamaz. Fotoğraf olayla birlikte alınır (<see cref="GrantLearningEvent"/>).
///
/// <para>Aynı profil tekrar tekrar yazılmaz: içerik özeti (<see cref="ContentHash"/>) aynıysa olay
/// mevcut fotoğrafa bağlanır. İçerik yalnız eşleştiricinin gördüğü TİPLİ değerlerdir; serbest metin,
/// not, anahtar kelime ve kayıt listesi hücreleri (ortak kurum adları) hiç alınmaz
/// (bkz. <see cref="FirmProfileSnapshotPayload"/>).</para>
///
/// <para>🔴 Yalnız <c>ConsentType.AiTraining</c> rızası açık kurum için yazılır; rıza geri alınınca
/// kurumun fotoğrafları ve olayları silinir.</para>
/// </summary>
public class FirmProfileSnapshot : CreationAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; private set; }

    /// <summary>Yükün SHA-256 özeti (küçük harf onaltılık); aynı kurumda aynı içerik bir kez yazılır.</summary>
    public string ContentHash { get; private set; } = null!;

    /// <summary>Yükün biçim sürümü (<see cref="GrantLearningConsts.SnapshotSchemaVersion"/>).</summary>
    public int SchemaVersion { get; private set; }

    /// <summary>Anahtarları sıralı JSON; anahtarlar parametre KODLARIDIR (satır numarası değil).</summary>
    public string PayloadJson { get; private set; } = null!;

    protected FirmProfileSnapshot() { }

    public FirmProfileSnapshot(Guid id, Guid tenantId, string contentHash, string payloadJson) : base(id)
    {
        TenantId = tenantId;
        ContentHash = Check.NotNullOrWhiteSpace(contentHash, nameof(contentHash), GrantLearningConsts.ContentHashLength);
        PayloadJson = Check.NotNullOrWhiteSpace(payloadJson, nameof(payloadJson));
        SchemaVersion = GrantLearningConsts.SnapshotSchemaVersion;
    }
}
