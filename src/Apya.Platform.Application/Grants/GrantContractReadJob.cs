using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Volo.Abp;
using Volo.Abp.BackgroundJobs;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Uow;
using Apya.Platform.Storage;

namespace Apya.Platform.Grants;

public class GrantContractReadJobArgs
{
    public Guid FileId { get; set; }
    public Guid? TenantId { get; set; }
}

/// <summary>
/// Sözleşme dosyasını yapay zekâya okutur ve öneriyi dosyanın kaydına yazar. Kurumun bağlamında koşar: rıza,
/// kota ve sağlayıcı ayarı kurumunkidir, danışman okutmuş olsa da.
///
/// <para>Yalnız DOSYA kaydını yazar, sözleşmeyi değil: okuma sürerken formu dolduran kullanıcının kaydı sürüm
/// çakışmasına düşmez. Hata kuyruğa geri dönmez (aynı belge kotadan yeniden düşerdi); kullanıcı yeniden dener.</para>
/// </summary>
public class GrantContractReadJob : AsyncBackgroundJob<GrantContractReadJobArgs>, ITransientDependency
{
    private readonly IRepository<GrantContractFile, Guid> _files;
    private readonly IUploadedFileRootFolderProvider _rootFolder;
    private readonly FirmDocumentTextReader _textReader;
    private readonly IServiceProvider _services;
    private readonly ICurrentTenant _currentTenant;
    private readonly IUnitOfWorkManager _unitOfWorkManager;

    public GrantContractReadJob(
        IRepository<GrantContractFile, Guid> files,
        IUploadedFileRootFolderProvider rootFolder,
        FirmDocumentTextReader textReader,
        IServiceProvider services,
        ICurrentTenant currentTenant,
        IUnitOfWorkManager unitOfWorkManager)
    {
        _files = files;
        _rootFolder = rootFolder;
        _textReader = textReader;
        _services = services;
        _currentTenant = currentTenant;
        _unitOfWorkManager = unitOfWorkManager;
    }

    public override async Task ExecuteAsync(GrantContractReadJobArgs args)
    {
        using (_currentTenant.Change(args.TenantId))
        {
            GrantContractFile? file;
            using (var uow = _unitOfWorkManager.Begin(requiresNew: true))
            {
                file = await _files.FindAsync(args.FileId);
                await uow.CompleteAsync();
            }
            if (file is not { ReadStatus: GrantContractFileReadStatus.Okunuyor })
            {
                return;
            }

            var apply = await ReadAsync(file);

            using (var uow = _unitOfWorkManager.Begin(requiresNew: true))
            {
                // Okuma dakikalar sürebilir: dosya bu arada silinmiş ya da ikinci okuma bitmiş olabilir.
                var current = await _files.FindAsync(args.FileId);
                if (current is { ReadStatus: GrantContractFileReadStatus.Okunuyor })
                {
                    apply(current);
                    await _files.UpdateAsync(current, autoSave: true);
                }
                await uow.CompleteAsync();
            }
        }
    }

    /// <summary>Belgeyi okur; sonucu (öneri ya da hata) kayda yazacak işlemi döner.</summary>
    private async Task<Action<GrantContractFile>> ReadAsync(GrantContractFile file)
    {
        try
        {
            var path = _rootFolder.ResolveSafePath(file.StoredFileName);
            FirmDocumentText? text = null;
            if (path != null && File.Exists(path))
            {
                await using var stream = File.OpenRead(path);
                text = _textReader.Read(stream, file.OriginalFileName);
            }
            if (text == null || text.IsEmpty)
            {
                return f => f.FailRead(GrantContractFileReadStatus.Okunamadi, PlatformDomainErrorCodes.GrantContractReadNoText);
            }

            var raw = await TryReadByRulesAsync(file, path!, text);
            if (raw == null)
            {
                var ai = _services.GetService<IGrantContractPlanAi>();
                if (ai == null)
                {
                    return f => f.FailRead(GrantContractFileReadStatus.Hata, PlatformDomainErrorCodes.GrantContractReadUnavailable);
                }

                // İşlem (transaction) açılmaz: yanıt beklenirken veritabanı kilidi tutulmasın, düşen isteğin izi kalsın.
                using var uow = _unitOfWorkManager.Begin(requiresNew: true, isTransactional: false);
                raw = await ai.ReadAsync(file.Id, file.Kind, text.Pages);
                await uow.CompleteAsync();
            }
            var proposal = GrantContractProposalCleaner.Clean(raw, file.Id, $"ai-{Guid.NewGuid():N}"[..11] + "-", text.Pages);
            return f => f.CompleteRead(proposal, text.PageCount, text.IsTruncated);
        }
        catch (Exception ex)
        {
            Logger.LogWarning(ex, "Sözleşme dosyası yapay zekâyla okunamadı. Dosya: {FileId}", file.Id);
            var code = (ex as BusinessException)?.Code ?? PlatformDomainErrorCodes.GrantContractReadFailed;
            return f => f.FailRead(GrantContractFileReadStatus.Hata, code);
        }
    }

    /// <summary>İç okuyucuları sırayla dener. Hiçbiri tanımazsa (ya da hata verirse) null: belge yapay zekâya kalır.</summary>
    private async Task<GrantContractProposal?> TryReadByRulesAsync(GrantContractFile file, string path, FirmDocumentText text)
    {
        foreach (var reader in _services.GetServices<IGrantContractRuleReader>())
        {
            try
            {
                await using var stream = File.OpenRead(path);
                if (await reader.TryReadAsync(file.Kind, file.OriginalFileName, stream, text.Pages) is { } proposal)
                {
                    return proposal;
                }
            }
            catch (Exception ex)
            {
                Logger.LogWarning(ex, "İç okuyucu {Reader} belgeyi okuyamadı. Dosya: {FileId}", reader.GetType().Name, file.Id);
            }
        }
        return null;
    }
}
