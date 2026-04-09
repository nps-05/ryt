// Copyright (C) 2026 nps-05
// SPDX-License-Identifier: GPL-3.0-only


namespace RYT.Models;

/// <summary>Records how one task slot was spent during the session.</summary>
public record TaskRunRecord(
    string TaskName,
    TimeSpan Allocated,
    TimeSpan Actual,
    bool WasSkipped
);


