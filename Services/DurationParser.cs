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


using System.Text.RegularExpressions;

namespace RYT.Services;

/// <summary>
/// Parses human-friendly duration strings into <see cref="TimeSpan"/>.
/// Supported:
///   "30"          → 30 minutes
///   "30m"         → 30 minutes
///   "30 minutes"  → 30 minutes
///   "1h"          → 1 hour
///   "1 hour"      → 1 hour
///   "1h30m"       → 90 minutes
///   "90s"         → 90 seconds
///   "1h 30m 45s"  → 1h 30m 45s
/// </summary>
public static class DurationParser
{
    // Matches one component: optional whitespace, digits, optional whitespace, unit
    private static readonly Regex ComponentRegex = new(
        @"(\d+)\s*(h(?:r|ours?)?|m(?:in(?:utes?)?)?|s(?:ec(?:onds?)?)?)",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    // Bare number with no unit
    private static readonly Regex BareNumberRegex = new(@"^\s*(\d+)\s*$");

    public static TimeSpan? TryParse(string? input)
    {
        if (string.IsNullOrWhiteSpace(input)) return null;

        // Bare number → minutes
        var bareMatch = BareNumberRegex.Match(input);
        if (bareMatch.Success)
        {
            int minutes = int.Parse(bareMatch.Groups[1].Value);
            return minutes > 0 ? TimeSpan.FromMinutes(minutes) : null;
        }

        // Component-based parsing
        var matches = ComponentRegex.Matches(input);
        if (matches.Count == 0) return null;

        int totalSeconds = 0;
        foreach (Match m in matches)
        {
            int value = int.Parse(m.Groups[1].Value);
            string unit = m.Groups[2].Value.ToLowerInvariant();

            totalSeconds += unit[0] switch
            {
                'h' => value * 3600,
                'm' => value * 60,
                's' => value,
                _   => 0
            };
        }

        return totalSeconds > 0 ? TimeSpan.FromSeconds(totalSeconds) : null;
    }

    /// <summary>Formats a TimeSpan back to a compact human-readable string.</summary>
    public static string Format(TimeSpan ts)
    {
        if (ts.TotalHours >= 1)
        {
            int h = (int)ts.TotalHours;
            int m = ts.Minutes;
            return m > 0 ? $"{h}h {m}m" : $"{h}h";
        }
        if (ts.TotalMinutes >= 1)
        {
            int m = (int)ts.TotalMinutes;
            int s = ts.Seconds;
            return s > 0 ? $"{m}m {s}s" : $"{m}m";
        }
        return $"{(int)ts.TotalSeconds}s";
    }
}

