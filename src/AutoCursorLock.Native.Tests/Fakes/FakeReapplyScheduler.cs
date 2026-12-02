// Copyright (c) James La Novara-Gsell. All Rights Reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AutoCursorLock.Native.Tests.Fakes;

/// <summary>
/// A scheduler whose callbacks only run when a test fires them.
/// </summary>
internal sealed class FakeReapplyScheduler : IReapplyScheduler
{
    /// <summary>
    /// Gets every schedule created, oldest first.
    /// </summary>
    public List<ScheduledCheck> Schedules { get; } = new ();

    /// <summary>
    /// Gets the most recent schedule.
    /// </summary>
    public ScheduledCheck Latest => Schedules[^1];

    /// <inheritdoc/>
    public IDisposable Schedule(TimeSpan dueTime, TimeSpan? period, Action callback)
    {
        var check = new ScheduledCheck(dueTime, period, callback);
        Schedules.Add(check);
        return check;
    }

    /// <summary>
    /// A scheduled check of the cursor lock.
    /// </summary>
    internal sealed class ScheduledCheck : IDisposable
    {
        private readonly Action callback;

        /// <summary>
        /// Initializes a new instance of the <see cref="ScheduledCheck"/> class.
        /// </summary>
        /// <param name="dueTime">The delay before the first run.</param>
        /// <param name="period">The delay between later runs.</param>
        /// <param name="callback">The callback to run.</param>
        public ScheduledCheck(TimeSpan dueTime, TimeSpan? period, Action callback)
        {
            DueTime = dueTime;
            Period = period;
            this.callback = callback;
        }

        /// <summary>
        /// Gets the delay before the first run.
        /// </summary>
        public TimeSpan DueTime { get; }

        /// <summary>
        /// Gets the delay between later runs, or <see langword="null"/> if it only runs once.
        /// </summary>
        public TimeSpan? Period { get; }

        /// <summary>
        /// Gets a value indicating whether the schedule was cancelled.
        /// </summary>
        public bool IsDisposed { get; private set; }

        /// <summary>
        /// Runs the callback, even if the schedule was cancelled, like a timer tick that was already queued.
        /// </summary>
        public void Fire() => this.callback();

        /// <inheritdoc/>
        public void Dispose() => IsDisposed = true;
    }
}
