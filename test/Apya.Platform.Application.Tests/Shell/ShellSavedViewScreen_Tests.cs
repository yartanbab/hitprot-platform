using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Apya.Platform.Application.Shell;
using Apya.Platform.Shell.Dtos;
using NSubstitute;
using Shouldly;
using Volo.Abp.SettingManagement;
using Xunit;

namespace Apya.Platform.Tests.Application.Shell;

/// <summary>
/// Kayıtlı görünümün ekran adresi (ShellAppService.NormalizeScreen). Sonuç işletim
/// sisteminden bağımsız olmalı: Linux'ta .NET "/Tasks"ı mutlak adres ("file:///Tasks") sayar.
/// </summary>
public class ShellSavedViewScreen_Tests
{
    /// <summary>SetSavedViewsAsync yalnız ayar yöneticisini kullanır; diğer bağımlılıklar gerekmez.</summary>
    private static async Task<string?> SaveAsync(string screen)
    {
        var service = new ShellAppService(
            null!, Substitute.For<ISettingManager>(), null!, null!, null!, null!, null!, null!, null!, null!, null!);

        var saved = await service.SetSavedViewsAsync(
            new List<ShellSavedViewDto> { new() { Name = "Görünüm", Screen = screen } });

        return saved.SingleOrDefault()?.Screen;
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/Tasks")]
    [InlineData("/Tasks?x=1")]
    [InlineData("/Projects?view=list&ad=%C4%B0%C5%9F")]
    public async Task Site_ici_yol_aynen_saklanir(string screen)
    {
        (await SaveAsync(screen)).ShouldBe(screen);
    }

    /// <summary>Host hiçbir biçimde saklanmaz; yalnız yol kalır.</summary>
    [Theory]
    [InlineData("https://evil.example/Tasks?x=1", "/Tasks")]
    [InlineData("//evil.example/Tasks", "/Tasks")]
    [InlineData("/\\evil.example/Tasks", "/Tasks")]
    [InlineData("//evil.example", "/")]
    [InlineData("/\\evil.example", "/")]
    public async Task Baska_site_adresinin_yalniz_yolu_kalir(string screen, string expected)
    {
        (await SaveAsync(screen)).ShouldBe(expected);
    }

    [Theory]
    [InlineData("Tasks")]
    [InlineData("javascript:alert(1)")]
    public async Task Yol_olmayan_deger_elenir(string screen)
    {
        (await SaveAsync(screen)).ShouldBeNull();
    }
}
