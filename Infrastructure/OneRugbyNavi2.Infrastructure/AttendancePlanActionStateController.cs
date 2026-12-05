namespace OneRugbyNavi2.Infrastructure;

/// <summary>The verified attendance-plan action state for one displayed match detail.</summary>
public sealed record AttendancePlanActionState(
    bool IsReady,
    bool IsAllowed,
    bool IsInPlan,
    AttendancePlan? PlanSnapshot,
    string? UnavailableReason,
    bool IsMutationInProgress);

/// <summary>Rejects stale asynchronous reads and duplicate mutations for a retained match-detail page.</summary>
public sealed class AttendancePlanActionStateController
{
    private readonly object _sync = new();
    private long _generation;
    private AttendancePlanActionState _state = new(false, false, false, null, null, false);

    public long Generation
    {
        get { lock (_sync) return _generation; }
    }

    public AttendancePlanActionState State
    {
        get { lock (_sync) return _state; }
    }

    /// <summary>Invalidates the current snapshot until the new display state has been read.</summary>
    public long BeginRefresh()
    {
        lock (_sync)
        {
            _generation++;
            _state = new AttendancePlanActionState(false, false, false, null, null, false);
            return _generation;
        }
    }

    /// <summary>Invalidates any read that started before this page left the visible route.</summary>
    public void Invalidate() => BeginRefresh();

    public bool IsCurrent(long generation)
    {
        lock (_sync) return generation == _generation;
    }

    public bool TryCompleteRefresh(long generation, AttendancePlan? savedPlan, AttendancePlan target,
        bool isStoredPlan, bool hasUniqueScheduleIdentity)
    {
        ArgumentNullException.ThrowIfNull(target);
        lock (_sync)
        {
            if (generation != _generation) return false;

            if (savedPlan is null)
            {
                var allowed = !isStoredPlan && hasUniqueScheduleIdentity;
                _state = new AttendancePlanActionState(true, allowed, false, null,
                    allowed ? null : isStoredPlan
                        ? "この観戦予定は既に削除されているため、追加できません。"
                        : "候補が重複しています",
                    false);
                return true;
            }

            if (isStoredPlan || AttendancePlanFixtureMatcher.SameFixture(savedPlan, target))
            {
                _state = new AttendancePlanActionState(true, true, true, savedPlan, null, false);
                return true;
            }

            _state = new AttendancePlanActionState(true, false, false, null,
                "同じ識別キーの別試合が保存されています。予定を保護するため操作できません。", false);
            return true;
        }
    }

    public bool TryFailRefresh(long generation, string unavailableReason)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(unavailableReason);
        lock (_sync)
        {
            if (generation != _generation) return false;
            _state = new AttendancePlanActionState(false, false, false, null, unavailableReason, false);
            return true;
        }
    }

    public bool TryBeginMutation(long generation)
    {
        lock (_sync)
        {
            if (generation != _generation || !_state.IsReady || !_state.IsAllowed || _state.IsMutationInProgress)
                return false;
            _state = _state with { IsMutationInProgress = true };
            return true;
        }
    }

    public bool TryEndMutation(long generation)
    {
        lock (_sync)
        {
            if (generation != _generation || !_state.IsMutationInProgress) return false;
            _state = _state with { IsMutationInProgress = false };
            return true;
        }
    }
}
