// Copyright (C) 2026 nps-05
// 
// This program is free software: you can redistribute it and/or modify
// it under the terms of the GNU General Public License as published by
// the Free Software Foundation, either version 3 of the License, or
// (at your option) any later version.
// 
// This program is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of
// MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
// GNU General Public License for more details.
// 
// You should have received a copy of the GNU General Public License
// along with this program.  If not, see <http://www.gnu.org/licenses/>.


namespace RYT.Models;

/// <summary>
/// Round-robin timer engine. Tick it from the outside; it fires events and
/// tracks cycles. Thread-safe assumptions: all calls from the UI thread.
/// </summary>
public class TimerSession
{
    // ── State ──────────────────────────────────────────────────────────────
    private readonly IReadOnlyList<TaskItem> _tasks;
    private int _currentIndex;
    private TimeSpan _timeRemaining;
    private TimeSpan _elapsedOnCurrentTask;
    private int _completedCycles;
    private int _partialTasksDone; // tasks completed in the current (incomplete) cycle
    private readonly List<TaskRunRecord> _history = new();

    // ── Events ─────────────────────────────────────────────────────────────
    /// <summary>Fires after the timer advances to a new task.</summary>
    public event Action<TaskItem, int>? TaskChanged; // (newTask, cycleNumber 1-based)

    /// <summary>Fires each time a full cycle (all tasks once) completes.</summary>
    public event Action<int>? CycleCompleted; // (cycleNumber 1-based)

    // ── Public read-only state ──────────────────────────────────────────────
    public TaskItem CurrentTask   => _tasks[_currentIndex];
    public TimeSpan TimeRemaining => _timeRemaining;
    public int CompletedCycles    => _completedCycles;
    public int CurrentTaskIndex   => _currentIndex;
    public int TaskCount          => _tasks.Count;

    // ── Constructor ─────────────────────────────────────────────────────────
    public TimerSession(IEnumerable<TaskItem> tasks)
    {
        _tasks = tasks.ToList();
        if (_tasks.Count == 0)
            throw new ArgumentException("At least one task is required.", nameof(tasks));

        _timeRemaining = _tasks[0].Duration;
    }

    // ── Tick ────────────────────────────────────────────────────────────────
    /// <summary>Advance the session by <paramref name="delta"/>.</summary>
    public void Tick(TimeSpan delta)
    {
        _timeRemaining        -= delta;
        _elapsedOnCurrentTask += delta;

        if (_timeRemaining <= TimeSpan.Zero)
            AdvanceToNextTask(skipped: false);
    }

    // ── Skip ────────────────────────────────────────────────────────────────
    /// <summary>
    /// Immediately end the current task. Only the time actually elapsed is
    /// recorded; the task is marked skipped in the history.
    /// </summary>
    public void SkipCurrentTask() => AdvanceToNextTask(skipped: true);

    // ── Summary ─────────────────────────────────────────────────────────────
    public SessionSummary BuildSummary(TimeSpan totalElapsed) =>
        new(_completedCycles, _partialTasksDone, totalElapsed, _history.AsReadOnly());

    // ── Progress (0–1) ──────────────────────────────────────────────────────
    /// <summary>Returns 1.0 at the start of a slot and 0.0 when elapsed.</summary>
    public double GetProgress()
    {
        var total = CurrentTask.Duration.TotalSeconds;
        if (total <= 0) return 0.0;
        var remaining = Math.Max(0, _timeRemaining.TotalSeconds);
        return Math.Clamp(remaining / total, 0.0, 1.0);
    }

    // ── Private helpers ─────────────────────────────────────────────────────
    private void AdvanceToNextTask(bool skipped)
    {
        // Clamp actual time (skip can happen before the slot expires)
        var actual = skipped ? _elapsedOnCurrentTask : CurrentTask.Duration;

        _history.Add(new TaskRunRecord(CurrentTask.Name, CurrentTask.Duration, actual, skipped));
        _partialTasksDone++;
        _elapsedOnCurrentTask = TimeSpan.Zero;

        _currentIndex++;

        if (_currentIndex >= _tasks.Count)
        {
            _completedCycles++;
            _partialTasksDone = 0;
            _currentIndex = 0;
            CycleCompleted?.Invoke(_completedCycles);
        }

        _timeRemaining = _tasks[_currentIndex].Duration;
        TaskChanged?.Invoke(CurrentTask, _completedCycles + 1);
    }
}

