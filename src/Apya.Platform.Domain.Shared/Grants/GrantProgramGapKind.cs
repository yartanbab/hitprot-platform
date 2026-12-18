namespace Apya.Platform.Grants;

/// <summary>Program künyesinde eksik sayılan bilgi. Eksik, danışanın dosyasında boş bir bölüm görmesi demektir.</summary>
public enum GrantProgramGapKind
{
    /// <summary>Yayın için zorunlu alan boş (bkz. GrantPublishRequirements).</summary>
    MissingField = 0,

    /// <summary>Programa aşama şablonu seçilmemiş: hiçbir aşamanın yapılacağı yok.</summary>
    NoStageTemplate = 1,

    /// <summary>Şablon var ama bir aşamada yapılacak tanımlı değil.</summary>
    NoTasksInPhase = 2,

    /// <summary>Zorunlu evrak listesi boş.</summary>
    NoDocuments = 3,

    /// <summary>Desteklenen harcama kalemi girilmemiş.</summary>
    NoCostItems = 4,

    /// <summary>Başvuru, yürütme ya da raporlama için adres yok: danışan işi nerede yapacağını göremez.</summary>
    NoSystem = 5,

    /// <summary>Rapor kuralının şablonu yok ya da şablon dosyası künyeden kaldırılmış.</summary>
    NoReportTemplate = 6
}
