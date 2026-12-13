using AutoMapper.Internal;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Volo.Abp;
using Volo.Abp.Account;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.AutoMapper;
using Volo.Abp.FeatureManagement;
using Volo.Abp.Mapperly;
using Volo.Abp.ObjectMapping;
using Volo.Abp.Identity;
using Volo.Abp.Modularity;
using Volo.Abp.PermissionManagement;
using Volo.Abp.SettingManagement;
using Volo.Abp.TenantManagement;

namespace Apya.Platform;

[DependsOn(
    typeof(PlatformDomainModule),
    typeof(PlatformApplicationContractsModule),
    typeof(AbpAccountApplicationModule),
    typeof(AbpIdentityApplicationModule),
    typeof(AbpPermissionManagementApplicationModule),
    typeof(AbpTenantManagementApplicationModule),
    typeof(AbpFeatureManagementApplicationModule),
    typeof(AbpSettingManagementApplicationModule),
    typeof(AbpMapperlyModule), // finans eşleyicileri (*Mappers.cs); bkz. MapperlyFirstAutoObjectMappingProvider
    typeof(AbpAutoMapperModule) // <-- Bu modülün ekli olduğundan emin oluyoruz
    )]
public class PlatformApplicationModule : AbpModule
{
    public override void OnApplicationInitialization(ApplicationInitializationContext context)
    {
        // F-06b · Dövizli projesi olan kiracılara her iş günü TCMB kuru (kullanıcı kararı 2026-10-19).
        context.AddBackgroundWorkerAsync<ExchangeRates.TcmbDailySyncWorker>();
    }

    public override void PostConfigureServices(ServiceConfigurationContext context)
    {
        // AbpAutoMapperModule ve AbpMapperlyModule genel IAutoObjectMappingProvider'ı kendi sağlayıcısıyla
        // değiştirir; hangisinin kazandığı modül sırasına bağlıdır. Post aşaması ikisinden de sonra çalışır:
        // Mapperly eşleyicisi olan çift Mapperly'den, kalanlar AutoMapper'dan eşlenir.
        context.Services.Replace(
            ServiceDescriptor.Transient<IAutoObjectMappingProvider, MapperlyFirstAutoObjectMappingProvider>());
    }

    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        // APYA-147 (BUG-A): IHttpClientFactory kaydı — ExchangeRateAppService TCMB
        // senkronu için inject ediyor; kayıt olmadan tüm servis construct edilemiyor (500).
        context.Services.AddHttpClient();

        // Webhook teslimatları: varsayılan 100 sn timeout, ResendDeliveryAsync web isteği
        // içinde senkron çalıştığı için asılı bir hedef URL kullanıcıyı o kadar bekletir.
        // SEC-011: SSRF savunması — ConnectCallback bağlantı anında çözülen IP'yi denetler
        // (DNS-rebinding'e karşı; her redirect için de çalışır) + auto-redirect kapalı
        // (redirect'le iç adrese sıçramayı engeller).
        context.Services.AddHttpClient("WebhookClient", client =>
        {
            client.Timeout = System.TimeSpan.FromSeconds(15);
        })
        .ConfigurePrimaryHttpMessageHandler(() => new System.Net.Http.SocketsHttpHandler
        {
            AllowAutoRedirect = false,
            ConnectCallback = Apya.Platform.DynamicAssets.Webhooks.WebhookUrlGuard.GuardedConnectAsync
        });

        // iCal abonelikleri de KULLANICININ girdiği bir adresi sunucudan çeker — tehdit
        // webhook'larla birebir aynı, koruma da aynı olmalı. Ayrı isim: zaman aşımı
        // takvim dosyalarına göre ayarlanır (büyük tatil takvimleri yavaş gelebilir).
        context.Services.AddHttpClient("IcalClient", client =>
        {
            client.Timeout = System.TimeSpan.FromSeconds(20);
        })
        .ConfigurePrimaryHttpMessageHandler(() => new System.Net.Http.SocketsHttpHandler
        {
            AllowAutoRedirect = false,
            ConnectCallback = Apya.Platform.DynamicAssets.Webhooks.WebhookUrlGuard.GuardedConnectAsync
        });

        // 1a · Hibe kaynak tarayıcısı host'un girdiği adresleri çeker — aynı SSRF koruması.
        // Yönlendirmeleri GrantPageFetcher izler (her adımda adres yeniden denetlenir).
        // Kullanıcı aracısı genel bir istemci adıdır; kişisel bilgi taşımaz.
        context.Services.AddHttpClient(Grants.GrantPageFetcher.HttpClientName, client =>
        {
            client.Timeout = System.TimeSpan.FromSeconds(20);
            client.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (compatible; APYA-Platform-HibeTarayici/1.0)");
            client.DefaultRequestHeaders.Accept.ParseAdd("text/html,application/xhtml+xml;q=0.9,*/*;q=0.5");
            client.DefaultRequestHeaders.AcceptLanguage.ParseAdd("tr-TR,tr;q=0.9,en;q=0.5");
        })
        .ConfigurePrimaryHttpMessageHandler(() => new System.Net.Http.SocketsHttpHandler
        {
            AllowAutoRedirect = false,
            AutomaticDecompression = System.Net.DecompressionMethods.All,
            ConnectCallback = Apya.Platform.DynamicAssets.Webhooks.WebhookUrlGuard.GuardedConnectAsync
        });

        Configure<AbpAutoMapperOptions>(options =>
        {
            // PROJE İÇİNDEKİ MAPPING PROFİLLERİNİ TARA VE YÜKLE
            options.AddMaps<PlatformApplicationModule>();

            // CVE-2026-32933: AutoMapper iç içe nesne grafiğini derinlik sınırı olmadan eşler;
            // yeterince derin grafik yığını taşırır ve süreç çöker (14.x'e yama yok). Gerçek yüzey olan
            // görev ağacı (TaskItem.SubTasks → TaskDto.SubTasks) artık Mapperly'de ve kendi sınırını
            // taşıyor (TaskItemToTaskDtoMapper.MaxDepth); buradaki sınır kalan AutoMapper eşlemeleri için.
            // Sınırı olmayan her eşlemeye 64 konur: ABP >= 10.2'nin DefaultMaxDepth'i ile aynı,
            // ona çıkınca bu blok silinir. AutoMapperMaxDepth_Tests korur; bkz. Directory.Build.props.
            options.Configurators.Add(context =>
                context.MapperConfiguration.Internal().ForAllMaps((typeMap, _) =>
                {
                    if (typeMap.MaxDepth == 0)
                    {
                        typeMap.MaxDepth = 64;
                    }
                }));
        });

        // GAP-011: ABAC İzin Yönetimi Entegrasyonu
        Configure<Volo.Abp.Authorization.Permissions.AbpPermissionOptions>(options =>
        {
            options.ValueProviders.Add<Apya.Platform.Permissions.AiAttributePermissionValueProvider>();
        });

        // Paket izin tavanı: TÜM izin tanımlarına uygulanır (host muaf).
        // Bkz. Apya.Platform.Tenants.PackagePermissionStateChecker.
        Configure<Volo.Abp.SimpleStateChecking.AbpSimpleStateCheckerOptions<Volo.Abp.Authorization.Permissions.PermissionDefinition>>(options =>
        {
            options.GlobalStateCheckers.Add<Apya.Platform.Tenants.PackagePermissionStateChecker>();
        });
    }
}