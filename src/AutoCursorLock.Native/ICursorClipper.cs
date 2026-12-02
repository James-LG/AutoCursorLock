// Copyright (c) James La Novara-Gsell. All Rights Reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AutoCursorLock.Native;

/// <summary>
/// Reads and changes the area the cursor is confined to.
/// </summary>
public interface ICursorClipper
{
    /// <summary>
    /// Gets the client area of a window, excluding its title bar and borders.
    /// </summary>
    /// <param name="hwnd">The window handle.</param>
    /// <returns>The window's client area.</returns>
    /// <exception cref="InvalidOperationException">If the window's area could not be read, for example because it closed.</exception>
    BorderDimensions GetWindowBorders(IntPtr hwnd);

    /// <summary>
    /// Gets the area of the monitor a window is on.
    /// </summary>
    /// <param name="hwnd">The window handle.</param>
    /// <returns>The monitor's area.</returns>
    BorderDimensions GetMonitorBorders(IntPtr hwnd);

    /// <summary>
    /// Confines the cursor to an area.
    /// </summary>
    /// <param name="border">The area to confine the cursor to.</param>
    /// <returns>Whether the cursor was confined.</returns>
    bool Clip(BorderDimensions border);

    /// <summary>
    /// Lets the cursor move freely again.
    /// </summary>
    /// <returns>Whether the cursor was released.</returns>
    bool Unclip();

    /// <summary>
    /// Gets the area the cursor is currently confined to.
    /// </summary>
    /// <returns>The current clip, or <see langword="null"/> if it could not be read.</returns>
    BorderDimensions? GetClip();
}
