using System;

namespace Apya.Platform.Tenants;

/// <summary>Hesabın salt okunur durumu — her sayfadaki şerit ve Paketim için.</summary>
public class ReadOnlyStateDto
{
    public bool IsReadOnly { get; set; }

    /// <summary>Kilidi koyan denemenin bitiş tarihi. Host elle kilitlediyse <c>null</c>.</summary>
    public DateTime? TrialEndedOn { get; set; }
}
