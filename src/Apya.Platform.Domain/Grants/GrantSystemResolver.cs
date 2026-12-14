using System.Collections.Generic;
using System.Linq;

namespace Apya.Platform.Grants;

/// <summary>
/// Programda geçerli adresler: programın kendi adresleri ve programın aynı amaçla geçersiz kılmadığı
/// kurum adresleri. "Diğer" amaçlı adres geçersiz kılmaz; ikisi birlikte durur.
/// </summary>
public static class GrantSystemResolver
{
    public static List<GrantSystem> Resolve(
        IEnumerable<GrantIssuerSystem> issuerSystems, IReadOnlyCollection<GrantProgramSystem> programSystems)
    {
        var overridden = programSystems.Select(s => s.Purpose)
            .Where(p => p != GrantSystemPurpose.Diger).ToHashSet();

        return issuerSystems.Where(s => !overridden.Contains(s.Purpose))
            .Concat<GrantSystem>(programSystems)
            .OrderBy(s => s.Purpose).ThenBy(s => s.Name)
            .ToList();
    }
}
