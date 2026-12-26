# RR-inspector-02 by grok-4.7 (reviewer-grok)

RR-inspector-02 Uphold
While paused, `Add` appends to `Pending` and trims that list (`inspector-log.cs:191-195`) and does not call `Note`. `SetPaused(false)` notes only the rows still in `Pending` (`inspector-log.cs:217-228`). A state whose last change was in the trimmed prefix stays at its pre-pause snapshot in `LatestByStoreAndState`, which is what `FoldCurrent` shows. `Trim` returns whether anything was removed and both callers ignore it, so nothing reports the drop. `LeaveTheCurrentFoldUnchangedUntilPendingRowsFlush` only covers one paused change and expects the fold to stay stale until resume, so the live index must not be updated during the pause. A second map updated on every paused add and merged on resume keeps that test and the dropped value. Changes that remain inside the 500 pending rows do reach Current state on resume.


Status: complete
