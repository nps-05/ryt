// Copyright (C) 2026 nps-05
// SPDX-License-Identifier: GPL-3.0-only


using Avalonia.Controls;
using RYT.ViewModels;
using RYT.Views;

namespace RYT;

/// <summary>
/// Maps ViewModel types to View types by convention
/// (not used for MainWindow – that is wired directly in App.axaml.cs).
/// </summary>
public class ViewLocator : Avalonia.Controls.Templates.IDataTemplate
{
    public Control? Build(object? param)
    {
        if (param is null) return null;
        var name = param.GetType().FullName!.Replace("ViewModel", "View");
        var type = Type.GetType(name);
        return type != null
            ? (Control)Activator.CreateInstance(type)!
            : new TextBlock { Text = $"View not found: {name}" };
    }

    public bool Match(object? data) => data is ViewModelBase;
}


