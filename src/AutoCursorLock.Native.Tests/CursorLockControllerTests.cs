// Copyright (c) James La Novara-Gsell. All Rights Reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AutoCursorLock.Native.Tests;

using AutoCursorLock.Native.Tests.Fakes;
using AutoCursorLock.Sdk.Models;
using Microsoft.Extensions.Logging.Abstractions;

public class CursorLockControllerTests
{
    private static readonly IntPtr GameWindow = new (1);
    private static readonly IntPtr OtherGameWindow = new (2);

    private readonly FakeCursorClipper clipper = new ();
    private readonly FakeReapplyScheduler scheduler = new ();
    private readonly CursorLockController controller;

    public CursorLockControllerTests()
    {
        this.controller = new CursorLockController(this.clipper, this.scheduler, NullLogger<CursorLockController>.Instance);
    }

    [Fact]
    public void Apply_LocksToWindowImmediately()
    {
        this.controller.Apply(GameWindow, Target(interval: 0));

        Assert.Equal(new[] { this.clipper.WindowBorders! }, this.clipper.ClipCalls);
        Assert.Equal(this.clipper.WindowBorders, this.clipper.CurrentClip);
    }

    [Fact]
    public void Apply_MonitorLockType_LocksToMonitor()
    {
        this.clipper.MonitorBorders = new BorderDimensions(Top: 0, Bottom: 1080, Left: 0, Right: 1920);

        this.controller.Apply(GameWindow, Target(interval: 0) with { LockType = AppLockType.Monitor });

        Assert.Equal(this.clipper.MonitorBorders, this.clipper.CurrentClip);
    }

    [Fact]
    public void Apply_WithMargin_ShrinksLockedArea()
    {
        var margin = new AppLockMargin(Left: 5, Top: 10, Right: 15, Bottom: 20);

        this.controller.Apply(GameWindow, Target(interval: 0) with { Margin = margin });

        Assert.Equal(new BorderDimensions(Top: 110, Bottom: 680, Left: 205, Right: 985), this.clipper.CurrentClip);
    }

    [Fact]
    public void Apply_NoInterval_ChecksOnceAfterFocusDelay()
    {
        // issue #48: with interval 0 the lock was only applied once, before the game cleared it
        this.controller.Apply(GameWindow, Target(interval: 0));

        Assert.Equal(CursorLockController.FocusReapplyDelay, this.scheduler.Latest.DueTime);
        Assert.Null(this.scheduler.Latest.Period);
    }

    [Theory]
    [InlineData(10, 10)]
    [InlineData(250, 250)]
    [InlineData(500, 250)]
    public void Apply_WithInterval_ChecksByFocusDelayThenEveryInterval(int interval, int expectedDueMs)
    {
        this.controller.Apply(GameWindow, Target(interval));

        Assert.Equal(TimeSpan.FromMilliseconds(expectedDueMs), this.scheduler.Latest.DueTime);
        Assert.Equal(TimeSpan.FromMilliseconds(interval), this.scheduler.Latest.Period);
    }

    [Fact]
    public void Check_AfterGameClearsClip_LocksAgain()
    {
        this.controller.Apply(GameWindow, Target(interval: 0));
        this.clipper.ClearClip();

        this.scheduler.Latest.Fire();

        Assert.Equal(this.clipper.WindowBorders, this.clipper.CurrentClip);
        Assert.Equal(2, this.clipper.ClipCalls.Count);
    }

    [Fact]
    public void Check_WhenStillLocked_DoesNotClipAgain()
    {
        // issue #48: re-clipping on every tick made the pointer stutter
        this.controller.Apply(GameWindow, Target(interval: 10));

        for (var i = 0; i < 100; i++)
        {
            this.scheduler.Latest.Fire();
        }

        Assert.Single(this.clipper.ClipCalls);
    }

    [Fact]
    public void Check_WhenGameSetsTighterClip_KeepsIt()
    {
        // games that capture the mouse clip it to a single pixel inside the window; re-clipping would fight them
        this.controller.Apply(GameWindow, Target(interval: 10));
        var gameClip = new BorderDimensions(Top: 400, Bottom: 401, Left: 600, Right: 601);
        this.clipper.CurrentClip = gameClip;

        for (var i = 0; i < 10; i++)
        {
            this.scheduler.Latest.Fire();
        }

        Assert.Single(this.clipper.ClipCalls);
        Assert.Equal(gameClip, this.clipper.CurrentClip);
    }

    [Fact]
    public void Check_WhenGameClipReachesLockEdges_KeepsIt()
    {
        this.controller.Apply(GameWindow, Target(interval: 10));
        this.clipper.CurrentClip = this.clipper.WindowBorders! with { Left = 300 };

        this.scheduler.Latest.Fire();

        Assert.Single(this.clipper.ClipCalls);
    }

    [Theory]
    [InlineData(99, 700, 200, 1000)]
    [InlineData(100, 701, 200, 1000)]
    [InlineData(100, 700, 199, 1000)]
    [InlineData(100, 700, 200, 1001)]
    [InlineData(-1000, 2000, -1000, 3000)]
    public void Check_WhenGameClipLetsCursorLeave_LocksAgain(int top, int bottom, int left, int right)
    {
        this.controller.Apply(GameWindow, Target(interval: 10));
        this.clipper.CurrentClip = new BorderDimensions(top, bottom, left, right);

        this.scheduler.Latest.Fire();

        Assert.Equal(2, this.clipper.ClipCalls.Count);
        Assert.Equal(this.clipper.WindowBorders, this.clipper.CurrentClip);
    }

    [Fact]
    public void Check_GameCapturesThenReleasesMouse_OnlyRelocksOnRelease()
    {
        // the pattern seen in Deadlock: a one-pixel clip while the camera has the mouse, then no clip in menus
        this.controller.Apply(GameWindow, Target(interval: 10));

        this.clipper.CurrentClip = new BorderDimensions(Top: 400, Bottom: 401, Left: 600, Right: 601);
        this.scheduler.Latest.Fire();
        this.scheduler.Latest.Fire();
        this.clipper.ClearClip();
        this.scheduler.Latest.Fire();
        this.scheduler.Latest.Fire();

        Assert.Equal(2, this.clipper.ClipCalls.Count);
        Assert.Equal(this.clipper.WindowBorders, this.clipper.CurrentClip);
    }

    [Fact]
    public void Check_WhenWindowsClampsClip_DoesNotClipAgain()
    {
        // a window partly off screen gets a clip Windows clamps to the screen, which never equals the requested border
        this.clipper.WindowBorders = new BorderDimensions(Top: -50, Bottom: 700, Left: 200, Right: 1000);
        this.clipper.AdjustClip = border => border with { Top = Math.Max(border.Top, 0) };
        this.controller.Apply(GameWindow, Target(interval: 10));

        this.scheduler.Latest.Fire();
        this.scheduler.Latest.Fire();

        Assert.Single(this.clipper.ClipCalls);
    }

    [Fact]
    public void Check_AfterWindowMoves_LocksToNewArea()
    {
        this.controller.Apply(GameWindow, Target(interval: 10));
        var moved = new BorderDimensions(Top: 100, Bottom: 700, Left: 280, Right: 1080);
        this.clipper.WindowBorders = moved;

        this.scheduler.Latest.Fire();

        Assert.Equal(moved, this.clipper.CurrentClip);
    }

    [Fact]
    public void Check_AfterLockFailed_TriesAgain()
    {
        this.clipper.FailClip = true;
        this.controller.Apply(GameWindow, Target(interval: 10));
        this.clipper.FailClip = false;

        this.scheduler.Latest.Fire();

        Assert.Equal(2, this.clipper.ClipCalls.Count);
        Assert.Equal(this.clipper.WindowBorders, this.clipper.CurrentClip);
    }

    [Fact]
    public void Check_WhenWindowClosed_Unlocks()
    {
        this.controller.Apply(GameWindow, Target(interval: 10));
        this.clipper.WindowBorders = null;

        this.scheduler.Latest.Fire();

        Assert.False(this.clipper.IsClipped);
    }

    [Fact]
    public void Apply_WhenWindowAlreadyClosed_UnlocksPreviousLock()
    {
        this.controller.Apply(GameWindow, Target(interval: 0));
        this.clipper.WindowBorders = null;

        this.controller.Apply(OtherGameWindow, Target(interval: 0));

        Assert.False(this.clipper.IsClipped);
    }

    [Fact]
    public void Apply_FocusChange_CancelsPreviousSchedule()
    {
        this.controller.Apply(GameWindow, Target(interval: 10));
        var first = this.scheduler.Latest;

        this.controller.Apply(OtherGameWindow, Target(interval: 10));

        Assert.True(first.IsDisposed);
        Assert.False(this.scheduler.Latest.IsDisposed);
    }

    [Fact]
    public void Check_FromReplacedSchedule_IsIgnored()
    {
        this.controller.Apply(GameWindow, Target(interval: 10));
        var stale = this.scheduler.Latest;
        this.controller.Apply(OtherGameWindow, target: null);

        // a tick that was already queued when the schedule was cancelled
        stale.Fire();

        Assert.False(this.clipper.IsClipped);
    }

    [Fact]
    public void Apply_NoTarget_UnlocksWithoutScheduling()
    {
        this.controller.Apply(GameWindow, Target(interval: 10));

        this.controller.Apply(OtherGameWindow, target: null);

        Assert.False(this.clipper.IsClipped);
        Assert.Single(this.scheduler.Schedules);
        Assert.True(this.scheduler.Latest.IsDisposed);
    }

    [Fact]
    public void Apply_ForcesLockEvenWhenAlreadyLocked()
    {
        // a focus change or toggle always re-clips, in case another app changed the clip to the same area
        this.controller.Apply(GameWindow, Target(interval: 0));

        this.controller.Apply(GameWindow, Target(interval: 0));

        Assert.Equal(2, this.clipper.ClipCalls.Count);
    }

    [Fact]
    public void Release_UnlocksAndIgnoresPendingChecks()
    {
        this.controller.Apply(GameWindow, Target(interval: 10));
        var pending = this.scheduler.Latest;

        this.controller.Release();
        pending.Fire();

        Assert.True(pending.IsDisposed);
        Assert.False(this.clipper.IsClipped);
        Assert.Single(this.clipper.ClipCalls);
    }

    private static CursorLockTarget Target(int interval) => new ("game", AppLockType.Window, Margin: null, interval);
}
