// Copyright (C) 2026 nps-05
// SPDX-License-Identifier: GPL-3.0-only


using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using RYT.Services;
using RYT.ViewModels;
using RYT.Views;

namespace RYT;

public partial class App : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var persistence = new TaskPersistence();
            var sound       = new SoundService();
            var vm          = new MainViewModel(persistence, sound);

            desktop.MainWindow = new MainWindow { DataContext = vm };
        }

        base.OnFrameworkInitializationCompleted();
    }
}

