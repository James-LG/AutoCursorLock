// Copyright (c) James La Novara-Gsell. All Rights Reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AutoCursorLock.Native;

/// <summary>
/// Schedules the cursor lock to be checked again later.
/// </summary>
public interface IReapplyScheduler
{
    /// <summary>
    /// Runs a callback once after a delay, then repeatedly if a period is given.
    /// </summary>
    /// <param name="dueTime">How long to wait before the first run.</param>
    /// <param name="period">How long to wait between later runs, or <see langword="null"/> to run only once.</param>
    /// <param name="callback">The callback to run.</param>
    /// <returns>A handle that stops future runs when disposed.</returns>
    IDisposable Schedule(TimeSpan dueTime, TimeSpan? period, Action callback);
}
