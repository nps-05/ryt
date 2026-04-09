// Copyright (C) 2026 nps-05
// SPDX-License-Identifier: GPL-3.0-only


using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace RYT.Services;

/// <summary>
/// Plays short notification chimes on task switch and session end.
/// Sounds only play on Windows (P/Invoke kernel32 Beep). No-op elsewhere.
/// </summary>
public class SoundService
{
    [SupportedOSPlatform("windows")]
    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool Beep(uint dwFreq, uint dwDuration);

    public void PlayTaskSwitch()
    {
        Task.Run(() =>
        {
            try
            {
                if (OperatingSystem.IsWindows())
                {
                    Beep(880, 120);
                    Thread.Sleep(60);
                    Beep(1100, 180);
                }
            }
            catch { /* ignore audio failures */ }
        });
    }

    public void PlaySessionEnd()
    {
        Task.Run(() =>
        {
            try
            {
                if (OperatingSystem.IsWindows())
                {
                    Beep(1100, 120);
                    Thread.Sleep(60);
                    Beep(880, 120);
                    Thread.Sleep(60);
                    Beep(660, 300);
                }
            }
            catch { /* ignore audio failures */ }
        });
    }
}


