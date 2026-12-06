using OneRugbyNavi2.Infrastructure;
using Xunit;

namespace OneRugbyNavi2.Core.Tests;

public sealed class AttendancePlanActionStateControllerTests
{
    [Fact]
    public void BeginRefresh_clears_previous_plan_and_disables_action_until_the_read_finishes()
    {
        var controller = new AttendancePlanActionStateController();
        var target = Plan();
        var first = controller.BeginRefresh();
        Assert.True(controller.TryCompleteRefresh(first, target, target, isStoredPlan: false, hasUniqueScheduleIdentity: true));

        var second = controller.BeginRefresh();

        Assert.True(second > first);
        Assert.False(controller.State.IsReady);
        Assert.False(controller.State.IsAllowed);
        Assert.False(controller.State.IsInPlan);
        Assert.Null(controller.State.PlanSnapshot);
        Assert.False(controller.TryBeginMutation(second));
    }

    [Fact]
    public void Reverse_read_completion_ignores_the_older_display_generation()
    {
        var controller = new AttendancePlanActionStateController();
        var oldTarget = Plan(home: "Old Home");
        var newTarget = Plan(home: "New Home");
        var oldRead = controller.BeginRefresh();
        var newRead = controller.BeginRefresh();

        Assert.True(controller.TryCompleteRefresh(newRead, null, newTarget, isStoredPlan: false, hasUniqueScheduleIdentity: true));
        Assert.False(controller.TryCompleteRefresh(oldRead, oldTarget, oldTarget, isStoredPlan: false, hasUniqueScheduleIdentity: true));
        Assert.True(controller.State.IsReady);
        Assert.False(controller.State.IsInPlan);
        Assert.True(controller.State.IsAllowed);
        Assert.Null(controller.State.PlanSnapshot);
    }

    [Fact]
    public void Read_started_before_leaving_cannot_overwrite_the_state_after_reentry()
    {
        var controller = new AttendancePlanActionStateController();
        var target = Plan();
        var beforeLeave = controller.BeginRefresh();
        controller.Invalidate();
        var afterReentry = controller.BeginRefresh();

        Assert.True(controller.TryCompleteRefresh(afterReentry, target, target, isStoredPlan: false, hasUniqueScheduleIdentity: true));
        Assert.False(controller.TryCompleteRefresh(beforeLeave, null, target, isStoredPlan: false, hasUniqueScheduleIdentity: true));
        Assert.True(controller.State.IsInPlan);
        Assert.Equal(target, controller.State.PlanSnapshot);
    }

    [Fact]
    public void Failed_read_disables_action_and_a_new_read_can_recover()
    {
        var controller = new AttendancePlanActionStateController();
        var target = Plan();
        var failedRead = controller.BeginRefresh();

        Assert.True(controller.TryFailRefresh(failedRead, "読み込み失敗"));
        Assert.False(controller.State.IsReady);
        Assert.False(controller.State.IsAllowed);
        Assert.Null(controller.State.PlanSnapshot);

        var retry = controller.BeginRefresh();
        Assert.True(controller.TryCompleteRefresh(retry, null, target, isStoredPlan: false, hasUniqueScheduleIdentity: true));
        Assert.True(controller.State.IsReady);
        Assert.True(controller.State.IsAllowed);
        Assert.False(controller.State.IsInPlan);
    }

    [Fact]
    public void Same_provisional_code_for_different_fixture_fails_closed_without_reusing_snapshot()
    {
        var controller = new AttendancePlanActionStateController();
        var saved = Plan(officialId: "", code: "round-2", home: "Saved Home");
        var target = Plan(officialId: "", code: "round-2", home: "Current Home");
        var generation = controller.BeginRefresh();

        Assert.True(controller.TryCompleteRefresh(generation, saved, target, isStoredPlan: false, hasUniqueScheduleIdentity: true));

        Assert.True(controller.State.IsReady);
        Assert.False(controller.State.IsAllowed);
        Assert.False(controller.State.IsInPlan);
        Assert.Null(controller.State.PlanSnapshot);
    }

    [Fact]
    public void Deleted_stored_plan_detail_cannot_become_a_new_plan()
    {
        var controller = new AttendancePlanActionStateController();
        var stored = Plan();
        var generation = controller.BeginRefresh();

        Assert.True(controller.TryCompleteRefresh(generation, null, stored, isStoredPlan: true, hasUniqueScheduleIdentity: false));

        Assert.True(controller.State.IsReady);
        Assert.False(controller.State.IsAllowed);
        Assert.False(controller.State.IsInPlan);
        Assert.Null(controller.State.PlanSnapshot);
        Assert.False(controller.TryBeginMutation(generation));
    }

    [Fact]
    public void Existing_stored_plan_detail_retains_its_snapshot_for_conditional_removal()
    {
        var controller = new AttendancePlanActionStateController();
        var stored = Plan() with { Seat = "Seat", Note = "Note", Attended = true, SeasonTicketUsed = true };
        var generation = controller.BeginRefresh();

        Assert.True(controller.TryCompleteRefresh(generation, stored, stored,
            isStoredPlan: true, hasUniqueScheduleIdentity: false));

        Assert.True(controller.State.IsReady);
        Assert.True(controller.State.IsAllowed);
        Assert.True(controller.State.IsInPlan);
        Assert.Equal(stored, controller.State.PlanSnapshot);
        Assert.True(controller.TryBeginMutation(generation));
    }

    [Fact]
    public void Current_saved_plan_snapshot_is_preserved_and_only_one_mutation_can_start()
    {
        var controller = new AttendancePlanActionStateController();
        var target = Plan() with { Seat = "Synthetic Seat", Note = "Synthetic Note", Attended = true, SeasonTicketUsed = true };
        var generation = controller.BeginRefresh();
        Assert.True(controller.TryCompleteRefresh(generation, target, target, isStoredPlan: false, hasUniqueScheduleIdentity: true));

        Assert.True(controller.TryBeginMutation(generation));
        Assert.False(controller.TryBeginMutation(generation));
        Assert.True(controller.State.IsMutationInProgress);
        Assert.Equal(target, controller.State.PlanSnapshot);
        Assert.True(controller.TryEndMutation(generation));
        Assert.False(controller.State.IsMutationInProgress);
    }

    [Fact]
    public void Refresh_invalidates_an_in_progress_mutation_token()
    {
        var controller = new AttendancePlanActionStateController();
        var target = Plan();
        var mutationGeneration = controller.BeginRefresh();
        Assert.True(controller.TryCompleteRefresh(mutationGeneration, null, target, isStoredPlan: false, hasUniqueScheduleIdentity: true));
        Assert.True(controller.TryBeginMutation(mutationGeneration));

        var refreshedGeneration = controller.BeginRefresh();

        Assert.False(controller.TryEndMutation(mutationGeneration));
        Assert.False(controller.State.IsMutationInProgress);
        Assert.False(controller.State.IsReady);
        Assert.False(controller.TryBeginMutation(refreshedGeneration));
    }

    private static AttendancePlan Plan(string officialId = "fixture-1", string code = "round-1", string home = "Home")
        => new(AttendancePlanIdentity.Create("2026", "D1", officialId, code, "2027/01/01", "12:00", home, "Away"),
            "2026", "2026-27", "D1", officialId, code, home, "Away", "2027/01/01", "12:00", "Venue", "",
            null, null, null, null, null, null, null, false, false, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow);
}
