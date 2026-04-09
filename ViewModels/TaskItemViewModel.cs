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

