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


using Avalonia.Media;
using RYT.Models;
using RYT.Services;

namespace RYT.ViewModels;

// ── Per-task display row used inside SummaryViewModel ──────────────────────────
public class TaskRunRecordDisplay
{
    public string TaskName     { get; }
    public string AllocatedText { get; }
    public string ActualText   { get; }
    public string StatusText   { get; }
    public IBrush StatusColor  { get; }

    private static IBrush GetResource(string key) =>
        Avalonia.Application.Current?.TryGetResource(key, null, out var res) == true ? (IBrush)res! : Brushes.Transparent;

    public TaskRunRecordDisplay(TaskRunRecord r)
    {
        TaskName      = r.TaskName;
        AllocatedText = DurationParser.Format(r.Allocated);
        ActualText    = DurationParser.Format(r.Actual);

        if (r.WasSkipped)
        {
            StatusText  = "skipped";
            StatusColor = GetResource("BrushWarning");
        }
        else
        {
            StatusText  = "✓";
            StatusColor = GetResource("BrushSuccess");
        }
    }
}

// ── Summary ViewModel ──────────────────────────────────────────────────────────
public class SummaryViewModel : ViewModelBase
{
    public string CompletedCyclesText { get; }
    public string PartialText         { get; }
    public string TotalTimeText       { get; }
    public IReadOnlyList<TaskRunRecordDisplay> Records { get; }

    public SummaryViewModel(SessionSummary summary)
    {
        CompletedCyclesText = summary.CompletedCycles.ToString();

        PartialText = summary.PartialTasksDone == 0
            ? "none"
            : $"{summary.PartialTasksDone} task{(summary.PartialTasksDone == 1 ? "" : "s")}";

        TotalTimeText = FormatElapsed(summary.TotalElapsed);

        Records = summary.Records
            .Select(r => new TaskRunRecordDisplay(r))
            .ToList();
    }

    private static string FormatElapsed(TimeSpan ts)
    {
        if (ts.TotalHours >= 1)
            return $"{(int)ts.TotalHours}h {ts.Minutes:D2}m {ts.Seconds:D2}s";
        if (ts.TotalMinutes >= 1)
            return $"{ts.Minutes}m {ts.Seconds:D2}s";
        return $"{ts.Seconds}s";
    }
}

