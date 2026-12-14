using System;
using System.Collections.Generic;
using System.Linq;
using Apya.Platform.Assistant;

namespace Apya.Platform.Application.Tests.Assistant;

/// <summary>Sabit tohumlu yazım hatası üreteci: harf düşürme, yanındaki tuşa basma, yer değiştirme, çift basma.</summary>
internal sealed class TypoGenerator
{
    private static readonly Dictionary<char, string> Neighbours = new()
    {
        ['a'] = "sq", ['s'] = "ad", ['d'] = "sf", ['f'] = "dg", ['g'] = "fh", ['h'] = "gj", ['j'] = "hk", ['k'] = "jl",
        ['l'] = "ki", ['e'] = "wr", ['r'] = "et", ['t'] = "ry", ['y'] = "tu", ['u'] = "yi", ['i'] = "uo", ['o'] = "ip",
        ['p'] = "o", ['b'] = "vn", ['n'] = "bm", ['m'] = "n", ['v'] = "cb", ['c'] = "xv", ['z'] = "x"
    };

    private long _seed;

    public TypoGenerator(long seed) => _seed = seed;

    private int Next(int max)
    {
        _seed = (_seed * 1103515245 + 12345) % 2147483648;
        return (int)(_seed * (double)max / 2147483648);
    }

    public string Damage(string text, int typos)
    {
        var words = text.Split(' ');
        var candidates = Enumerable.Range(0, words.Length).Where(i => words[i].Length >= 5).ToList();
        for (var n = 0; n < typos && candidates.Count > 0; n++)
        {
            var pick = Next(candidates.Count);
            var index = candidates[pick];
            candidates.RemoveAt(pick);
            words[index] = DamageWord(words[index]);
        }

        return string.Join(' ', words);
    }

    private string DamageWord(string word)
    {
        var at = 1 + Next(Math.Min(word.Length, 6) - 1);
        switch (Next(4))
        {
            case 0:
                return word.Remove(at, 1);
            case 1:
                var near = Neighbours.GetValueOrDefault(AssistantVocabulary.Fold(word[at].ToString())[0], "e");
                return word.Remove(at, 1).Insert(at, near[Next(near.Length)].ToString());
            case 2 when at + 1 < word.Length:
                return word[..at] + word[at + 1] + word[at] + word[(at + 2)..];
            default:
                return word.Insert(at, word[at].ToString());
        }
    }
}
