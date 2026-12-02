// Copyright (c) James La Novara-Gsell. All Rights Reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AutoCursorLock.Native;

using AutoCursorLock.Sdk.Models;

/// <summary>
/// Describes how to lock the cursor to a focused app.
/// </summary>
/// <param name="ProcessName">The name of the app's process, used for logging.</param>
/// <param name="LockType">Whether to lock to the app's window or its monitor.</param>
/// <param name="Margin">The margin to shrink the locked area by, if any.</param>
/// <param name="ReapplyLockInterval">How often in milliseconds to check the lock while the app has focus, or 0 to only check once after it gains focus.</param>
public record CursorLockTarget(string ProcessName, AppLockType LockType, AppLockMargin? Margin, int ReapplyLockInterval);
