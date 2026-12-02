// Copyright (c) James La Novara-Gsell. All Rights Reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AutoCursorLock.Sdk.Models;

/// <summary>
/// Represents the saved position and size of a window.
/// </summary>
/// <param name="Left">The left edge of the window in device independent pixels.</param>
/// <param name="Top">The top edge of the window in device independent pixels.</param>
/// <param name="Width">The width of the window in device independent pixels.</param>
/// <param name="Height">The height of the window in device independent pixels.</param>
/// <param name="IsMaximized">Whether the window was maximized.</param>
public record WindowPlacementModel(double Left, double Top, double Width, double Height, bool IsMaximized);
