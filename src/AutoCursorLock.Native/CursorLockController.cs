// Copyright (c) James La Novara-Gsell. All Rights Reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AutoCursorLock.Native;

using System.Runtime.InteropServices;
using AutoCursorLock.Sdk.Models;
using Microsoft.Extensions.Logging;

/// <summary>
/// Locks the cursor to the focused app and keeps it locked.
/// </summary>
/// <remarks>
/// Many games clear the cursor clip shortly after they gain focus, so the lock is checked again
/// after <see cref="FocusReapplyDelay"/>, then on every reapply interval if one is set.
/// Checks only re-clip the cursor when the target area changed or the current clip lets the cursor
/// leave it, since calling ClipCursor repeatedly makes the pointer stutter. A tighter clip set by the
/// game itself is left alone.
/// </remarks>
public sealed class CursorLockController : IDisposable
{
    /// <summary>
    /// How long after an app gains focus to check the cursor lock again.
    /// </summary>
    public static readonly TimeSpan FocusReapplyDelay = TimeSpan.FromMilliseconds(250);

    private readonly ICursorClipper clipper;
    private readonly IReapplyScheduler scheduler;
    private readonly ILogger<CursorLockController> logger;
    private readonly object sync = new ();

    private IDisposable? schedule;
    private long generation;

    /// <summary>
    /// The border most recently requested for the cursor lock, or <see langword="null"/> if not locked.
    /// </summary>
    private BorderDimensions? appliedBorder;

    /// <summary>
    /// The cursor clip Windows reported right after the lock was applied.
    /// May differ from <see cref="appliedBorder"/> because Windows clamps the clip to the screen.
    /// </summary>
    private BorderDimensions? appliedClip;

    /// <summary>
    /// Initializes a new instance of the <see cref="CursorLockController"/> class.
    /// </summary>
    /// <param name="clipper">Reads and changes the cursor clip.</param>
    /// <param name="scheduler">Schedules later checks of the lock.</param>
    /// <param name="logger">The logger.</param>
    public CursorLockController(ICursorClipper clipper, IReapplyScheduler scheduler, ILogger<CursorLockController> logger)
    {
        this.clipper = clipper;
        this.scheduler = scheduler;
        this.logger = logger;
    }

    /// <summary>
    /// Locks the cursor to a newly focused window, or unlocks it.
    /// Call this whenever focus changes or the lock is toggled.
    /// </summary>
    /// <param name="hwnd">The handle of the focused window.</param>
    /// <param name="target">How to lock the cursor, or <see langword="null"/> to unlock it.</param>
    public void Apply(IntPtr hwnd, CursorLockTarget? target)
    {
        lock (this.sync)
        {
            CancelSchedule();

            if (target is null)
            {
                ReleaseLock();
                return;
            }

            var period = target.ReapplyLockInterval > 0 ? TimeSpan.FromMilliseconds(target.ReapplyLockInterval) : (TimeSpan?)null;
            var dueTime = period is { } p && p < FocusReapplyDelay ? p : FocusReapplyDelay;

            var scheduleGeneration = this.generation;
            this.schedule = this.scheduler.Schedule(dueTime, period, () => OnScheduledCheck(scheduleGeneration, hwnd, target));

            AdjustLock(hwnd, target, force: true);
        }
    }

    /// <summary>
    /// Stops checking the lock and unlocks the cursor.
    /// </summary>
    public void Release()
    {
        lock (this.sync)
        {
            CancelSchedule();
            ReleaseLock();
        }
    }

    /// <inheritdoc/>
    public void Dispose() => Release();

    private void CancelSchedule()
    {
        // bumping the generation makes a check already queued by the old schedule do nothing
        this.generation++;
        this.schedule?.Dispose();
        this.schedule = null;
    }

    private void OnScheduledCheck(long scheduleGeneration, IntPtr hwnd, CursorLockTarget target)
    {
        lock (this.sync)
        {
            if (scheduleGeneration != this.generation)
            {
                return;
            }

            AdjustLock(hwnd, target, force: false);
        }
    }

    private void AdjustLock(IntPtr hwnd, CursorLockTarget target, bool force)
    {
        BorderDimensions border;
        try
        {
            border = target.LockType switch
            {
                AppLockType.Window => this.clipper.GetWindowBorders(hwnd),
                AppLockType.Monitor => this.clipper.GetMonitorBorders(hwnd),
                _ => throw new NotImplementedException("Invalid AppLockType"),
            };
        }
        catch (InvalidOperationException ex)
        {
            // The window may have closed between the focus change and a check.
            // Release any existing lock so the cursor is not left clipped to a stale area.
            this.logger.LogDebug(ex, "Could not get the borders of {ProcessName}", target.ProcessName);
            ReleaseLock();
            return;
        }

        if (target.Margin is not null)
        {
            border = border.ApplyMargin(target.Margin);
        }

        if (!force && border == this.appliedBorder && this.appliedClip is { } appliedClip && this.clipper.GetClip() is { } clip && clip.IsWithin(appliedClip))
        {
            // Still locked to the right area, or the game set its own clip inside it, such as a single pixel
            // while it captures the mouse; keep it rather than fight the game over a clip that is already safe.
            return;
        }

        this.logger.LogInformation("Locking cursor to {ProcessName} {AppLockType}", target.ProcessName, target.LockType);

        if (!this.clipper.Clip(border))
        {
            this.logger.LogError("Lock cursor error code {ErrorCode}", Marshal.GetLastWin32Error());
            this.appliedBorder = null;
            this.appliedClip = null;
        }
        else
        {
            this.logger.LogDebug("Cursor locked");
            this.appliedBorder = border;
            this.appliedClip = this.clipper.GetClip();
        }
    }

    private void ReleaseLock()
    {
        this.appliedBorder = null;
        this.appliedClip = null;

        if (!this.clipper.Unclip())
        {
            this.logger.LogError("Unlock cursor error code {ErrorCode}", Marshal.GetLastWin32Error());
        }
        else
        {
            this.logger.LogDebug("Cursor unlocked");
        }
    }
}
