// Copyright (c) James La Novara-Gsell. All Rights Reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AutoCursorLock.Native.Tests.Fakes;

/// <summary>
/// An in-memory cursor clip that records every change.
/// </summary>
internal sealed class FakeCursorClipper : ICursorClipper
{
    /// <summary>
    /// The clip Windows reports when the cursor is not confined: the whole virtual screen.
    /// </summary>
    public static readonly BorderDimensions FullScreen = new (Top: 0, Bottom: 1440, Left: 0, Right: 2560);

    /// <summary>
    /// Gets or sets the client area of the focused window. Set to <see langword="null"/> to act like a closed window.
    /// </summary>
    public BorderDimensions? WindowBorders { get; set; } = new (Top: 100, Bottom: 700, Left: 200, Right: 1000);

    /// <summary>
    /// Gets or sets the area of the focused window's monitor.
    /// </summary>
    public BorderDimensions MonitorBorders { get; set; } = FullScreen;

    /// <summary>
    /// Gets or sets the current cursor clip.
    /// </summary>
    public BorderDimensions CurrentClip { get; set; } = FullScreen;

    /// <summary>
    /// Gets or sets a value indicating whether <see cref="Clip"/> fails.
    /// </summary>
    public bool FailClip { get; set; }

    /// <summary>
    /// Gets or sets how Windows adjusts a requested clip, such as clamping it to the screen.
    /// </summary>
    public Func<BorderDimensions, BorderDimensions> AdjustClip { get; set; } = border => border;

    /// <summary>
    /// Gets every area passed to <see cref="Clip"/>.
    /// </summary>
    public List<BorderDimensions> ClipCalls { get; } = new ();

    /// <summary>
    /// Gets the number of times <see cref="Unclip"/> was called.
    /// </summary>
    public int UnclipCalls { get; private set; }

    /// <summary>
    /// Gets a value indicating whether the cursor is currently confined.
    /// </summary>
    public bool IsClipped => CurrentClip != FullScreen;

    /// <summary>
    /// Acts like a game clearing the cursor clip.
    /// </summary>
    public void ClearClip() => CurrentClip = FullScreen;

    /// <inheritdoc/>
    public BorderDimensions GetWindowBorders(IntPtr hwnd) => WindowBorders ?? throw new InvalidOperationException("Failed to get window rect.");

    /// <inheritdoc/>
    public BorderDimensions GetMonitorBorders(IntPtr hwnd) => MonitorBorders;

    /// <inheritdoc/>
    public bool Clip(BorderDimensions border)
    {
        ClipCalls.Add(border);
        if (FailClip)
        {
            return false;
        }

        CurrentClip = AdjustClip(border);
        return true;
    }

    /// <inheritdoc/>
    public bool Unclip()
    {
        UnclipCalls++;
        CurrentClip = FullScreen;
        return true;
    }

    /// <inheritdoc/>
    public BorderDimensions? GetClip() => CurrentClip;
}
