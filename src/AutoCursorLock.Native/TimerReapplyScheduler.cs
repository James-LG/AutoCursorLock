// Copyright (c) James La Novara-Gsell. All Rights Reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AutoCursorLock.Native;

/// <summary>
/// Implements <see cref="IReapplyScheduler"/> with a thread pool timer.
/// </summary>
public sealed class TimerReapplyScheduler : IReapplyScheduler
{
    /// <inheritdoc/>
    public IDisposable Schedule(TimeSpan dueTime, TimeSpan? period, Action callback)
    {
        return new Timer(_ => callback(), null, dueTime, period ?? Timeout.InfiniteTimeSpan);
    }
}
