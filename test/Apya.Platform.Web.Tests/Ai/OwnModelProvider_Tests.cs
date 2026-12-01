using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Apya.Platform.Ai.Providers;
using Apya.Platform.Ai.Providers.Dtos;
using Microsoft.Extensions.Logging.Abstractions;
using Shouldly;
using Volo.Abp;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Uow;
using Xunit;

namespace Apya.Platform.Ai;

/// <summary>
/// "Kendi modelimiz" (Faz 7, kararlar 2026-11-30): OpenAI uyumlu uca çağrı; adresi yalnız host tanımlar, kurumlar
/// host'un ucunu kullanır; uç çalışmazsa hata verilir ve iç adres iletiye yazılmaz.
/// </summary>
public class OwnModelProviderCall_Tests
{
    private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        public HttpRequestMessage? Last { get; private set; }
        public string? LastBody { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Last = request;
            LastBody = request.Content == null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
            return respond(request);
        }
    }

    private sealed class StubFactory(HttpMessageHandler handler) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(handler, disposeHandler: false);
    }

    private static HttpResponseMessage Json(HttpStatusCode status, string body)
        => new(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

    private const string Reply =
        "{\"choices\":[{\"message\":{\"role\":\"assistant\",\"content\":\"tamam\"}}],\"usage\":{\"prompt_tokens\":12,\"completion_tokens\":2}}";

    [Fact]
    public async Task Uca_chat_completions_ile_gider_cevabi_ve_sayaci_okur()
    {
        var handler = new StubHandler(_ => Json(HttpStatusCode.OK, Reply));

        var result = await OpenAiCompatibleProvider.SendAsync(new StubFactory(handler),
            new AiOwnModelSettings("http://10.0.0.5:8000/v1/", "apya-7b", "gizli"), "sistem", "kullanıcı", NullLogger.Instance);

        result.Response.ShouldBe("tamam");
        result.InputTokens.ShouldBe(12);
        result.OutputTokens.ShouldBe(2);
        handler.Last!.RequestUri!.ToString().ShouldBe("http://10.0.0.5:8000/v1/chat/completions");
        handler.Last.Headers.Authorization!.Parameter.ShouldBe("gizli");
        handler.LastBody!.ShouldContain("\"model\":\"apya-7b\"");
    }

    [Fact]
    public async Task Anahtar_yoksa_yetki_basligi_gonderilmez()
    {
        var handler = new StubHandler(_ => Json(HttpStatusCode.OK, Reply));

        await OpenAiCompatibleProvider.SendAsync(new StubFactory(handler),
            new AiOwnModelSettings("http://localhost:11434/v1", "llama3", null), "s", "u", NullLogger.Instance);

        handler.Last!.Headers.Authorization.ShouldBeNull("yerel sunucular çoğu zaman anahtar istemez");
    }

    [Fact]
    public async Task Ulasilamayan_uc_hata_verir_ic_adres_iletiye_yazilmaz()
    {
        var handler = new StubHandler(_ => throw new HttpRequestException("Connection refused (10.0.0.5:8000)"));

        var error = await Should.ThrowAsync<AiProviderException>(() => OpenAiCompatibleProvider.SendAsync(new StubFactory(handler),
            new AiOwnModelSettings("http://10.0.0.5:8000/v1", "m", null), "s", "u", NullLogger.Instance));

        error.Code.ShouldBe(PlatformDomainErrorCodes.AiProviderUnavailable);
        error.Message.ShouldNotContain("10.0.0.5");
    }

    [Theory]
    [InlineData(HttpStatusCode.InternalServerError, "{\"error\":\"model yüklenmedi\"}")]
    [InlineData(HttpStatusCode.OK, "<html>bu bir OpenAI ucu değil</html>")]
    [InlineData(HttpStatusCode.OK, "{\"result\":\"farklı biçim\"}")]
    public async Task Basarisiz_ya_da_bicimsiz_cevap_saglayici_hatasidir(HttpStatusCode status, string body)
    {
        var handler = new StubHandler(_ => Json(status, body));

        (await Should.ThrowAsync<AiProviderException>(() => OpenAiCompatibleProvider.SendAsync(new StubFactory(handler),
                new AiOwnModelSettings("http://10.0.0.5:8000/v1", "m", null), "s", "u", NullLogger.Instance)))
            .Code.ShouldBe(PlatformDomainErrorCodes.AiProviderUnavailable);
    }
}

public class OwnModelProviderSetup_Tests : PlatformWebTestBase
{
    private CreateUpdateAiProviderConfigDto Own(string? endpoint) => new()
    {
        Provider = AiProviderType.OpenAiCompatible,
        DisplayName = "APYA Modeli",
        Model = "apya-7b",
        Endpoint = endpoint,
        IsEnabled = true
    };

    [Fact]
    public void Kurum_ayarinda_secilebilir_saglayicidir()
        => GetRequiredService<IAiProviderResolver>().GetProviderNames().ShouldContain(OpenAiCompatibleProvider.ProviderName);

    [Fact]
    public async Task Host_tanimlar_kurum_baglaminda_host_ucu_cozulur()
    {
        var service = GetRequiredService<IAiProviderAppService>();
        var created = await service.CreateAsync(Own("http://10.0.0.5:8000/v1/"));

        created.Endpoint.ShouldBe("http://10.0.0.5:8000/v1", "sondaki eğik çizgi atılır");

        using (GetRequiredService<ICurrentTenant>().Change(Guid.NewGuid()))
        using (var uow = GetRequiredService<IUnitOfWorkManager>().Begin())
        {
            var settings = await GetRequiredService<IAiProviderCredentialStore>().ResolveOwnModelAsync();
            settings.ShouldNotBeNull("kurum kendi kaydı olmadan host'un ucunu kullanır");
            settings.Endpoint.ShouldBe("http://10.0.0.5:8000/v1");
            settings.Model.ShouldBe("apya-7b");
            settings.ApiKey.ShouldBeNull();
            await uow.CompleteAsync();
        }
    }

    [Fact]
    public async Task Host_anahtari_kurum_baglaminda_cozulur_kurumunki_kullanilmaz()
    {
        var service = GetRequiredService<IAiProviderAppService>();
        await service.CreateAsync(new CreateUpdateAiProviderConfigDto
        {
            Provider = AiProviderType.Claude, DisplayName = "Claude", Model = "host-model", ApiKey = "host-key", IsEnabled = true
        });

        using (GetRequiredService<ICurrentTenant>().Change(Guid.NewGuid()))
        {
            await service.CreateAsync(new CreateUpdateAiProviderConfigDto
            {
                Provider = AiProviderType.Claude, DisplayName = "Kurum", Model = "kurum-model", ApiKey = "kurum-key", IsEnabled = true
            });

            using (var uow = GetRequiredService<IUnitOfWorkManager>().Begin())
            {
                var creds = await GetRequiredService<IAiProviderCredentialStore>().ResolveAsync(AiProviderType.Claude);
                creds.ShouldNotBeNull("anahtarlar merkezden: kurum bağlamında host'un kaydı okunur");
                creds.ApiKey.ShouldBe("host-key");
                creds.Model.ShouldBe("host-model");
                await uow.CompleteAsync();
            }
        }
    }

    [Fact]
    public async Task Kurum_kendi_modelimizi_tanimlayamaz()
    {
        using (GetRequiredService<ICurrentTenant>().Change(Guid.NewGuid()))
        {
            (await Should.ThrowAsync<BusinessException>(() => GetRequiredService<IAiProviderAppService>().CreateAsync(Own("http://169.254.169.254/latest"))))
                .Code.ShouldBe(PlatformDomainErrorCodes.AiProviderHostOnly);
        }
    }

    [Theory]
    [InlineData(null)]
    [InlineData("10.0.0.5:8000/v1")]
    [InlineData("ftp://10.0.0.5/v1")]
    public async Task Uc_adresi_tam_http_adresi_olmali(string? endpoint)
    {
        (await Should.ThrowAsync<BusinessException>(() => GetRequiredService<IAiProviderAppService>().CreateAsync(Own(endpoint))))
            .Code.ShouldBe(PlatformDomainErrorCodes.AiProviderEndpointInvalid);
    }

    [Fact]
    public async Task Baglanti_denemesi_hatayi_firlatmaz_ayrintiyla_doner()
    {
        var service = GetRequiredService<IAiProviderAppService>();
        // 9 (discard) yerelde açık değildir: bağlantı hemen reddedilir.
        var created = await service.CreateAsync(Own("http://127.0.0.1:9/v1"));

        var result = await service.TestConnectionAsync(created.Id);

        result.Success.ShouldBeFalse();
        result.Message.ShouldNotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task Diger_turlerde_uc_tutulmaz()
    {
        var created = await GetRequiredService<IAiProviderAppService>().CreateAsync(new CreateUpdateAiProviderConfigDto
        {
            Provider = AiProviderType.DeepSeek,
            DisplayName = "DeepSeek",
            Model = "deepseek-chat",
            Endpoint = "http://10.0.0.5:8000/v1",
            IsEnabled = true
        });

        created.Endpoint.ShouldBeNull();
    }
}
