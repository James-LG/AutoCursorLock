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

    /// <summary>
    /// Gets whether an area lies entirely inside another.
    /// </summary>
    /// <param name="inner">The area to test.</param>
    /// <param name="outer">The area it must fit in.</param>
    /// <returns>Whether <paramref name="inner"/> is inside <paramref name="outer"/>, edges included.</returns>
    public static bool IsWithin(this BorderDimensions inner, BorderDimensions outer)
    {
        return inner.Left >= outer.Left && inner.Top >= outer.Top && inner.Right <= outer.Right && inner.Bottom <= outer.Bottom;
    }

    internal static BorderDimensions FromNative(this NativeMethods.NativeRectangle rect)
    {
        return new BorderDimensions(rect.top, rect.bottom, rect.left, rect.right);
    }
}
