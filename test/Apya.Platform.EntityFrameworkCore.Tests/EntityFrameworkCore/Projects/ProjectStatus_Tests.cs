using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Apya.Platform.Expenses;
using Apya.Platform.Invoices;
using Apya.Platform.Invoices.Dtos;
using Apya.Platform.Projects;
using Apya.Platform.Projects.Dtos;
using Apya.Platform.Tasks;
using Shouldly;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Domain.Repositories;
using Xunit;
using TaskStatus = Apya.Platform.Tasks.TaskStatus;

namespace Apya.Platform.EntityFrameworkCore.Projects;

/// <summary>
/// Faz 3 · Proje durumu ve görev durum matrisi. Eskiden projenin yalnız hiç atanmayan bir
/// <c>IsApproved</c>'u vardı; kapanmış projeye görev ve finans kaydı yazılabiliyordu. Görev de
/// her uçtan nedensiz iptal edilip iptalden düz durum değişikliğiyle çıkabiliyordu.
/// </summary>
[Collection(PlatformTestConsts.CollectionDefinitionName)]
public class ProjectStatus_Tests : PlatformEntityFrameworkCoreTestBase
{
    private readonly IProjectAppService _projects;
    private readonly ITaskAppService _tasks;
    private readonly IExpenseAppService _expenses;
    private readonly IInvoiceAppService _invoices;
    private readonly IBoardColumnAppService _columns;
    private readonly IRepository<Project, Guid> _projectRepository;

    public ProjectStatus_Tests()
    {
        _projects = GetRequiredService<IProjectAppService>();
        _tasks = GetRequiredService<ITaskAppService>();
        _expenses = GetRequiredService<IExpenseAppService>();
        _invoices = GetRequiredService<IInvoiceAppService>();
        _columns = GetRequiredService<IBoardColumnAppService>();
        _projectRepository = GetRequiredService<IRepository<Project, Guid>>();
    }

    private async Task<Guid> ProjectAsync()
    {
        var project = new Project(
            Guid.NewGuid(), null, null, "Durum projesi", "PDS-" + Guid.NewGuid().ToString("N")[..8], "");
        await _projectRepository.InsertAsync(project, autoSave: true);
        return project.Id;
    }

    private async Task<Guid> TaskAsync(Guid projectId, string title = "Durum görevi")
        => (await _tasks.CreateAsync(new CreateUpdateTaskDto
        {
            Title = title, StartDate = new DateTime(2026, 12, 1), ProjectId = projectId
        })).Id;

    private async Task<ProjectDto> ListedAsync(Guid projectId)
        => (await _projects.GetListAsync(new PagedAndSortedResultRequestDto { MaxResultCount = 1000 }))
            .Items.Single(p => p.Id == projectId);

    private static async Task ShouldBeClosedAsync(Func<Task> act)
        => (await Should.ThrowAsync<BusinessException>(act)).Code.ShouldBe(PlatformDomainErrorCodes.ProjectClosed);

    [Fact]
    public async Task Yeni_proje_devam_ediyor_dogar_kapali_projede_gorev_ve_finans_yazimi_kilitlenir_okuma_serbest()
    {
        var projectId = await ProjectAsync();
        (await _projects.GetAsync(projectId)).Status.ShouldBe(ProjectStatus.Active);
        var taskId = await TaskAsync(projectId);

        var closed = await _projects.ChangeStatusAsync(projectId, new ChangeProjectStatusDto
        {
            Status = ProjectStatus.Closed, Reason = "Proje teslim edildi"
        });
        closed.Status.ShouldBe(ProjectStatus.Closed);
        closed.StatusReason.ShouldBe("Proje teslim edildi");

        // Görev: ekleme, durum, silme reddedilir.
        await ShouldBeClosedAsync(() => TaskAsync(projectId, "Kapalıya görev"));
        await ShouldBeClosedAsync(() => _tasks.UpdateStatusAsync(taskId, TaskStatus.Done));
        await ShouldBeClosedAsync(() => _tasks.DeleteAsync(taskId));

        // Finans: gider ve fatura reddedilir.
        await ShouldBeClosedAsync(() => _expenses.CreateAsync(new CreateUpdateExpenseDto
        {
            Title = "Kapalıya gider", Amount = 100m, Currency = "TRY",
            ExpenseDate = new DateTime(2026, 12, 2), ProjectId = projectId
        }));
        await ShouldBeClosedAsync(() => _invoices.CreateAsync(new CreateInvoiceDto
        {
            ProjectId = projectId,
            Direction = InvoiceDirection.Purchase,
            InvoiceNumber = "PDS-" + Guid.NewGuid().ToString("N")[..8],
            InvoiceDate = new DateTime(2026, 12, 2),
            DueDate = new DateTime(2026, 12, 30),
            TaxRate = 0,
            Items = new List<CreateInvoiceItemDto> { new() { Description = "Hizmet", Quantity = 1, UnitPrice = 100m } }
        }));

        // Görev yerinde, durumu değişmemiş.
        (await _tasks.GetAsync(taskId)).Status.ShouldBe(TaskStatus.Todo);
        // Okuma serbest; liste kartı (etiket listede türetilir) "Kapandı" der.
        (await ListedAsync(projectId)).DisplayStatus.ShouldBe("Kapandı");
    }

    /// <summary>APL-1188 · Yorum da görev yazımıdır: kapalı projede ekleme, yanıt, düzenleme, silme kilitli.</summary>
    [Fact]
    public async Task Kapali_projede_yorum_yazimi_kilitlenir_okuma_serbest_acilinca_doner()
    {
        var projectId = await ProjectAsync();
        var taskId = await TaskAsync(projectId);
        var commentId = await _tasks.AddCommentAsync(taskId, "Teslimden önceki not");

        await _projects.ChangeStatusAsync(projectId, new ChangeProjectStatusDto { Status = ProjectStatus.Closed });

        await ShouldBeClosedAsync(() => _tasks.AddCommentAsync(taskId, "Kapalıya yorum"));
        await ShouldBeClosedAsync(() => _tasks.ReplyToCommentAsync(commentId, "Kapalıya yanıt"));
        await ShouldBeClosedAsync(() => _tasks.UpdateCommentAsync(commentId, "Değişti"));
        await ShouldBeClosedAsync(() => _tasks.DeleteCommentAsync(commentId));

        var kept = (await _tasks.GetCommentsAsync(taskId)).ShouldHaveSingleItem();
        kept.Text.ShouldBe("Teslimden önceki not");
        kept.Replies.ShouldBeEmpty();

        await _projects.ChangeStatusAsync(projectId, new ChangeProjectStatusDto
        {
            Status = ProjectStatus.Active, Reason = "Ek iş geldi"
        });
        await _tasks.ReplyToCommentAsync(commentId, "Yeniden açıldı");
        (await _tasks.GetCommentsAsync(taskId)).Single().Replies.ShouldHaveSingleItem();
    }

    [Fact]
    public async Task Kapali_projede_paylasim_linkiyle_misafir_yorumu_da_kilitlenir()
    {
        var projectId = await ProjectAsync();
        var taskId = await TaskAsync(projectId);
        var shares = GetRequiredService<ITaskShareAppService>();
        var token = (await shares.CreateAsync(new CreateTaskShareLinkDto
        {
            TaskId = taskId, RecipientName = "Ahmet Yılmaz", LifetimeDays = 7, AllowComment = true
        })).Url.Split('/').Last();
        var context = new GuestRequestContextDto();

        await _projects.ChangeStatusAsync(projectId, new ChangeProjectStatusDto { Status = ProjectStatus.Closed });

        await ShouldBeClosedAsync(() => shares.AddGuestCommentAsync(token, taskId, "Kapalıya not", context));
        (await shares.ResolveAsync(token, context)).Root.Comments.ShouldBeEmpty();
    }

    [Fact]
    public async Task Kapali_proje_gerekcesiz_acilmaz_gerekceyle_acilinca_yazim_doner()
    {
        var projectId = await ProjectAsync();
        await _projects.ChangeStatusAsync(projectId, new ChangeProjectStatusDto { Status = ProjectStatus.Closed });

        (await Should.ThrowAsync<BusinessException>(() => _projects.ChangeStatusAsync(projectId,
                new ChangeProjectStatusDto { Status = ProjectStatus.Active, Reason = "  " })))
            .Code.ShouldBe(PlatformDomainErrorCodes.ProjectReopenReasonRequired);
        (await _projects.GetAsync(projectId)).Status.ShouldBe(ProjectStatus.Closed);

        var reopened = await _projects.ChangeStatusAsync(projectId, new ChangeProjectStatusDto
        {
            Status = ProjectStatus.OnHold, Reason = "Ek iş geldi"
        });
        reopened.Status.ShouldBe(ProjectStatus.OnHold);
        reopened.StatusReason.ShouldBe("Ek iş geldi");
        (await ListedAsync(projectId)).DisplayStatus.ShouldBe("Beklemede");

        // Beklemede proje kilitli değildir.
        var taskId = await TaskAsync(projectId);
        await _tasks.UpdateStatusAsync(taskId, TaskStatus.InProgress);
    }

    [Fact]
    public async Task Gorev_iptali_yalniz_nedenle_iptalden_cikis_yalniz_geri_almayla()
    {
        var projectId = await ProjectAsync();
        var taskId = await TaskAsync(projectId);
        await _tasks.UpdateStatusAsync(taskId, TaskStatus.Done);
        await _tasks.UpdateStatusAsync(taskId, TaskStatus.Todo); // açık durumlar arası serbest

        (await Should.ThrowAsync<BusinessException>(() => _tasks.UpdateStatusAsync(taskId, TaskStatus.Cancelled)))
            .Code.ShouldBe(PlatformDomainErrorCodes.TaskCancelOnlyWithReason);
        (await Should.ThrowAsync<BusinessException>(() => _tasks.CancelAsync(taskId, " ")))
            .Code.ShouldBe(PlatformDomainErrorCodes.TaskCancelReasonRequired);
        (await _tasks.GetAsync(taskId)).Status.ShouldBe(TaskStatus.Todo);

        await _tasks.CancelAsync(taskId, "Kapsamdan çıktı");
        var cancelled = await _tasks.GetAsync(taskId);
        cancelled.Status.ShouldBe(TaskStatus.Cancelled);

        (await Should.ThrowAsync<BusinessException>(() => _tasks.UpdateStatusAsync(taskId, TaskStatus.InProgress)))
            .Code.ShouldBe(PlatformDomainErrorCodes.TaskCancelledRestoreFirst);

        await _tasks.RestoreFromCancelAsync(taskId);
        (await _tasks.GetAsync(taskId)).Status.ShouldBe(TaskStatus.Todo);
    }

    [Fact]
    public async Task Kolon_eslemesi_mevcut_kartlara_uygulaninca_iptal_edilen_gorev_dokunulmaz()
    {
        var projectId = await ProjectAsync();
        var column = await _columns.CreateAsync(new CreateBoardColumnDto { ProjectId = projectId, Name = "Kontrol" });
        var open = await TaskAsync(projectId, "Açık kart");
        var dropped = await TaskAsync(projectId, "Vazgeçilen kart");
        await _columns.MoveTaskToColumnAsync(open, column.Id);
        await _columns.MoveTaskToColumnAsync(dropped, column.Id);
        await _tasks.CancelAsync(dropped, "Gerek kalmadı");

        await _columns.SetStatusMappingAsync(column.Id, new SetStatusMappingDto
        {
            StatusValue = (int)TaskStatus.Done, ApplyToExistingTasks = true
        });

        (await _tasks.GetAsync(open)).Status.ShouldBe(TaskStatus.Done);
        (await _tasks.GetAsync(dropped)).Status.ShouldBe(TaskStatus.Cancelled);
    }
}
