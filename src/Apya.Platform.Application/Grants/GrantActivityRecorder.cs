using System;
using System.Globalization;
using System.Threading.Tasks;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Users;

namespace Apya.Platform.Grants;

/// <summary>
/// H-07 · Para olaylarını (onaylanan tutar, dilim ekle/değiştir/sil/öde) başvurunun akışına yazar.
/// Önceden hiçbiri iz bırakmıyordu: onaylanan tutar 500 binden 5 milyona çekilse kim, ne zaman, kaçtan kaça
/// sorusunun cevabı yoktu.
///
/// <para>Bağlam dile bağlı sözcük taşımaz — yalnız sıra no ve tutarlar; cümleyi istemci
/// <c>Grants:DetailHost:Activity:&lt;Kind&gt;</c> ile kurar. Tutarlar tr biçiminde ve programın para
/// birimindedir (<see cref="GetCurrencyAsync"/>); kur çevrimi yok.</para>
/// </summary>
public class GrantActivityRecorder : ITransientDependency
{
    private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

    private readonly IRepository<GrantApplicationActivity, Guid> _activityRepo;
    private readonly IRepository<GrantApplication, Guid> _appRepo;
    private readonly IRepository<GrantCall, Guid> _callRepo;
    private readonly IRepository<Grant, Guid> _grantRepo;
    private readonly IDataFilter<IMultiTenant> _mtFilter;
    private readonly ICurrentUser _currentUser;
    private readonly IGuidGenerator _guidGenerator;

    public GrantActivityRecorder(
        IRepository<GrantApplicationActivity, Guid> activityRepo,
        IRepository<GrantApplication, Guid> appRepo,
        IRepository<GrantCall, Guid> callRepo,
        IRepository<Grant, Guid> grantRepo,
        IDataFilter<IMultiTenant> mtFilter,
        ICurrentUser currentUser,
        IGuidGenerator guidGenerator)
    {
        _activityRepo = activityRepo;
        _appRepo = appRepo;
        _callRepo = callRepo;
        _grantRepo = grantRepo;
        _mtFilter = mtFilter;
        _currentUser = currentUser;
        _guidGenerator = guidGenerator;
    }

    public static string Money(decimal? amount, string currency) =>
        amount.HasValue ? amount.Value.ToString("N0", Tr) + " " + Symbol(currency) : "—";

    /// <summary>Başvurunun programındaki para birimi. Katalog host kaydıdır; süzgeç bu yüzden kapatılır.</summary>
    public async Task<string> GetCurrencyAsync(Guid applicationId)
    {
        using (_mtFilter.Disable())
        {
            var application = await _appRepo.GetAsync(applicationId);
            var call = await _callRepo.FindAsync(application.GrantCallId);
            var grant = call == null ? null : await _grantRepo.FindAsync(call.GrantId);
            return grant?.Currency ?? GrantCurrencies.Try;
        }
    }

    private static string Symbol(string currency) => currency switch
    {
        GrantCurrencies.Try => "₺",
        GrantCurrencies.Eur => "€",
        GrantCurrencies.Usd => "$",
        GrantCurrencies.Gbp => "£",
        _ => currency
    };

    public static string Tranche(int sequenceNo, string amounts) => $"#{sequenceNo} · {amounts}";

    /// <summary>Eylemi kaydeder; çağıran başvurunun kiracısını ve eylemi yapanın rolünü verir (varsayılan
    /// Danışman: host ekranları). Sihirbaz kendi ViewerRole kuralını geçer — eskiden her eylem "Danışman"
    /// yazılıyordu, firmanın gönderdiği ya da devrettiği başvuru akışta danışmanın eylemi görünüyordu (H-03).
    /// Rol o anki kiracı bağlamından türetilemez: host yazarken başvurunun kiracısına geçer.</summary>
    public async Task RecordAsync(Guid? tenantId, Guid applicationId, GrantActivityKind kind, string context,
        GrantPartyRole actorRole = GrantPartyRole.Danisman)
    {
        var actorName = string.IsNullOrWhiteSpace(_currentUser.Name)
            ? (_currentUser.UserName ?? "?")
            : $"{_currentUser.Name} {_currentUser.SurName}".Trim();

        await _activityRepo.InsertAsync(new GrantApplicationActivity(
            _guidGenerator.Create(), tenantId, applicationId, kind,
            _currentUser.GetId(), actorName, actorRole, context), autoSave: true);
    }
}
