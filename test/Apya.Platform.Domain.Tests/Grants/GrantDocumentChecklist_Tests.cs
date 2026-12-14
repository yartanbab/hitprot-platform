using System;
using System.Linq;
using Shouldly;
using Xunit;
using Apya.Platform.Grants;

namespace Apya.Platform.Tests.Domain.Grants;

/// <summary>Başvurunun evrak listesinde hangi program şartı eksik — aynı evrak iki kez eklenmemeli.</summary>
public class GrantDocumentChecklist_Tests
{
    private static GrantDocumentRequirement Requirement(string name) => new(Guid.NewGuid(), Guid.NewGuid(), 0, name);

    private static GrantApplicationDocument Document(string name, Guid? requirementId) => new(
        Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), requirementId, name,
        GrantDocumentObligation.Zorunlu, GrantPartyRole.Firma, requiresESignature: false, order: 0);

    private static string[] Missing(GrantApplicationDocument[] documents, params GrantDocumentRequirement[] requirements)
        => GrantDocumentChecklistManager.FindMissing(documents, requirements).Select(r => r.Name).ToArray();

    [Fact]
    public void Kimligi_Listede_Olan_Sart_Eksik_Degildir()
    {
        var known = Requirement("Başvuru formu");

        Missing([Document("Başvuru formu", known.Id)], known, Requirement("Bütçe tablosu")).ShouldBe(["Bütçe tablosu"]);
    }

    /// <summary>Program geçmişte kaydedildiyse başvuru eski kimliği taşır; ad aynıysa evrak aynıdır.</summary>
    [Fact]
    public void Kimligi_Degismis_Sart_Adiyla_Taninir()
        => Missing([Document("Başvuru formu", Guid.NewGuid())], Requirement("Başvuru formu")).ShouldBeEmpty();

    /// <summary>Kurumun istediği ek belge program şartının yerini tutmaz.</summary>
    [Fact]
    public void Elle_Eklenen_Ayni_Adli_Evrak_Sartin_Yerine_Gecmez()
        => Missing([Document("Başvuru formu", null)], Requirement("Başvuru formu")).ShouldBe(["Başvuru formu"]);

    /// <summary>Programda aynı adlı iki ayrı şart varsa biri listedeyken öteki eksik sayılır.</summary>
    [Fact]
    public void Ayni_Adli_Iki_Guncel_Sarttan_Listede_Olmayan_Eksiktir()
    {
        var first = Requirement("Beyan");

        Missing([Document("Beyan", first.Id)], first, Requirement("Beyan")).ShouldBe(["Beyan"]);
        Missing([Document("Beyan", Guid.NewGuid())], first, Requirement("Beyan")).ShouldBe(["Beyan"]);
    }
}
