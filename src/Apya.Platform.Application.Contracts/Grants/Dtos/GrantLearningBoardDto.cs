using System;
using System.Collections.Generic;

namespace Apya.Platform.Grants.Dtos;

/// <summary>
/// Öneri karnesi: son <see cref="Days"/> günde kurumların programlara tepkisi ve bu tepkilerin skor
/// boyutlarıyla ilişkisi. "Uygun kurum" ve boyut değerleri BUGÜNKÜ profil ve ağırlıklarla hesaplanır;
/// tepkiler pencere içindeki kayıtlardan sayılır.
/// </summary>
public class GrantLearningBoardDto
{
    public int Days { get; set; }

    /// <summary>Sayılan kurum (kiracı) sayısı.</summary>
    public int TenantCount { get; set; }

    public List<GrantLearningProgramDto> Programs { get; set; } = new();

    public List<GrantLearningDimensionDto> Dimensions { get; set; } = new();
}

/// <summary>Bir programın karnesi; tüm sayılar kurum sayısıdır (aynı kurumun iki ilgisi bir sayılır).</summary>
public class GrantLearningProgramDto
{
    public Guid GrantId { get; set; }
    public string Name { get; set; } = null!;
    public string Issuer { get; set; } = null!;

    /// <summary>Açık çağrısı varsa akışında bu programı uygun gören kurum sayısı; açık çağrı yoksa null.</summary>
    public int? SuitableTenants { get; set; }

    /// <summary>Danışmanın "Firmalara gönder" ile önerdiği kurum sayısı.</summary>
    public int HostRecommended { get; set; }

    /// <summary>İlgi bildiren (geri çekmemiş), takibe alan ya da başvuran kurum sayısı.</summary>
    public int Interested { get; set; }

    /// <summary>Çağrıdaki son tepkisi "İlgilenmiyorum" olan kurum sayısı.</summary>
    public int Dismissed { get; set; }

    /// <summary>Kapatma gerekçeleri, çoktan aza.</summary>
    public List<GrantLearningReasonCountDto> DismissReasons { get; set; } = new();
}

public class GrantLearningReasonCountDto
{
    public GrantDismissReason Reason { get; set; }
    public int Count { get; set; }
}

/// <summary>
/// Bir skor boyutunun, ilgilenilen programlarla "alan dışı" denen programlarda ortalama değeri.
/// Fark büyükse boyut ilgiyi iyi ayırt ediyor; küçükse ya da tersse ağırlığına bakmaya değer.
/// </summary>
public class GrantLearningDimensionDto
{
    public GrantMatchDimension Dimension { get; set; }

    /// <summary>Boyutun hesaba girdiği ilgi (kurum, program) çifti sayısı.</summary>
    public int LikedCount { get; set; }

    /// <summary>İlgilenilen çiftlerde ortalama boyut değeri (0-100); çift yoksa null.</summary>
    public int? LikedAverage { get; set; }

    /// <summary>Boyutun hesaba girdiği "alan dışı" çifti sayısı.</summary>
    public int OutOfScopeCount { get; set; }

    /// <summary>"Alan dışı" denen çiftlerde ortalama boyut değeri (0-100); çift yoksa null.</summary>
    public int? OutOfScopeAverage { get; set; }
}
