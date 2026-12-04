using System;
using Shouldly;
using Volo.Abp;
using Xunit;
using Apya.Platform.Tasks;

namespace Apya.Platform.Tests.Domain.Tasks;

public class TaskItem_Tests
{
    [Fact]
    public void SetTitle_Should_Throw_Exception_When_Null_Or_Empty()
    {
        // Arrange
        var task = new TaskItem(Guid.NewGuid(), "Orijinal Başlık", now: DateTime.UtcNow);

        // Act & Assert
        var ex = Assert.Throws<BusinessException>(() => task.SetTitle("   "));
        ex.Code.ShouldBe(PlatformDomainErrorCodes.TaskTitleRequired);
    }

    [Fact]
    public void ChangeStatus_Should_Set_CompletedDate_When_Done()
    {
        // Arrange
        var task = new TaskItem(Guid.NewGuid(), "Orijinal Başlık", now: DateTime.UtcNow);
        var completedAt = new DateTime(2026, 6, 22, 10, 0, 0, DateTimeKind.Utc);

        // Act — Domain kuralı: now her zaman çağıran tarafından geçirilir (IClock inject edilmez)
        task.ChangeStatus(TaskStatus.Done, now: completedAt);

        // Assert — geçirilen now CompletedDate'e aynen yansımalı (çağıranlar now geçmek ZORUNDA;
        // BoardColumnAppService.MoveTaskToColumnAsync bunu atlıyordu → CompletedDate null kalıyordu)
        task.CompletedDate.ShouldBe(completedAt);
        task.Status.ShouldBe(TaskStatus.Done);
    }

    [Fact]
    public void ChangeStatus_Should_Clear_CompletedDate_When_Reverted_From_Done()
    {
        // Arrange
        var task = new TaskItem(Guid.NewGuid(), "Orijinal Başlık", now: DateTime.UtcNow);
        task.ChangeStatus(TaskStatus.Done, now: DateTime.UtcNow); // First it's done

        // Act
        task.ChangeStatus(TaskStatus.InProgress); // Reverted — CompletedDate null'a dönmeli

        // Assert
        task.CompletedDate.ShouldBeNull();
        task.Status.ShouldBe(TaskStatus.InProgress);
    }

    // ── Faz 4b: İptal muhasebesi ─────────────────────────────────────────
    // İptal edilen kart panoda kayboluyordu. Artık İptal kolonunda duruyor ve
    // geri alınınca ESKİ durumuna dönüyor — muhasebe ChangeStatus içinde,
    // böylece hangi yoldan gelinirse gelinsin (pano, liste, toplu işlem) tutarlı.

    [Fact]
    public void Cancel_Should_Store_Previous_Status_And_Reason()
    {
        var now = DateTime.UtcNow;
        var task = new TaskItem(Guid.NewGuid(), "Görev", now: now);
        task.ChangeStatus(TaskStatus.InReview, now);

        task.Cancel("kapsam dışı bırakıldı", now);

        task.Status.ShouldBe(TaskStatus.Cancelled);
        task.StatusBeforeCancel.ShouldBe((int)TaskStatus.InReview);
        task.CancelReason.ShouldBe("kapsam dışı bırakıldı");
        task.CancelledDate.ShouldBe(now);
    }

    [Fact]
    public void RestoreFromCancel_Should_Return_To_Previous_Status()
    {
        var now = DateTime.UtcNow;
        var task = new TaskItem(Guid.NewGuid(), "Görev", now: now);
        task.ChangeStatus(TaskStatus.InReview, now);
        task.Cancel("sebep", now);

        task.RestoreFromCancel(now);

        task.Status.ShouldBe(TaskStatus.InReview);
        task.StatusBeforeCancel.ShouldBeNull();
        task.CancelReason.ShouldBeNull();
        task.CancelledDate.ShouldBeNull();
    }

    // ── Faz 3: Durum matrisi ─────────────────────────────────────────────
    // Dört açık durum arası serbest; İptal'e yalnız Cancel (gerekçeli), çıkış yalnız RestoreFromCancel.

    [Fact]
    public void Open_Statuses_Move_Freely_Including_Done_Back_To_Todo()
    {
        var now = DateTime.UtcNow;
        var task = new TaskItem(Guid.NewGuid(), "Görev", now: now);

        task.ChangeStatus(TaskStatus.Done, now);
        task.ChangeStatus(TaskStatus.Todo, now);
        task.ChangeStatus(TaskStatus.InReview, now);

        task.Status.ShouldBe(TaskStatus.InReview);
        task.CompletedDate.ShouldBeNull();
    }

    [Fact]
    public void ChangeStatus_To_Cancelled_Is_Refused()
    {
        var task = new TaskItem(Guid.NewGuid(), "Görev", now: DateTime.UtcNow);

        Assert.Throws<BusinessException>(() => task.ChangeStatus(TaskStatus.Cancelled, DateTime.UtcNow))
            .Code.ShouldBe(PlatformDomainErrorCodes.TaskCancelOnlyWithReason);
        task.Status.ShouldBe(TaskStatus.Todo);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    public void Cancel_Without_Reason_Is_Refused(string? reason)
    {
        var task = new TaskItem(Guid.NewGuid(), "Görev", now: DateTime.UtcNow);

        Assert.Throws<BusinessException>(() => task.Cancel(reason, DateTime.UtcNow))
            .Code.ShouldBe(PlatformDomainErrorCodes.TaskCancelReasonRequired);
        task.Status.ShouldBe(TaskStatus.Todo);
    }

    [Fact]
    public void Cancelled_Task_Leaves_Only_Through_Restore()
    {
        var now = DateTime.UtcNow;
        var task = new TaskItem(Guid.NewGuid(), "Görev", now: now);
        task.ChangeStatus(TaskStatus.Done, now);
        task.Cancel("sebep", now);

        Assert.Throws<BusinessException>(() => task.ChangeStatus(TaskStatus.InProgress, now))
            .Code.ShouldBe(PlatformDomainErrorCodes.TaskCancelledRestoreFirst);

        task.RestoreFromCancel(now);

        task.Status.ShouldBe(TaskStatus.Done); // önceki durumuna döner
        task.CancelReason.ShouldBeNull();
        task.CancelledDate.ShouldBeNull();
        task.StatusBeforeCancel.ShouldBeNull();
        task.CompletedDate.ShouldBe(now);
    }

    /// <summary>
    /// 🔴 NTF-03: Vade ertelenince uyarı hafızası sıfırlanmalı. Bayrak bir kez
    /// açılınca kapanmadığı için ertelenen görev yeni vadesi için hiçbir sinyal
    /// almıyordu — kullanıcı "yaklaşıyor" uyarısını ömründe tek kez alıyordu.
    /// </summary>
    [Fact]
    public void Vade_Ertelenince_Uyari_Hafizasi_Sifirlanir()
    {
        var now = new DateTime(2026, 9, 21, 9, 0, 0, DateTimeKind.Utc);
        var task = new TaskItem(Guid.NewGuid(), "Görev", now: now);
        task.UpdateSchedule(now, now.AddDays(1));
        task.MarkDeadlineWarningAsSent();

        task.UpdateSchedule(now, now.AddDays(30));

        task.IsDeadlineWarningSent.ShouldBeFalse("yeni vade için yeniden uyarılmalı");
    }

    /// <summary>
    /// Bayrak KOŞULSUZ sıfırlanamaz: <c>Update()</c> her alan düzenlemesinde
    /// <c>UpdateSchedule</c>'ı çağırır. Sıfırlansaydı yalnız başlığı düzeltilen
    /// görev aynı uyarıyı yeniden gönderirdi.
    /// </summary>
    [Fact]
    public void Vade_Degismeden_Kaydetmek_Uyariyi_Tekrarlatmaz()
    {
        var now = new DateTime(2026, 9, 21, 9, 0, 0, DateTimeKind.Utc);
        var due = now.AddDays(1);
        var task = new TaskItem(Guid.NewGuid(), "Görev", now: now);
        task.UpdateSchedule(now, due);
        task.MarkDeadlineWarningAsSent();

        // Yalnız başlangıç tarihi değişiyor; vade aynı.
        task.UpdateSchedule(now.AddHours(2), due);

        task.IsDeadlineWarningSent.ShouldBeTrue("vade aynıyken uyarı yeniden gönderilmemeli");
    }

    // --- Sahiplik kuralı (görevi değiştiren uçların ortak kapısı) ---

    private static TaskItem OwnedTask(Guid? creatorId, Guid? assigneeId)
    {
        var task = new TaskItem(Guid.NewGuid(), "Sahiplik", now: DateTime.UtcNow);
        typeof(TaskItem).GetProperty(nameof(TaskItem.CreatorId))!
            .GetSetMethod(nonPublic: true)!.Invoke(task, new object?[] { creatorId });
        task.AssignTo(assigneeId);
        return task;
    }

    [Fact]
    public void IsOwnedBy_olusturan_ve_atanan_icin_dogru()
    {
        var creator = Guid.NewGuid();
        var assignee = Guid.NewGuid();
        var task = OwnedTask(creator, assignee);

        task.IsOwnedBy(creator).ShouldBeTrue();
        task.IsOwnedBy(assignee).ShouldBeTrue();
    }

    [Fact]
    public void IsOwnedBy_baskasi_ve_anonim_icin_yanlis()
    {
        var task = OwnedTask(Guid.NewGuid(), Guid.NewGuid());

        task.IsOwnedBy(Guid.NewGuid()).ShouldBeFalse();
        task.IsOwnedBy(null).ShouldBeFalse();
    }

    [Fact]
    public void IsOwnedBy_atanmamis_gorevde_null_kullanici_sahip_sayilmaz()
    {
        // CreatorId ve AssigneeId ikisi de null iken null kullanıcı "eşit" sayılmamalı.
        OwnedTask(null, null).IsOwnedBy(null).ShouldBeFalse();
    }
}
