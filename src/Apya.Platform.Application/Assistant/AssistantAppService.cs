using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Apya.Platform.Assistant.Dtos;
using Apya.Platform.Search;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp.Auditing;

namespace Apya.Platform.Assistant;

/// <summary>
/// Apya Asistan (bkz. <see cref="IAssistantAppService"/>). Eşleştirme <see cref="AssistantMatcher"/>'da;
/// burada izin süzgeci, cevap basamakları ve kayıt araması var.
///
/// <para>Denetim kaydı KAPALI: ABP, POST isteğinin parametrelerini denetim kaydına yazar; kullanıcının yazdığı
/// soru orada birikirdi. Kayıt araması da aynı istek içinde çağrıldığı için kendi kapsamında çalışır
/// (bkz. <see cref="FindRecordsAsync"/>).</para>
/// </summary>
[Authorize]
[DisableAuditing]
public class AssistantAppService : PlatformAppService, IAssistantAppService
{
    private const int MaxOptions = 5;
    private const int MaxCandidates = 3;
    private const int MaxRecords = 5;

    /// <summary>Kayıt aramasına verilecek kelimenin en kısa boyu: kısa parça her ada takılır.</summary>
    private const int MinRecordWordLength = 4;

    private static readonly AssistantMatcher Matcher = new(AssistantCatalog.All);

    private readonly IRecordSearchAppService _recordSearch;
    private readonly IAuditingManager _auditingManager;
    private readonly AssistantLiveAnswers _liveAnswers;

    public AssistantAppService(
        IRecordSearchAppService recordSearch, IAuditingManager auditingManager, AssistantLiveAnswers liveAnswers)
    {
        _recordSearch = recordSearch;
        _auditingManager = auditingManager;
        _liveAnswers = liveAnswers;
    }

    public async Task<AssistantReplyDto> GetStartAsync(string? page)
    {
        var topic = AssistantTopic.OfPage(page);
        var keys = topic == null
            ? AssistantCatalog.Starters
            : QuestionsAbout(topic.Concept).Take(MaxCandidates).Concat(AssistantCatalog.Starters);

        return new AssistantReplyDto
        {
            Outcome = AssistantOutcome.Start,
            Message = L["Assistant:Start"],
            Options = await ToOptionsAsync(keys, MaxOptions)
        };
    }

    public async Task<AssistantReplyDto> GetAnswerAsync(string key)
    {
        var question = AssistantCatalog.Find(key);
        return question == null
            ? await UnknownAsync(new List<RecordSearchResultDto>())
            : await AnswerAsync(question, Matcher.TopicsOf(question));
    }

    public async Task<AssistantReplyDto> AskAsync(AskAssistantInput input)
    {
        var match = Matcher.Match(input.Text, InheritedTopics(input));
        var reply = await ReplyAsync(match);
        reply.Context = ToContext(match.Topics) ?? reply.Context;
        return reply;
    }

    private async Task<AssistantReplyDto> ReplyAsync(AssistantMatch match)
    {
        if (match.Kind == AssistantMatchKind.Answer)
        {
            var answer = await AnswerAsync(match.Ranking[0].Question, match.Topics);
            answer.Corrected = match.Corrected;
            answer.Alternatives = await ToOptionsAsync(match.Ranking.Skip(1).Where(s => s.Value > 0).Select(s => s.Question.Key), MaxCandidates);
            return answer;
        }

        if (match.AsksPage) { return await PageAsync(AssistantTopic.Of(match.Topics[0])); }

        var records = await FindRecordsAsync(match.UnknownWords);
        if (match.Kind == AssistantMatchKind.Candidates)
        {
            var candidates = match.Ranking.Take(MaxCandidates).Where(s => s.Value > 0).Select(s => s.Question).ToList();
            var options = await ToOptionsAsync(candidates.Select(q => q.Key), MaxCandidates);
            return options.Count == 0
                ? Forbidden(candidates[0])
                : new AssistantReplyDto
                {
                    Outcome = AssistantOutcome.Candidates, Message = L["Assistant:DidYouMean"],
                    Options = options, Records = records
                };
        }

        return match.Kind == AssistantMatchKind.Topic
            ? await TopicAsync(match, records)
            : await UnknownAsync(records);
    }

    private async Task<AssistantReplyDto> AnswerAsync(AssistantQuestion question, IReadOnlyList<AssistantConcept> topics)
    {
        if (!await CanUseAsync(question.Permission)) { return Forbidden(question); }

        // Canlı bilgi kurumundur; merkez bağlamında hazır metin kalır.
        var live = CurrentTenant.Id.HasValue && CurrentUser.Id is { } userId
            ? await _liveAnswers.FindAsync(question.Key, userId)
            : null;

        return new AssistantReplyDto
        {
            Outcome = AssistantOutcome.Answer,
            Message = L[question.TitleKey],
            Steps = live ?? L[question.AnswerKey].Value.Split('\n').ToList(),
            IsLive = live != null,
            Action = question.Url == null
                ? null
                : new AssistantActionDto { Label = L[question.ActionKey], Url = question.Url, IsModal = question.IsModal },
            Options = await ToOptionsAsync(question.Related, MaxOptions),
            Context = ToContext(topics)
        };
    }

    /// <summary>Konu tanındı ama istenen işin hazır cevabı yok ("faturayı sil"): konunun soruları ve sayfası.</summary>
    private async Task<AssistantReplyDto> TopicAsync(AssistantMatch match, List<RecordSearchResultDto> records)
    {
        var topic = AssistantTopic.Of(match.Topics[0]);
        var title = L[topic.TitleKey].Value;
        return new AssistantReplyDto
        {
            Outcome = AssistantOutcome.Topic,
            Message = L["Assistant:TopicOnly", title],
            Action = await CanUseAsync(topic.Permission)
                ? new AssistantActionDto { Label = L["Assistant:OpenPage", title], Url = topic.Url }
                : null,
            Options = await ToOptionsAsync(QuestionsAbout(topic.Concept), MaxOptions),
            Records = records
        };
    }

    /// <summary>"Faturalar nerede": cevap konunun sayfasıdır, altında o konunun soruları durur.</summary>
    private async Task<AssistantReplyDto> PageAsync(AssistantTopic topic)
    {
        var title = L[topic.TitleKey].Value;
        if (!await CanUseAsync(topic.Permission))
        {
            return new AssistantReplyDto { Outcome = AssistantOutcome.Forbidden, Message = L["Assistant:TopicPage:Forbidden", title] };
        }

        return new AssistantReplyDto
        {
            Outcome = AssistantOutcome.Candidates,
            Message = L["Assistant:TopicPage", title],
            Action = new AssistantActionDto { Label = L["Assistant:OpenPage", title], Url = topic.Url },
            Options = await ToOptionsAsync(QuestionsAbout(topic.Concept), MaxOptions)
        };
    }

    private async Task<AssistantReplyDto> UnknownAsync(List<RecordSearchResultDto> records) => new()
    {
        Outcome = AssistantOutcome.Unknown,
        Message = records.Count > 0 ? L["Assistant:OnlyRecords"] : L["Assistant:Unknown"],
        Options = await ToOptionsAsync(AssistantCatalog.Starters, MaxOptions),
        Records = records
    };

    private AssistantReplyDto Forbidden(AssistantQuestion question) => new()
    {
        Outcome = AssistantOutcome.Forbidden,
        Message = L["Assistant:Forbidden", L[question.TitleKey].Value]
    };

    /// <summary>
    /// Tanınmayan kelimeleri Ctrl K aramasına sorar: "Kapadokya projesi nerede" → Kapadokya. İzin ve kiracı
    /// süzgeci o servisindir.
    /// </summary>
    private async Task<List<RecordSearchResultDto>> FindRecordsAsync(IReadOnlyList<string> unknownWords)
    {
        var word = unknownWords.Where(w => w.Length >= MinRecordWordLength).OrderByDescending(w => w.Length).FirstOrDefault();
        if (word == null) { return new List<RecordSearchResultDto>(); }

        // Kaydedilmeyen ayrı kapsam: aramanın (ve çağırdığı görev listesinin) parametreleri buraya yazılıp atılır.
        using (_auditingManager.BeginScope())
        {
            return (await _recordSearch.SearchAsync(word)).Take(MaxRecords).ToList();
        }
    }

    private async Task<List<AssistantOptionDto>> ToOptionsAsync(IEnumerable<string> keys, int max)
    {
        var options = new List<AssistantOptionDto>();
        foreach (var question in keys.Distinct().Select(AssistantCatalog.Find).OfType<AssistantQuestion>())
        {
            if (options.Count == max) { break; }
            if (!await CanUseAsync(question.Permission)) { continue; }
            options.Add(new AssistantOptionDto { Key = question.Key, Title = L[question.TitleKey] });
        }

        return options;
    }

    private async Task<bool> CanUseAsync(string? permission)
        => permission == null || await AuthorizationService.IsGrantedAsync(permission);

    /// <summary>Konunun soruları, ardından onların sonraki adımları.</summary>
    private static IEnumerable<string> QuestionsAbout(AssistantConcept topic)
    {
        var questions = AssistantCatalog.All.Where(q => Matcher.TopicsOf(q).Contains(topic)).ToList();
        return questions.Select(q => q.Key).Concat(questions.SelectMany(q => q.Related));
    }

    private static List<AssistantConcept> InheritedTopics(AskAssistantInput input)
    {
        var previous = (input.Context ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(name => Enum.TryParse<AssistantConcept>(name, out var c) && Enum.IsDefined(c) ? c : (AssistantConcept?)null)
            .OfType<AssistantConcept>()
            .Where(AssistantVocabulary.IsTopic)
            .ToList();
        if (previous.Count > 0) { return previous; }

        return AssistantTopic.OfPage(input.Page) is { } page
            ? new List<AssistantConcept> { page.Concept }
            : new List<AssistantConcept>();
    }

    private static string? ToContext(IReadOnlyList<AssistantConcept> topics)
        => topics.Count == 0 ? null : string.Join(',', topics.Take(3));
}
