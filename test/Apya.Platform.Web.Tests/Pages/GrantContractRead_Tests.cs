using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Apya.Platform.Consents;
using Apya.Platform.Features;
using Apya.Platform.Grants;
using Apya.Platform.Grants.Dtos;
using Apya.Platform.Storage;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Shouldly;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.FeatureManagement;
using Volo.Abp.MultiTenancy;
using Xunit;

namespace Apya.Platform.Pages;

/// <summary>
/// Yüklenen sözleşmenin yapay zekâyla okunması: ne zaman başlar, hangi bağlamda koşar, sonucu nasıl onaylanır.
/// Okuyucu sahtedir; dışarıya istek gitmez.
/// </summary>
public class GrantContractRead_Tests : PlatformWebTestBase
{
    private readonly FakeAi _ai = new();
    private readonly FakeRuleReader _rules = new();
    private readonly IGrantContractAppService _contracts;
    private readonly ICurrentTenant _currentTenant;

    public GrantContractRead_Tests()
    {
        _contracts = GetRequiredService<IGrantContractAppService>();
        _currentTenant = GetRequiredService<ICurrentTenant>();
        _ai.CurrentTenant = _currentTenant;
    }

    protected override void ConfigureServices(IServiceCollection services)
    {
        base.ConfigureServices(services);
        services.Replace(ServiceDescriptor.Singleton<IGrantContractPlanAi>(_ai));
        services.AddSingleton<IGrantContractRuleReader>(_rules);
    }

    /// <summary>Varsayılanı "şablonu tanımadım"dır: öteki testler belgenin yapay zekâya kaldığını da sınar.</summary>
    private sealed class FakeRuleReader : IGrantContractRuleReader
    {
        public Func<GrantContractProposal?> Read = () => null;

        public Task<GrantContractProposal?> TryReadAsync(
            GrantContractFileKind kind, string fileName, Stream content, IReadOnlyList<FirmDocumentPage> pages, CancellationToken cancellationToken = default)
        {
            content.Length.ShouldBeGreaterThan(0);
            return Task.FromResult(Read());
        }
    }

    private sealed class FakeAi : IGrantContractPlanAi
    {
        public ICurrentTenant? CurrentTenant;
        public Exception? Error;
        public readonly List<(Guid? TenantId, string Text)> Calls = [];

        public Task<GrantContractProposal> ReadAsync(
            Guid fileId, GrantContractFileKind kind, IReadOnlyList<FirmDocumentPage> pages, CancellationToken cancellationToken = default)
        {
            Calls.Add((CurrentTenant!.Id, pages[0].Text));
            var source = new GrantContractPlanSource(Guid.Empty, null, 90, "Makine 100");
            return Error != null
                ? Task.FromException<GrantContractProposal>(Error)
                : Task.FromResult(new GrantContractProposal
                {
                    BudgetLines = [new() { Key = "b1", Name = "Makine", Amount = 100m, Source = source }],
                    Tasks = [new() { Key = "t1", Title = "Makine siparişi", BudgetLineKey = "b1", Source = source }]
                });
        }
    }

    private async Task<(Guid TenantId, Guid ApplicationId)> SetupAsync(bool hasPackage = true, bool hasConsent = true)
    {
        var ids = await GrantContractPlan_Tests.SetupAsync(Services);
        await GetRequiredService<IFeatureManager>().SetForTenantAsync(ids.TenantId, PlatformFeatures.AiAssist, hasPackage ? "true" : "false");
        if (hasConsent)
        {
            using (_currentTenant.Change(ids.TenantId))
            {
                await GetRequiredService<IRepository<ConsentRecord, Guid>>().InsertAsync(new ConsentRecord(
                    Guid.NewGuid(), ConsentType.AiTransfer, ConsentSubjectKind.User, "test", "v1", true, DateTime.Now, ids.TenantId), autoSave: true);
            }
        }
        return ids;
    }

    /// <summary>Diske tek paragraflı Word belgesi yazar ve sözleşmeye ekler.</summary>
    private async Task<GrantContractDto> UploadAsync(
        Guid applicationId, string? text = "Makine 100", string name = "sozlesme.docx", GrantContractFileKind kind = GrantContractFileKind.Sozlesme)
    {
        var stored = Guid.NewGuid() + Path.GetExtension(name);
        var path = GetRequiredService<IUploadedFileRootFolderProvider>().ResolveSafePath(stored)!;
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await using (var zip = new ZipArchive(File.Create(path), ZipArchiveMode.Create))
        {
            await using var writer = new StreamWriter(zip.CreateEntry("word/document.xml").Open());
            await writer.WriteAsync("<w:document xmlns:w=\"http://schemas.openxmlformats.org/wordprocessingml/2006/main\"><w:body><w:p><w:r><w:t>"
                                    + text + "</w:t></w:r></w:p></w:body></w:document>");
        }
        return await _contracts.RegisterFileAsync(new RegisterGrantContractFileInput
        {
            ApplicationId = applicationId, Kind = kind, StoredFileName = stored, OriginalFileName = name, SizeBytes = 10,
            ConcurrencyStamp = (await _contracts.GetAsync(applicationId)).ConcurrencyStamp
        });
    }

    // Test host'unda kuyruk işlemez: iş, kuyruğun yapacağı gibi host bağlamında elle koşturulur.
    private async Task<GrantContractFileDto> RunJobAsync(Guid tenantId, Guid applicationId, Guid fileId)
    {
        using (_currentTenant.Change(null))
        {
            await GetRequiredService<GrantContractReadJob>().ExecuteAsync(new GrantContractReadJobArgs { FileId = fileId, TenantId = tenantId });
        }
        return (await _contracts.GetAsync(applicationId)).Files.Single(f => f.Id == fileId);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Yuklenince_okunur_once_butce_sonra_gorev_onaylanir(bool isFirm)
    {
        var (tenantId, applicationId) = await SetupAsync();
        using var _ = _currentTenant.Change(isFirm ? tenantId : null);

        var uploaded = await UploadAsync(applicationId);
        uploaded.AiUnavailableReason.ShouldBeNull();
        uploaded.Files.Single().ReadStatus.ShouldBe(GrantContractFileReadStatus.Okunuyor);
        uploaded.Files.Single().CanRequestRead.ShouldBeFalse();
        var fileId = uploaded.Files.Single().Id;

        var file = await RunJobAsync(tenantId, applicationId, fileId);

        _ai.Calls.ShouldBe([(tenantId, "Makine 100")], "danışman okutunca da kurumun bağlamında koşar: rıza ve kota kurumundur");
        file.ReadStatus.ShouldBe(GrantContractFileReadStatus.Okundu);
        file.Proposal!.Pending.ShouldBe([GrantContractProposalSection.Butce, GrantContractProposalSection.Gorevler]);
        var line = file.Proposal.BudgetLines.Single();
        line.Source!.Excerpt.ShouldBe("Makine 100");
        var task = file.Proposal.Tasks.Single();

        var dto = await _contracts.GetAsync(applicationId);
        dto.ConcurrencyStamp.ShouldBe(uploaded.ConcurrencyStamp, "okuma, formu dolduranın kaydını çakıştırmaz");
        dto.Plan.BudgetLines.ShouldBeEmpty();

        DecideGrantContractProposalInput Input(GrantContractProposalSection section, string key, string? stamp) => new()
        {
            ApplicationId = applicationId, FileId = fileId, Section = section, AcceptedKeys = [key], ConcurrencyStamp = stamp
        };
        (await Should.ThrowAsync<BusinessException>(() => _contracts.DecideProposalAsync(
            Input(GrantContractProposalSection.Gorevler, task.Key, dto.ConcurrencyStamp)))).Code
            .ShouldBe(PlatformDomainErrorCodes.GrantContractBudgetProposalFirst);

        dto = await _contracts.DecideProposalAsync(Input(GrantContractProposalSection.Butce, line.Key, dto.ConcurrencyStamp));
        dto.Plan.BudgetLines.Single().Amount.ShouldBe(100m);
        dto = await _contracts.DecideProposalAsync(Input(GrantContractProposalSection.Gorevler, task.Key, dto.ConcurrencyStamp));
        dto.Plan.Tasks.Single().BudgetLineKey.ShouldBe(line.Key);
        dto.Files.Single().Proposal!.Pending.ShouldBeEmpty();
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public async Task Paket_ya_da_riza_yoksa_okunmaz_nedeni_yazar(bool hasPackage, bool hasConsent)
    {
        var (_, applicationId) = await SetupAsync(hasPackage, hasConsent);

        var dto = await UploadAsync(applicationId);

        dto.AiUnavailableReason.ShouldNotBeNullOrWhiteSpace();
        dto.AiUnavailableReason!.ShouldNotStartWith("Platform:");
        dto.Files.Single().ReadStatus.ShouldBe(GrantContractFileReadStatus.Istenmedi);
        dto.Files.Single().CanRequestRead.ShouldBeFalse();
        (await Should.ThrowAsync<BusinessException>(() => _contracts.RequestReadAsync(new RequestGrantContractReadInput
        {
            ApplicationId = applicationId, FileId = dto.Files.Single().Id, ConcurrencyStamp = dto.ConcurrencyStamp
        }))).Code.ShouldBe(hasPackage ? PlatformDomainErrorCodes.AiTransferConsentRequired : PlatformDomainErrorCodes.GrantContractReadUnavailable);
    }

    [Fact]
    public async Task Diger_ek_ve_okunamayan_tur_kendiliginden_okunmaz()
    {
        var (_, applicationId) = await SetupAsync();

        await UploadAsync(applicationId, name: "ek.docx", kind: GrantContractFileKind.Diger);
        var dto = await UploadAsync(applicationId, name: "tarama.jpg");

        dto.Files.ShouldAllBe(f => f.ReadStatus == GrantContractFileReadStatus.Istenmedi);
        dto.Files.Single(f => f.Kind == GrantContractFileKind.Diger).CanRequestRead.ShouldBeTrue("istenirse okunur");
        dto.Files.Single(f => f.Kind == GrantContractFileKind.Sozlesme).CanRequestRead.ShouldBeFalse();
    }

    [Fact]
    public async Task Hata_ve_metinsiz_belge_nedeniyle_gorunur_yeniden_denenir()
    {
        var (tenantId, applicationId) = await SetupAsync();
        _ai.Error = new BusinessException(PlatformDomainErrorCodes.AiQuotaExceeded);
        var fileId = (await UploadAsync(applicationId)).Files.Single().Id;

        var failed = await RunJobAsync(tenantId, applicationId, fileId);
        failed.ReadStatus.ShouldBe(GrantContractFileReadStatus.Hata);
        failed.ReadError.ShouldNotBeNullOrWhiteSpace();
        failed.ReadError!.ShouldNotStartWith("Platform:");

        _ai.Error = null;
        await _contracts.RequestReadAsync(new RequestGrantContractReadInput
        {
            ApplicationId = applicationId, FileId = fileId, ConcurrencyStamp = (await _contracts.GetAsync(applicationId)).ConcurrencyStamp
        });
        (await RunJobAsync(tenantId, applicationId, fileId)).ReadStatus.ShouldBe(GrantContractFileReadStatus.Okundu);

        var empty = (await UploadAsync(applicationId, text: "", name: "tarama.docx")).Files.Single(f => f.OriginalFileName == "tarama.docx").Id;
        (await RunJobAsync(tenantId, applicationId, empty)).ReadStatus.ShouldBe(GrantContractFileReadStatus.Okunamadi);
        _ai.Calls.Count.ShouldBe(2, "metinsiz belge yapay zekâya gitmez");
    }

    [Fact]
    public async Task Ic_okuyucu_tanirsa_yapay_zekaya_gitmez_hata_verirse_yapay_zeka_okur()
    {
        var (tenantId, applicationId) = await SetupAsync();
        _rules.Read = () => new GrantContractProposal
        {
            Tasks = [new() { Key = "t1", Title = "Nihai rapor", Source = new GrantContractPlanSource(Guid.Empty, null, 90, "Makine 100") }]
        };
        var first = (await UploadAsync(applicationId)).Files.Single().Id;

        (await RunJobAsync(tenantId, applicationId, first)).Proposal!.Tasks.Single().Title.ShouldBe("Nihai rapor");
        _ai.Calls.ShouldBeEmpty();

        _rules.Read = () => throw new InvalidOperationException("bozuk tablo");
        var second = (await UploadAsync(applicationId, name: "ek.docx", kind: GrantContractFileKind.IsPlani)).Files.Single(f => f.Id != first).Id;

        (await RunJobAsync(tenantId, applicationId, second)).Proposal!.Tasks.Single().Title.ShouldBe("Makine siparişi");
        _ai.Calls.Count.ShouldBe(1);
    }
}
