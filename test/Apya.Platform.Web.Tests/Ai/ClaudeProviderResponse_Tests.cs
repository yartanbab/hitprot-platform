using System.Text.Json;
using Shouldly;
using Xunit;
using Apya.Platform.Ai.Providers;

namespace Apya.Platform.Ai;

/// <summary>
/// Claude yanıtından metin okuma. Yeni modellerde düşünme her zaman açık: içerik metinden önce
/// (varsayılanda boş) thinking blokları taşır. İlk bloğu metin sanmak KeyNotFoundException veriyordu.
/// </summary>
public class ClaudeProviderResponse_Tests
{
    private static string Extract(string json)
    {
        using var doc = JsonDocument.Parse(json);
        return ClaudeProvider.ExtractText(doc.RootElement);
    }

    [Fact]
    public void Dusunme_bloklari_atlanir_metin_bloklari_birlesir()
        => Extract("""
            {"content":[
              {"type":"thinking","thinking":"","signature":"x"},
              {"type":"text","text":"{\"items\":"},
              {"type":"thinking","thinking":""},
              {"type":"text","text":"[]}"}
            ],"stop_reason":"end_turn"}
            """).ShouldBe("{\"items\":[]}");

    [Fact]
    public void Icerik_yoksa_bos_doner()
        => Extract("{\"content\":[{\"type\":\"thinking\",\"thinking\":\"\"}]}").ShouldBe(string.Empty);
}
