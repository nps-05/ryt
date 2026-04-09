// Copyright (C) 2026 nps-05
// SPDX-License-Identifier: GPL-3.0-only


using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RYT.Models;
using RYT.Services;

namespace RYT.ViewModels;

public partial class TaskItemViewModel : ViewModelBase
{
    // ── Bindable state ──────────────────────────────────────────────────────
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(BackgroundBrush), nameof(DotBrush), nameof(NameForeground))]
    private bool _isActive;

    // ── Immutable display data ───────────────────────────────────────────────
    public string Name         { get; }
    public TimeSpan Duration   { get; }
    public string DurationText { get; }

    // ── Commands ────────────────────────────────────────────────────────────
    public IRelayCommand DeleteCommand { get; }

    private IBrush GetResource(string key) =>
        Avalonia.Application.Current?.TryGetResource(key, null, out var res) == true ? (IBrush)res! : Brushes.Transparent;

    public IBrush BackgroundBrush => IsActive
        ? GetResource("BrushSelectionBg")
        : Brushes.Transparent;

    public IBrush DotBrush => IsActive
        ? GetResource("BrushAccentSoft")
        : GetResource("BrushInactive");

    public IBrush NameForeground => IsActive
        ? GetResource("BrushTextStrong")
        : GetResource("BrushMuted");

    // ── Constructor ──────────────────────────────────────────────────────────
    public TaskItemViewModel(TaskItem item, Action<TaskItemViewModel> onDelete)
    {
        Name         = item.Name;
        Duration     = item.Duration;
        DurationText = DurationParser.Format(item.Duration);
        DeleteCommand = new RelayCommand(() => onDelete(this));
    }

    // ── Helpers ──────────────────────────────────────────────────────────────
    public TaskItem ToModel() => new(Name, Duration);
}


