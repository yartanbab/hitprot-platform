using System;
using System.Collections.Generic;
using System.Linq;

namespace Apya.Platform.Assistant;

/// <summary>Soru olmayan söz: karşılığı tr.json'da <c>Assistant:S:{ad}</c>.</summary>
public enum AssistantSmallTalk
{
    Greeting,
    Thanks,
    Bye,
    HowAreYou,
    WhoAreYou,
    WhatCanYouDo,
    Okay,
    Unhappy
}

/// <summary>
/// Katalogdan ÖNCE bakılan kalıplar (APL-1271): selam, teşekkür ve terim sözlüğü. Kavram sözlüğüne
/// (<see cref="AssistantVocabulary"/>) girmezler: orada her yeni kavram bütün soruların puanını oynatır.
/// </summary>
public static class AssistantPhrases
{
    public const string SmallTalkPrefix = "Assistant:S:";

    /// <summary>Kalıplar katlanmış yazılır; <c>*</c> ile biten kelime ek alabilir. Uzun kalıp önce denenir.</summary>
    private static readonly (AssistantSmallTalk Kind, string[][] Phrases)[] SmallTalk =
        new[]
        {
            (AssistantSmallTalk.Greeting, "merhaba* asistan|merhaba*|selam*|selamun aleykum|aleykum selam|gunaydin|iyi gunler|iyi aksamlar|iyi geceler|iyi calismalar|kolay gelsin|hey|slm|mrb|mrhb"),
            (AssistantSmallTalk.Thanks, "cok tesekkur* ederim|cok tesekkur*|tesekkur* ederim|tesekkur* ederiz|tesekkur*|cok sag ol|sag ol|sag olun|sagol*|cok sagol|eyvallah|tsk|tskler|eline saglik|ellerine saglik|super|harika"),
            (AssistantSmallTalk.Bye, "gorusuruz|gorusmek uzere|hosca kal|hoscakal|gule gule|bay bay|bye"),
            (AssistantSmallTalk.HowAreYou, "nasilsin*|naber|ne haber|nasil gidiyor"),
            (AssistantSmallTalk.WhoAreYou, "sen kimsin|kimsin sen|kimsin*|adin ne|ismin ne|sen nesin|nesin sen|robot musun|insan misin|yapay zeka misin|sen yapay zeka misin|gercek misin|kiminle konusuyorum"),
            (AssistantSmallTalk.WhatCanYouDo, "neler yapabilirsin*|ne yapabilirsin*|neler yapabiliyorsun|ne yapabiliyorsun|neler biliyorsun|ne biliyorsun|neler sorabilirim|ne sorabilirim|sana ne sorabilirim|nasil yardimci olursun|bana yardim et"),
            (AssistantSmallTalk.Okay, "tamam|tmm|anladim|peki|ok|oldu|hallettim|olur"),
            (AssistantSmallTalk.Unhappy, "anlamadin*|anlamiyorsun*|ise yaramadi|isime yaramadi|yaramadi|yanlis cevap*|cevap yanlis|sacma*|yanlis anladin*|bu degil|aradigim bu degil")
        }.Select(g => (g.Item1, g.Item2.Split('|').Select(p => p.Split(' ')).ToArray())).ToArray();

    /// <summary>Anlam soran sözler.</summary>
    private static readonly string[][] Asking =
        "ne demektir|ne demek|demek ne|ne anlama geliyor|ne anlama gelir|ne anlama|anlami nedir|anlami ne|anlami|nedir|ne ola ki|tanimi|acikla*|neyi ifade eder|ne ise yarar"
            .Split('|').Select(p => p.Split(' ')).OrderByDescending(p => p.Length).ToArray();

    /// <summary>
    /// Cümledeki selam ya da teşekkürü ayırır: "merhaba fatura nasıl eklerim" → Greeting + "fatura nasıl eklerim".
    /// Öteki sözler ("tamam", "kimsin") yalnız cümle onlardan ibaretse tanınır; "tamam" içeren bir soru sorudur.
    /// </summary>
    public static (AssistantSmallTalk? Kind, string Remaining) SplitSmallTalk(string text)
    {
        var words = AssistantMatcher.SplitWords(text);
        AssistantSmallTalk? kind = null;

        while (true)
        {
            // Yazılış sırasındaki ilk söz cevabı belirler: "teşekkürler iyi günler" teşekkürdür.
            var found = SmallTalk
                .SelectMany(g => g.Phrases.Select(p => (g.Kind, Length: p.Length, At: IndexOf(words, p))))
                .Where(f => f.At >= 0)
                .OrderBy(f => f.At).ThenByDescending(f => f.Length)
                .FirstOrDefault(f => words.Count == f.Length || IsPoliteness(f.Kind));
            if (found.Length == 0) { break; }

            kind ??= found.Kind;
            words.RemoveRange(found.At, found.Length);
        }

        // Yalnız dolgu kaldıysa ("merhaba bir şey soracaktım" değil, "merhaba ben") söz tek başınadır.
        var onlySmallTalk = kind != null && words.All(w => AssistantVocabulary.IsExactFiller(w.Folded));
        return kind == null ? (null, text) : (kind, onlySmallTalk ? string.Empty : string.Join(' ', words.Select(w => w.Raw)));
    }

    /// <summary>
    /// Sorulan terim. <c>Asked</c>: anlamı açıkça soruldu ("teminat ne demek") ve cevap kesindir; değilse cümle
    /// yalnız terimden ibarettir ("teminat mektubu") ve katalogda cevabı yoksa açıklanır.
    /// </summary>
    public static (AssistantTerm Term, bool Asked)? FindTerm(string text)
    {
        var words = AssistantMatcher.SplitWords(text);
        var asked = false;
        foreach (var phrase in Asking)
        {
            var at = IndexOf(words, phrase);
            if (at < 0) { continue; }
            words.RemoveRange(at, phrase.Length);
            asked = true;
        }

        var found = AssistantGlossary.All
            .SelectMany(t => t.Names.Select(n => n.Split(' ')).Select(n => (Term: t, n.Length, At: IndexOfRoots(words, n))))
            .Where(f => f.At >= 0)
            .OrderByDescending(f => f.Length).ThenBy(f => f.Term.OnlyWhenAsked)
            .FirstOrDefault();
        if (found.Term == null || (!asked && found.Term.OnlyWhenAsked)) { return null; }

        words.RemoveRange(found.At, found.Length);
        var alone = words.All(w => AssistantVocabulary.IsExactFiller(w.Folded));

        // "Hibe puanı nedir" hibeyi değil puanı sorar: gündelik terim ancak cümlede tek başınaysa açıklanır.
        return alone || (asked && !found.Term.OnlyWhenAsked) ? (found.Term, asked) : null;
    }

    private static bool IsPoliteness(AssistantSmallTalk kind)
        => kind is AssistantSmallTalk.Greeting or AssistantSmallTalk.Thanks or AssistantSmallTalk.Bye;

    private static int IndexOf(List<(string Raw, string Folded)> words, string[] phrase)
        => IndexOf(words, phrase, static (word, part) => part.EndsWith('*')
            ? word.StartsWith(part[..^1], StringComparison.Ordinal) || IsTypoOf(word, part[..^1])
            : word == part || IsTypoOf(word, part));

    /// <summary>Terim kökleri: üç harfe kadar birebir ("trl", "ar ge"), uzunlarda ek ve bir yazım hatası serbest.</summary>
    private static int IndexOfRoots(List<(string Raw, string Folded)> words, string[] roots)
        => IndexOf(words, roots, static (word, root) => root.Length <= 3
            ? word == root
            : word.StartsWith(root, StringComparison.Ordinal)
              || (root.Length >= 5 && word.Length >= 4 && word[0] == root[0] && AssistantTextDistance.ToBestPrefix(root, word) <= 1));

    private static int IndexOf(List<(string Raw, string Folded)> words, string[] phrase, Func<string, string, bool> same)
    {
        for (var i = 0; i + phrase.Length <= words.Count; i++)
        {
            if (phrase.Select((part, k) => same(words[i + k].Folded, part)).All(x => x)) { return i; }
        }

        return -1;
    }

    /// <summary>"merhba", "tesekürler": ilk harf aynı, beş harften uzun kelimede bir hata.</summary>
    private static bool IsTypoOf(string word, string part)
        => part.Length >= 5 && word.Length >= 4 && word[0] == part[0] && AssistantTextDistance.Full(part, word) <= 1;
}
