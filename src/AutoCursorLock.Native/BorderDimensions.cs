// Copyright (c) James La Novara-Gsell. All Rights Reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AutoCursorLock.Native;

using AutoCursorLock.Sdk.Models;

public record BorderDimensions(int Top, int Bottom, int Left, int Right);

public static class BorderDimensionsExtensions
{
    /// <summary>
    /// Shrinks the border dimensions by a margin.
    /// </summary>
    /// <param name="dimensions">The dimensions to adjust.</param>
    /// <param name="margin">The margin to apply.</param>
    /// <returns>The adjusted dimensions.</returns>
    public static BorderDimensions ApplyMargin(this BorderDimensions dimensions, AppLockMargin margin)
    {
        return new BorderDimensions(
            dimensions.Top + margin.Top,
            dimensions.Bottom - margin.Bottom,
            dimensions.Left + margin.Left,
            dimensions.Right - margin.Right);
    }

    internal static BorderDimensions FromNative(this NativeMethods.NativeRectangle rect)
    {
        return new BorderDimensions(rect.top, rect.bottom, rect.left, rect.right);
    }
}
