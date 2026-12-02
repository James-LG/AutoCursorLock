// Copyright (c) James La Novara-Gsell. All Rights Reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AutoCursorLock.Native;

/// <summary>
/// Implements <see cref="ICursorClipper"/> with the Win32 API.
/// </summary>
public sealed class Win32CursorClipper : ICursorClipper
{
    /// <inheritdoc/>
    public BorderDimensions GetWindowBorders(IntPtr hwnd) => ApplicationHandler.GetApplicationBorders(hwnd);

    /// <inheritdoc/>
    public BorderDimensions GetMonitorBorders(IntPtr hwnd) => ApplicationHandler.GetMonitorBorders(hwnd);

    /// <inheritdoc/>
    public bool Clip(BorderDimensions border) => MouseHandler.LockCursorToBorder(border);

    /// <inheritdoc/>
    public bool Unclip() => MouseHandler.UnlockCursor();

    /// <inheritdoc/>
    public BorderDimensions? GetClip() => MouseHandler.GetCursorClip();
}
