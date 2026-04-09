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

