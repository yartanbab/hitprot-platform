using System;
using Apya.Platform;
using Apya.Platform.FxRevaluations;
using Apya.Platform.Grants;
using Apya.Platform.ProjectBudgets;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.AuditLogging;
using Volo.Abp.AuditLogging.EntityFrameworkCore;
using Volo.Abp.BackgroundJobs;
using Volo.Abp.BackgroundJobs.EntityFrameworkCore;
using Volo.Abp.Data;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore.PostgreSql;
using Volo.Abp.EntityFrameworkCore.SqlServer;
using Volo.Abp.FeatureManagement;
using Volo.Abp.FeatureManagement.EntityFrameworkCore;
using Volo.Abp.Guids;
using Volo.Abp.Identity;
using Volo.Abp.Identity.EntityFrameworkCore;
using Volo.Abp.Modularity;
using Volo.Abp.OpenIddict;
using Volo.Abp.OpenIddict.EntityFrameworkCore;
using Volo.Abp.PermissionManagement;
using Volo.Abp.PermissionManagement.EntityFrameworkCore;
using Volo.Abp.SettingManagement;
using Volo.Abp.SettingManagement.EntityFrameworkCore;
using Volo.Abp.TenantManagement;
using Volo.Abp.TenantManagement.EntityFrameworkCore;

namespace Apya.Platform.EntityFrameworkCore;

[DependsOn(
    typeof(PlatformDomainModule),
    typeof(AbpEntityFrameworkCorePostgreSqlModule),
    typeof(AbpEntityFrameworkCoreSqlServerModule),
    typeof(AbpIdentityEntityFrameworkCoreModule),
    typeof(AbpPermissionManagementEntityFrameworkCoreModule),
    typeof(AbpSettingManagementEntityFrameworkCoreModule),
    typeof(AbpFeatureManagementEntityFrameworkCoreModule),
    typeof(AbpTenantManagementEntityFrameworkCoreModule),
    typeof(AbpAuditLoggingEntityFrameworkCoreModule),
    typeof(AbpBackgroundJobsEntityFrameworkCoreModule),
    typeof(AbpOpenIddictEntityFrameworkCoreModule)
)]
public class PlatformEntityFrameworkCoreModule : AbpModule
{
    public override void PreConfigureServices(ServiceConfigurationContext context)
    {
        // Npgsql 6+ default davranışı 'timestamp with time zone' için sadece UTC kabul eder.
        // ABP'nin eski entity'lerinde DateTime.Kind=Unspecified/Local olabilir → legacy mode aç.
        AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);
        AppContext.SetSwitch("Npgsql.DisableDateTimeInfinityConversions", true);
    }

    // SQL Server migration'larının bulunduğu ayrı assembly.
    // Bkz. Apya.Platform.EntityFrameworkCore.SqlServer projesi.
    private const string SqlServerMigrationsAssembly = "Apya.Platform.EntityFrameworkCore.SqlServer";

    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        var configuration = context.Services.GetConfiguration();
        var provider = DatabaseProviderResolver.Resolve(configuration);

        // Sıralı GUID tipi SAĞLAYICIYA ÖZELDİR ve burada AÇIKÇA belirlenmelidir.
        // AbpEntityFrameworkCorePostgreSqlModule ile AbpEntityFrameworkCoreSqlServerModule
        // bu değeri "null ise ata" mantığıyla set eder; ikisi de koşulsuz [DependsOn]
        // listemizde olduğu için önce çalışan PostgreSql modülü kazanıyordu ve üretim
        // SQL Server olmasına rağmen SequentialAsString yürürlükteydi. SQL Server
        // uniqueidentifier'ı SON 6 bayttan karşılaştırır; damga GUID'in başına yazılınca
        // 179 tablonun kümelenmiş anahtarı rastgele doğuyordu (ölçüldü, 2026-09-04:
        // AppTasks'ta Id↔CreationTime sıralama örtüşmesi %0, sayfa doluluğu %65).
        // PostgreSQL uuid'i baştan bayt-bayt karşılaştırdığı için orada doğru olan
        // SequentialAsString'dir — bu yüzden koşulsuz SequentialAtEnd YAZMA.
        Configure<AbpSequentialGuidGeneratorOptions>(options =>
        {
            options.DefaultSequentialGuidType = provider == DatabaseProvider.SqlServer
                ? SequentialGuidType.SequentialAtEnd
                : SequentialGuidType.SequentialAsString;
        });

        // Seçilen provider'ın bağlantı dizisini ABP'nin "Default" bağlantısı olarak ata.
        // İki bağlantı dizisi (ConnectionStrings:PostgreSql / :SqlServer) yan yana durur;
        // Database:Provider bayrağı hangisinin aktif olduğunu belirler.
        var connectionString = DatabaseProviderResolver.ResolveConnectionString(configuration, provider);
        if (!string.IsNullOrWhiteSpace(connectionString))
        {
            Configure<AbpDbConnectionOptions>(options =>
            {
                options.ConnectionStrings.Default = connectionString;
            });
        }

        // NOT: ABP modüllerinin DbContext'lerini PlatformDbContext'e yönlendirme
        // [ReplaceDbContext(typeof(...))] attribute'larıyla PlatformDbContext üzerinde yapılıyor.
        // options.ReplaceDbContext<T>() interface implementation gerektirir; attribute gerektirmez.
        context.Services.AddAbpDbContext<PlatformDbContext>(options =>
        {
            options.AddDefaultRepositories(includeAllEntities: true);

            // 🔴 includeDetails: true TEK BAŞINA HİÇBİR ŞEY YAPMAZ. ABP'nin
            // varsayılan deposu, aggregate'in alt koleksiyonunu ancak burada
            // DefaultWithDetailsFunc ile tarif edilirse Include eder. Kayıt
            // yoksa navigasyon BOŞ gelir ve çağıran bunu "alt kayıt yok" sanır.
            //
            // Bu iki aggregate'te sonucu yalnız görüntü değil, VERİ BÜTÜNLÜĞÜ
            // idi: FundingTranche.AddDeduction "kesintilerin toplamı dilimi
            // aşamaz" kuralını Deductions koleksiyonundan hesaplıyor. Koleksiyon
            // boş yüklendiği için toplam 0 sanılıyor ve kural hiç çalışmıyordu —
            // 700.000'lik dilime iki ayrı 600.000 kesinti kabul edildi (ölçüldü,
            // 2026-09-02). RemoveDeduction da boş koleksiyonda sessizce hiçbir
            // şey yapmıyordu.
            //
            // Sayfa akışı bunu GİZLİYORDU: /Finance dilimler sekmesi önce
            // GetOverviewAsync çağırıyor, o da kesintileri ayrı sorguyla
            // yüklüyor ve EF'in relationship fixup'ı navigasyonu dolduruyordu.
            // Doğrudan API çağrısında böyle bir önceki sorgu olmadığı için
            // kesintiler boş dönüyordu.
            options.Entity<FundingTranche>(o => o.DefaultWithDetailsFunc =
                q => q.Include(x => x.Deductions));

            options.Entity<BudgetRevision>(o => o.DefaultWithDetailsFunc =
                q => q.Include(x => x.Lines));

            // GrantContract.Approve "imzalı sözleşme yüklendi mi" sorusunu Files'tan yanıtlar.
            options.Entity<GrantContract>(o => o.DefaultWithDetailsFunc =
                q => q.Include(x => x.Files));

            // FxRevaluationAppService.GetAsync includeDetails ile okuyor; kayıt
            // olmadan değerleme detayı SIFIR satır gösterip altında dolu bir
            // TOPLAM basıyordu (ölçüldü: 0 satır / 13.491.414,76 ₺).
            options.Entity<FxRevaluationSnapshot>(o => o.DefaultWithDetailsFunc =
                q => q.Include(x => x.Lines));

            // Kayıt listesi satırları. Yüklenmeden Set çağrılırsa eski satırlar silinmez, yenilerin
            // yanına eklenirdi (FirmParameterManager ayrıntıyla okur).
            options.Entity<FirmParameterValue>(o => o.DefaultWithDetailsFunc =
                q => q.Include(x => x.Records));
        });

        Configure<AbpDbContextOptions>(options =>
        {
            if (provider == DatabaseProvider.SqlServer)
            {
                options.UseSqlServer(b => b.MigrationsAssembly(SqlServerMigrationsAssembly));
            }
            else
            {
                options.UseNpgsql();
            }

            // Yavaş sorgu telemetrisi — eşik Platform:Performance:SlowQueryThresholdMs.
            options.PreConfigure(ctx =>
            {
                ctx.DbContextOptions.AddInterceptors(
                    ctx.ServiceProvider.GetRequiredService<SlowQueryInterceptor>());
            });
        });
    }
}
