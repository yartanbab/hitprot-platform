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

    /// <summary>"Hangisini yapamıyorsunuz?" adayının anahtarı: tıklanınca yapılışı değil nedeni anlatılır.</summary>
    private const string WhyKeyPrefix = "Why:";

    /// <summary>Takip bağlamında son cevabın sorusu: ardından gelen "yapamıyorum" onu sorar.</summary>
    private const char ContextQuestionMark = '=';

    /// <summary>Ne yapılamadığı hiç anlaşılmadığında sorulan işler.</summary>
    private static readonly string[] WhyStarters = { "TaskCreate", "ProjectCreate", "ExpenseCreate", "DocumentUpload", "UserCreate" };

    private static readonly AssistantMatcher Matcher = new(AssistantCatalog.All);

    private readonly IRecordSearchAppService _recordSearch;
    private readonly IAuditingManager _auditingManager;
    private readonly AssistantLiveAnswers _liveAnswers;
    private readonly AssistantDiagnosis _diagnosis;
    private readonly AssistantRecords _records;
    private readonly AssistantLists _lists;

    public AssistantAppService(
        IRecordSearchAppService recordSearch, IAuditingManager auditingManager, AssistantLiveAnswers liveAnswers,
        AssistantDiagnosis diagnosis, AssistantRecords records, AssistantLists lists)
    {
        _recordSearch = recordSearch;
        _auditingManager = auditingManager;
        _liveAnswers = liveAnswers;
        _diagnosis = diagnosis;
        _records = records;
        _lists = lists;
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
        if (key.StartsWith(WhyKeyPrefix, StringComparison.Ordinal) && AssistantCatalog.Find(key[WhyKeyPrefix.Length..]) is { } blocked)
        {
            return await WhyAsync(blocked);
        }

        if (AssistantRecordRef.OfKey(key) is { } asked) { return await RecordAsync(asked.Record, asked.Aspect); }

        if (AssistantListQuery.OfKey(key) is { } list && await ListAsync(list) is { } page) { return page; }

        var question = AssistantCatalog.Find(key);
        return question == null
            ? await UnknownAsync(new List<RecordSearchResultDto>())
            : await AnswerAsync(question, Matcher.TopicsOf(question));
    }

    public async Task<AssistantReplyDto> AskAsync(AskAssistantInput input)
    {
        var (smallTalk, text) = AssistantPhrases.SplitSmallTalk(input.Text);
        if (smallTalk != null && text.Length == 0) { return await SmallTalkAsync(smallTalk.Value); }

        var term = AssistantPhrases.FindTerm(text);
        if (term is { Asked: true }) { return await TermAsync(term.Value.Term); }

        if (await ListAsync(text, input) is { } list) { return list; }
        if (await RecordAsync(text, input) is { } record) { return record; }

        var match = Matcher.Match(text, InheritedTopics(input));
        if (match.IsBlocked) { return await WhyAsync(match, input.Context); }
        if (term != null && match.Kind != AssistantMatchKind.Answer) { return await TermAsync(term.Value.Term); }

        var reply = await ReplyAsync(match);
        reply.Context ??= ToContext(match.Topics);
        return reply;
    }

    /// <summary>"En uygun 3 hibe", ardından "başka var mı", "ikincisi"; liste sorulmuyorsa null.</summary>
    private async Task<AssistantReplyDto?> ListAsync(string text, AskAssistantInput input)
    {
        var previous = AssistantListQuery.OfContext(input.Context);
        if (AssistantListQuestion.ParsePick(text, previous) is { } pick) { return await ListAsync(pick.Query, previous, pick.Aspect); }
        if (AssistantListQuestion.Parse(text, previous, InheritedTopics(input)) is not { } query) { return null; }

        // "İkincisi": tek kayıt soruluyor; kendi cevabı (durum, bütçe, görevler) açılır, liste bağlamda kalır.
        var isPicked = previous != null && query with { Skip = previous.Skip, Take = previous.Take } == previous && query.Take == 1 && previous.Take > 1;
        return await ListAsync(query, isPicked ? previous : null);
    }

    private async Task<AssistantReplyDto?> ListAsync(AssistantListQuery query, AssistantListQuery? pickedFrom = null, AssistantAspect aspect = AssistantAspect.Status)
    {
        // Listeler kurumundur; merkez bağlamında hazır sorular kalır.
        if (!CurrentTenant.Id.HasValue || CurrentUser.Id is not { } userId) { return null; }

        if (await _diagnosis.PermissionAsync(AssistantLists.PermissionOf(query.List)) is { } cause)
        {
            return new AssistantReplyDto { Outcome = AssistantOutcome.Forbidden, Message = string.Join(' ', cause.Lines), Action = cause.Action };
        }

        var page = await _lists.ReadAsync(query, userId);
        if (page.Total == 0 && query.List == AssistantList.Tasks && !query.Filter.HasFlag(AssistantListFilter.Everyone))
        {
            page = await _lists.ReadAsync(query with { Filter = query.Filter | AssistantListFilter.Everyone }, userId);
        }

        if (pickedFrom != null && page.Items is [{ Record: { } record }])
        {
            var picked = await RecordAsync(record, aspect);
            picked.Context += "," + pickedFrom.ToContext();
            return picked;
        }

        var lines = new List<AssistantLine>();
        if (page.OrderRefused) { lines.Add(L["Assistant:List:NoOrder"]); }
        lines.Add(SummaryOf(page));
        lines.AddRange(page.Items.Select(i => i.Line));
        if (page.MixedCurrency && page.Items.Count > 0) { lines.Add(L["Assistant:List:Mixed"]); }

        query = page.Query;
        var options = new List<AssistantOptionDto>();
        if (page.Items.Count > 0 && query.Skip + page.Items.Count < page.Total)
        {
            var next = query with { Skip = query.Skip + query.Take, Take = Math.Max(query.Take, MaxCandidates) };
            options.Add(new AssistantOptionDto { Key = next.ToKey(), Title = L["Assistant:List:More"] });
        }

        if (page.Total > 1)
        {
            options.AddRange(AssistantLists.Orders[query.List].Where(o => o != query.Order).Take(MaxCandidates).Select(o => new AssistantOptionDto
            {
                Key = (query with { Order = o, Skip = 0 }).ToKey(), Title = L["Assistant:List:Ask", OrderName(query.List, o)]
            }));
        }

        return new AssistantReplyDto
        {
            Outcome = AssistantOutcome.Answer,
            Message = TitleOf(query),
            Steps = TextsOf(lines),
            Links = LinksOf(lines),
            IsLive = true,
            Action = new AssistantActionDto { Label = L["Assistant:List:OpenAll"], Url = AssistantLists.PageOf(query.List) },
            Options = options,
            Context = ToContext(new[] { TopicOf(query.List) }) + "," + query.ToContext()
        };
    }

    private string SummaryOf(AssistantListPage page)
    {
        var (query, count) = (page.Query, page.Items.Count);
        if (page.Total == 0) { return L["Assistant:List:None"]; }
        if (count == 0) { return L["Assistant:List:End", page.Total]; }
        return (query.Skip > 0, count) switch
        {
            (true, 1) => L["Assistant:List:NextOne", page.Total, query.Skip + 1],
            (true, _) => L["Assistant:List:Next", page.Total, query.Skip + 1, query.Skip + count],
            (false, 1) when page.Total > 1 => L["Assistant:List:One", page.Total, OrderName(query.List, query.Order)],
            _ => L["Assistant:List:Summary", page.Total, OrderName(query.List, query.Order), count]
        };
    }

    /// <summary>"En uygun" hibede uyumu, görevde önemi, projede ilerlemeyi anlatır.</summary>
    private string OrderName(AssistantList list, AssistantOrder order)
        => L["Assistant:List:Order:" + order + (order == AssistantOrder.Best ? ":" + list : string.Empty)];

    private string TitleOf(AssistantListQuery query)
    {
        var isEveryone = query.List == AssistantList.Tasks && query.Filter.HasFlag(AssistantListFilter.Everyone);
        var title = L["Assistant:List:List:" + query.List + (isEveryone ? ":Everyone" : string.Empty)].Value;
        var filters = new[] { AssistantListFilter.Overdue, AssistantListFilter.Week, AssistantListFilter.Unpaid }
            .Where(f => query.Filter.HasFlag(f) && AssistantLists.Supports(query.List, f)).Select(f => L["Assistant:List:Filter:" + f].Value);
        return string.Join(" · ", filters.Prepend(title));
    }

    private static AssistantConcept TopicOf(AssistantList list) => list switch
    {
        AssistantList.Grants => AssistantConcept.Grant,
        AssistantList.Applications => AssistantConcept.Application,
        AssistantList.Tasks => AssistantConcept.Task,
        AssistantList.Projects => AssistantConcept.Project,
        AssistantList.Invoices => AssistantConcept.Invoice,
        AssistantList.Expenses => AssistantConcept.Expense,
        AssistantList.Incomes => AssistantConcept.Income,
        _ => AssistantConcept.Company
    };

    private static List<string> TextsOf(IEnumerable<AssistantLine> lines) => lines.Select(l => l.Text).ToList();

    private static List<AssistantLinkDto> LinksOf(IReadOnlyList<AssistantLine>? lines)
        => (lines ?? new List<AssistantLine>()).Select((line, i) => (line, i)).Where(x => x.line.Url != null)
            .Select(x => new AssistantLinkDto { Step = x.i, Url = x.line.Url!, IsModal = x.line.IsModal }).ToList();

    /// <summary>"Kapadokya projesi ne durumda", ardından "bütçesi"; soru bir kaydı anlatmıyorsa null.</summary>
    private async Task<AssistantReplyDto?> RecordAsync(string text, AskAssistantInput input)
    {
        if (AssistantRecordQuestion.Parse(text) is not { } question) { return null; }

        var aspect = question.Aspect ?? AssistantAspect.Status;
        if (question.IsFollowUp)
        {
            var page = AssistantRecordRef.OfPage(input.Page);
            var talked = AssistantRecordRef.OfContext(input.Context);
            if ((question.PointsAtPage ? page ?? talked : talked ?? page) is not { } record) { return null; }
            if (question.Kind == null || question.Kind == record.Kind) { return await RecordAsync(record, aspect); }

            // Projeden sonra "görevi ne durumda" projenin görevlerini sorar; başka tür ("faturası") bu kaydı sormaz.
            return record.Kind == AssistantRecordRef.Project && question.Kind == AssistantRecordRef.Task
                ? await RecordAsync(record, AssistantAspect.Tasks)
                : null;
        }

        var hits = await _records.FindAsync(question);
        if (hits.Count <= 1) { return hits.Count == 0 ? null : await RecordAsync(hits[0].Record, aspect); }

        return new AssistantReplyDto
        {
            Outcome = AssistantOutcome.Candidates,
            Message = L["Assistant:R:Which"],
            Options = hits.Take(MaxRecords).Select(h => new AssistantOptionDto
            {
                Key = h.Record.ToKey(aspect),
                Title = string.IsNullOrWhiteSpace(h.Subtitle) ? h.Title : h.Title + " · " + h.Subtitle
            }).ToList()
        };
    }

    private async Task<AssistantReplyDto> RecordAsync(AssistantRecordRef record, AssistantAspect aspect)
    {
        // Konu da taşınır: "peki nasıl silerim" aynı türün hazır sorusudur.
        var context = TopicOf(record) + "," + record.ToContext();
        if (await _diagnosis.PermissionAsync(AssistantRecords.PermissionOf(record.Kind, aspect)) is { } cause)
        {
            return new AssistantReplyDto
            {
                Outcome = AssistantOutcome.Forbidden, Message = string.Join(' ', cause.Lines), Action = cause.Action, Context = context
            };
        }

        if (await _records.ReadAsync(record, aspect) is not { } facts)
        {
            return new AssistantReplyDto { Outcome = AssistantOutcome.Forbidden, Message = L["Assistant:R:NotFound"] };
        }

        var options = new List<AssistantOptionDto>();
        foreach (var other in AssistantRecords.AspectsOf(record.Kind).Where(a => a != aspect))
        {
            if (!await CanUseAsync(AssistantRecords.PermissionOf(record.Kind, other))) { continue; }
            options.Add(new AssistantOptionDto { Key = record.ToKey(other), Title = L[$"Assistant:R:Ask:{record.Kind}:{other}"] });
        }

        return new AssistantReplyDto
        {
            Outcome = AssistantOutcome.Answer,
            Message = facts.Title,
            Steps = TextsOf(facts.Lines),
            Links = LinksOf(facts.Lines),
            IsLive = true,
            Action = new AssistantActionDto { Label = L["Assistant:R:Open"], Url = facts.Url },
            Options = options,
            Context = context
        };
    }

    private static AssistantConcept TopicOf(AssistantRecordRef record) => record.Kind switch
    {
        AssistantRecordRef.Project => AssistantConcept.Project,
        AssistantRecordRef.Task => AssistantConcept.Task,
        AssistantRecordRef.Invoice => AssistantConcept.Invoice,
        _ => AssistantConcept.Application
    };

    private async Task<AssistantReplyDto> SmallTalkAsync(AssistantSmallTalk kind) => new()
    {
        Outcome = AssistantOutcome.Start,
        Message = L[AssistantPhrases.SmallTalkPrefix + kind],
        Options = kind switch
        {
            AssistantSmallTalk.Thanks or AssistantSmallTalk.Bye or AssistantSmallTalk.Okay => new List<AssistantOptionDto>(),
            AssistantSmallTalk.Unhappy => await ToOptionsAsync(new[] { "FeedbackSend", "ProductTour" }, MaxOptions),
            _ => await ToOptionsAsync(AssistantCatalog.Starters, MaxOptions)
        }
    };

    private async Task<AssistantReplyDto> TermAsync(AssistantTerm term) => new()
    {
        Outcome = AssistantOutcome.Explanation,
        Message = L[term.TitleKey],
        Steps = L[term.MeaningKey].Value.Split('\n').ToList(),
        Options = await ToOptionsAsync(term.Related, MaxOptions)
    };

    /// <summary>"Neden yapamıyorum": önce hangi iş, sonra o işi durduran neden.</summary>
    private async Task<AssistantReplyDto> WhyAsync(AssistantMatch match, string? context)
    {
        // "Fatura nasıl eklerim" → "yapamıyorum": söz edilen iş önceki cevaptır.
        if (!match.HasConcepts && LastQuestion(context) is { } last) { return await WhyAsync(last); }

        if (match.Kind == AssistantMatchKind.Answer) { return await WhyAsync(match.Ranking[0].Question); }

        var topic = match.Topics.Count == 0 ? null : AssistantTopic.Of(match.Topics[0]);
        var cause = topic == null ? await _diagnosis.ReadOnlyAsync() : await _diagnosis.PermissionAsync(topic.Permission);
        if (cause != null)
        {
            return Explanation(topic == null ? L["Assistant:Why:Title"] : L["Assistant:Why:PageTitle", L[topic.TitleKey].Value], cause.Lines, cause.Action);
        }

        // Yetki süzgeci YOK: yapılamayan iş zaten yetkisiz olabilir, nedeni tıklanınca söylenir.
        var keys = match.Kind == AssistantMatchKind.Candidates && !match.AsksPage
            ? match.Ranking.Take(MaxCandidates).Where(s => s.Value > 0).Select(s => s.Question.Key)
            : topic == null ? WhyStarters : AssistantCatalog.All.Where(q => Matcher.TopicsOf(q).Contains(topic.Concept)).Take(MaxOptions).Select(q => q.Key);
        return new AssistantReplyDto
        {
            Outcome = AssistantOutcome.Candidates,
            Message = match.AsksPage ? L["Assistant:Why:PageOpen", L[topic!.TitleKey].Value] : L["Assistant:Why:Which"],
            Action = match.AsksPage ? new AssistantActionDto { Label = L["Assistant:OpenPage", L[topic!.TitleKey].Value], Url = topic.Url } : null,
            Options = keys.Select(key => new AssistantOptionDto { Key = WhyKeyPrefix + key, Title = L[AssistantQuestion.TitlePrefix + key] }).ToList(),
            Context = ToContext(match.Topics)
        };
    }

    private async Task<AssistantReplyDto> WhyAsync(AssistantQuestion question)
    {
        var cause = await _diagnosis.FindAsync(question);
        var action = cause != null
            ? cause.Action
            : question.Url == null ? null : new AssistantActionDto { Label = L[question.ActionKey], Url = question.Url, IsModal = question.IsModal };
        var reply = Explanation(L[question.TitleKey], cause?.Lines ?? KnownRules(question), action);

        // Neden kesin değilse yapılışı ve ekibe bildirme yolu da önerilir.
        reply.Options = await ToOptionsAsync(cause != null ? question.Related : new[] { question.Key, "FeedbackSend" }.Concat(question.Related), MaxCandidates);
        reply.Context = ToContext(Matcher.TopicsOf(question), question);
        return reply;
    }

    /// <summary>Hesapta engel yok: işi durdurabilen kurallar, "olabilir" diye.</summary>
    private List<string> KnownRules(AssistantQuestion question)
    {
        var rules = AssistantObstacles.Of(question.Key).Rules;
        return rules.Count == 0
            ? new List<string> { L["Assistant:Why:Open"], L["Assistant:Why:Retry"] }
            : rules.Select(key => L[key].Value).Prepend(L["Assistant:Why:OpenRules"].Value).ToList();
    }

    private static AssistantReplyDto Explanation(string title, List<string> lines, AssistantActionDto? action) => new()
    {
        Outcome = AssistantOutcome.Explanation, Message = title, Steps = lines, Action = action
    };

    private static AssistantQuestion? LastQuestion(string? context)
        => (context ?? string.Empty).Split(',').Where(c => c.StartsWith(ContextQuestionMark))
            .Select(c => AssistantCatalog.Find(c[1..])).FirstOrDefault();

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
                ? await ForbiddenAsync(candidates[0])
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
        if (!await CanUseAsync(question.Permission)) { return await ForbiddenAsync(question); }

        // Canlı bilgi kurumundur; merkez bağlamında hazır metin kalır.
        var live = CurrentTenant.Id.HasValue && CurrentUser.Id is { } userId
            ? await _liveAnswers.FindAsync(question.Key, userId)
            : null;

        return new AssistantReplyDto
        {
            Outcome = AssistantOutcome.Answer,
            Message = L[question.TitleKey],
            Steps = live != null ? TextsOf(live) : L[question.AnswerKey].Value.Split('\n').ToList(),
            Links = LinksOf(live),
            IsLive = live != null,
            Action = question.Url == null
                ? null
                : new AssistantActionDto { Label = L[question.ActionKey], Url = question.Url, IsModal = question.IsModal },
            Options = await ToOptionsAsync(question.Related, MaxOptions),
            Context = live != null && AssistantLists.OfAnswer(question.Key) is { } shown
                ? ToContext(topics, question) + "," + shown.ToContext()
                : ToContext(topics, question)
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
            var cause = await _diagnosis.PermissionAsync(topic.Permission);
            return new AssistantReplyDto
            {
                Outcome = AssistantOutcome.Forbidden,
                Message = string.Join(' ', (cause?.Lines ?? new List<string>()).Prepend(L["Assistant:TopicPage:Forbidden", title].Value)),
                Action = cause?.Action
            };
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

    private async Task<AssistantReplyDto> ForbiddenAsync(AssistantQuestion question)
    {
        var cause = await _diagnosis.PermissionAsync(question.Permission);
        return new AssistantReplyDto
        {
            Outcome = AssistantOutcome.Forbidden,
            Message = string.Join(' ', (cause?.Lines ?? new List<string>()).Prepend(L["Assistant:Forbidden", L[question.TitleKey].Value].Value)),
            Action = cause?.Action,
            Context = ToContext(Matcher.TopicsOf(question), question)
        };
    }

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

    private static string? ToContext(IReadOnlyList<AssistantConcept> topics, AssistantQuestion? question = null)
    {
        var parts = topics.Take(3).Select(t => t.ToString());
        if (question != null) { parts = parts.Append(ContextQuestionMark + question.Key); }
        var context = string.Join(',', parts);
        return context.Length == 0 ? null : context;
    }
}
