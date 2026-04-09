// Copyright (C) 2026 nps-05
// SPDX-License-Identifier: GPL-3.0-only


using System.Text.Json;
using RYT.Models;

namespace RYT.Services;

/// <summary>Saves and loads the task list to %APPDATA%/RYT/tasks.json.</summary>
public class TaskPersistence
{
    private static readonly string FilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "RYT", "tasks.json");

    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true
    };

    public List<TaskItem> Load()
    {
        try
        {
            if (!File.Exists(FilePath)) return new List<TaskItem>();
            var json = File.ReadAllText(FilePath);
            var dtos = JsonSerializer.Deserialize<List<TaskDto>>(json, Options);
            return dtos?
                .Where(d => !string.IsNullOrWhiteSpace(d.Name) && d.DurationSeconds > 0)
                .Select(d => new TaskItem(d.Name!, TimeSpan.FromSeconds(d.DurationSeconds)))
                .ToList() ?? new List<TaskItem>();
        }
        catch
        {
            return new List<TaskItem>();
        }
    }

    public void Save(IEnumerable<TaskItem> tasks)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            var dtos = tasks.Select(t => new TaskDto(t.Name, (long)t.Duration.TotalSeconds)).ToList();
            File.WriteAllText(FilePath, JsonSerializer.Serialize(dtos, Options));
        }
        catch { /* silently ignore save failures */ }
    }

    private record TaskDto(string? Name, long DurationSeconds);
}


