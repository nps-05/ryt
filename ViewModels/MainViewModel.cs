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


using System.Collections.ObjectModel;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RYT.Models;
using RYT.Services;

namespace RYT.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    // ── Injected services ───────────────────────────────────────────────────
    private readonly TaskPersistence _persistence;
    private readonly SoundService    _sound;

    // ── Session state ───────────────────────────────────────────────────────
    private TimerSession?    _session;
    private DispatcherTimer? _timer;
    private TimeSpan         _totalElapsed;

    // ── Observable properties ───────────────────────────────────────────────
    [ObservableProperty] private string  _currentTaskName     = "Add tasks to begin";
    [ObservableProperty] private string  _timeRemainingDisplay = "--:--";
    [ObservableProperty] private double  _progressPercent     = 0.0;
    [ObservableProperty] private string  _cycleText           = "";
    [ObservableProperty] private string  _taskProgressText    = "";
    [ObservableProperty] private bool    _isRunning;
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PinIcon))]
    private bool _isTopmost           = true;
    [ObservableProperty] private bool    _isShowingSummary;
    [ObservableProperty] private bool    _isWarning;
    [ObservableProperty] private double  _taskNameOpacity     = 1.0;
    [ObservableProperty] private string  _newTaskName         = "";
    [ObservableProperty] private string  _newTaskDuration     = "";
    [ObservableProperty] private string? _errorMessage;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StartPauseLabel), nameof(StartPauseIcon))]
    private bool _isPaused;

    [ObservableProperty] private SummaryViewModel? _sessionSummary;

    // ── Task list ────────────────────────────────────────────────────────────
    public ObservableCollection<TaskItemViewModel> Tasks { get; } = new();

    // ── Derived display helpers ──────────────────────────────────────────────
    public bool   HasTasks       => Tasks.Count > 0;
    public bool   SessionActive  => _session != null;
    public string StartPauseLabel => _session == null ? "Start" : (IsRunning ? "Pause" : "Resume");
    public string StartPauseIcon  => _session == null ? "avares://RYT/icons/play.svg" : (IsRunning ? "avares://RYT/icons/pause.svg" : "avares://RYT/icons/play.svg");
    public string PinIcon         => IsTopmost ? "avares://RYT/icons/push-pin-simple.svg" : "avares://RYT/icons/push-pin-simple-slash.svg";

    // ── Constructor ──────────────────────────────────────────────────────────
    public MainViewModel(TaskPersistence persistence, SoundService sound)
    {
        _persistence = persistence;
        _sound       = sound;

        // Load persisted tasks
        foreach (var t in _persistence.Load())
            Tasks.Add(MakeTaskVm(t));

        Tasks.CollectionChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(HasTasks));
            StartPauseCommand.NotifyCanExecuteChanged();
            if (!IsRunning) RefreshIdleDisplay();
        };

        RefreshIdleDisplay();
    }

    // ── Commands ─────────────────────────────────────────────────────────────

    [RelayCommand(CanExecute = nameof(HasTasks))]
    private void StartPause()
    {
        if (_session == null)       { BeginSession(); return; }
        if (IsRunning)              { _timer!.Stop(); IsRunning = false; IsPaused = true; }
        else                        { _timer!.Start(); IsRunning = true;  IsPaused = false; }
        OnPropertyChanged(nameof(StartPauseLabel));
        OnPropertyChanged(nameof(StartPauseIcon));
    }

    [RelayCommand]
    private void SkipTask()
    {
        if (_session == null || !IsRunning) return;
        _session.SkipCurrentTask();
        RefreshTimerDisplay();
    }

    [RelayCommand]
    private void EndSession()
    {
        if (_session == null) return;

        _timer?.Stop();
        IsRunning = false;
        IsPaused  = false;

        _sound.PlaySessionEnd();

        var summary   = _session.BuildSummary(_totalElapsed);
        SessionSummary = new SummaryViewModel(summary);
        IsShowingSummary = true;

        _session = null;
        _timer   = null;

        foreach (var t in Tasks) t.IsActive = false;
        OnPropertyChanged(nameof(SessionActive));
        OnPropertyChanged(nameof(StartPauseLabel));
        OnPropertyChanged(nameof(StartPauseIcon));
        StartPauseCommand.NotifyCanExecuteChanged();
    }

    [RelayCommand]
    private void AddTask()
    {
        var name = NewTaskName.Trim();
        if (string.IsNullOrEmpty(name))
        {
            ErrorMessage = "Task name cannot be empty.";
            return;
        }

        var duration = DurationParser.TryParse(NewTaskDuration.Trim());
        if (duration == null)
        {
            ErrorMessage = "Invalid time. Try: 30, 30m, 1h, 1h30m";
            return;
        }

        ErrorMessage     = null;
        NewTaskName      = "";
        NewTaskDuration  = "";

        Tasks.Add(MakeTaskVm(new TaskItem(name, duration.Value)));
        SaveTasks();
    }

    [RelayCommand]
    private void RestartWithSameTasks()
    {
        IsShowingSummary = false;
        SessionSummary   = null;
        _session         = null;
        _timer           = null;
        _totalElapsed    = TimeSpan.Zero;
        foreach (var t in Tasks) t.IsActive = false;
        OnPropertyChanged(nameof(SessionActive));
        OnPropertyChanged(nameof(StartPauseLabel));
        OnPropertyChanged(nameof(StartPauseIcon));
        StartPauseCommand.NotifyCanExecuteChanged();
        RefreshIdleDisplay();
    }

    [RelayCommand]
    private void EditTasks()
    {
        IsShowingSummary = false;
        SessionSummary   = null;
        _session         = null;
        _timer           = null;
        _totalElapsed    = TimeSpan.Zero;
        foreach (var t in Tasks) t.IsActive = false;
        OnPropertyChanged(nameof(SessionActive));
        OnPropertyChanged(nameof(StartPauseLabel));
        OnPropertyChanged(nameof(StartPauseIcon));
        StartPauseCommand.NotifyCanExecuteChanged();
        RefreshIdleDisplay();
    }

    // ── Session internals ────────────────────────────────────────────────────

    private void BeginSession()
    {
        _session      = new TimerSession(Tasks.Select(t => t.ToModel()));
        _totalElapsed = TimeSpan.Zero;

        _session.TaskChanged    += OnTaskChanged;
        _session.CycleCompleted += _ => { /* could flash cycle badge etc. */ };

        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
        _timer.Tick += OnTick;
        _timer.Start();

        IsRunning = true;
        IsPaused  = false;

        MarkActiveTask(0);
        RefreshTimerDisplay();

        OnPropertyChanged(nameof(SessionActive));
        OnPropertyChanged(nameof(StartPauseLabel));
        OnPropertyChanged(nameof(StartPauseIcon));
        StartPauseCommand.NotifyCanExecuteChanged();
    }

    private void OnTick(object? sender, EventArgs e)
    {
        var delta = TimeSpan.FromMilliseconds(500);
        _totalElapsed += delta;
        _session!.Tick(delta);
        RefreshTimerDisplay();
    }

    private void OnTaskChanged(TaskItem task, int cycleNumber)
    {
        _sound.PlayTaskSwitch();
        MarkActiveTask(_session!.CurrentTaskIndex);
        _ = AnimateTaskNameAsync(task.Name);
    }

    private async Task AnimateTaskNameAsync(string newName)
    {
        TaskNameOpacity = 0.0;
        await Task.Delay(200);
        CurrentTaskName = newName;
        TaskNameOpacity = 1.0;
    }

    private void RefreshTimerDisplay()
    {
        if (_session == null) return;

        var remaining = _session.TimeRemaining;
        if (remaining < TimeSpan.Zero) remaining = TimeSpan.Zero;

        TimeRemainingDisplay = FormatCountdown(remaining);
        ProgressPercent      = _session.GetProgress();
        IsWarning            = remaining.TotalSeconds <= 10 && remaining.TotalSeconds > 0;
        CycleText            = $"Cycle {_session.CompletedCycles + 1}";
        TaskProgressText     = $"Task {_session.CurrentTaskIndex + 1} of {_session.TaskCount}";
    }

    private void RefreshIdleDisplay()
    {
        if (Tasks.Count == 0)
        {
            CurrentTaskName      = "Add tasks to begin";
            TimeRemainingDisplay = "--:--";
            CycleText            = "";
            TaskProgressText     = "";
            ProgressPercent      = 0.0;
        }
        else
        {
            CurrentTaskName      = Tasks[0].Name;
            TimeRemainingDisplay = FormatCountdown(Tasks[0].Duration);
            CycleText            = "Ready";
            TaskProgressText     = $"1 of {Tasks.Count}";
            ProgressPercent      = 1.0;
        }
    }

    // ── Helpers ──────────────────────────────────────────────────────────────

    private void MarkActiveTask(int index)
    {
        for (int i = 0; i < Tasks.Count; i++)
            Tasks[i].IsActive = (i == index);
    }

    private TaskItemViewModel MakeTaskVm(TaskItem item)
    {
        return new TaskItemViewModel(item, vm =>
        {
            if (IsRunning) return; // disallow deletion mid-session
            Tasks.Remove(vm);
            SaveTasks();
        });
    }

    private void SaveTasks() =>
        _persistence.Save(Tasks.Select(t => t.ToModel()));

    private static string FormatCountdown(TimeSpan ts)
    {
        if (ts < TimeSpan.Zero) ts = TimeSpan.Zero;
        return ts.TotalHours >= 1
            ? $"{(int)ts.TotalHours:D2}:{ts.Minutes:D2}:{ts.Seconds:D2}"
            : $"{ts.Minutes:D2}:{ts.Seconds:D2}";
    }
}

