// Copyright (c) James La Novara-Gsell. All Rights Reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AutoCursorLock.Native;

using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

/// <summary>
/// Handles application specific tasks.
/// </summary>
public static class ApplicationHandler
{
    /// <summary>
    /// Window class of the frame that hosts a UWP app.
    /// </summary>
    private const string FrameWindowClassName = "ApplicationFrameWindow";

    /// <summary>
    /// Window class of a UWP app's content window.
    /// </summary>
    private const string CoreWindowClassName = "Windows.UI.Core.CoreWindow";

    /// <summary>
    /// The Windows directory with a trailing separator; packages built into Windows are installed under it.
    /// </summary>
    private static readonly string WindowsDirectory = Environment.GetFolderPath(Environment.SpecialFolder.Windows) + Path.DirectorySeparatorChar;

    /// <summary>
    /// Gets the process that owns a window's content, resolving UWP frame windows to the hosted app.
    /// </summary>
    /// <param name="window">The window handle.</param>
    /// <param name="processId">The id of the process that owns the window.</param>
    /// <returns>The process; the caller must dispose it.</returns>
    /// <exception cref="ArgumentException">If the process is not running.</exception>
    public static Process GetContentProcess(IntPtr window, uint processId)
    {
        if (GetClassName(window) == FrameWindowClassName)
        {
            processId = GetHostedProcessId(window, processId);
        }

        return Process.GetProcessById((int)processId);
    }

    /// <summary>
    /// Gets whether a process is a user app: it has a main window or is a Microsoft Store app, and is not built into Windows.
    /// </summary>
    /// <param name="processId">The process id.</param>
    /// <param name="hasMainWindow">Whether the process has a main window.</param>
    /// <returns>Whether the process is a user app.</returns>
    public static bool IsUserApp(uint processId, bool hasMainWindow)
    {
        var packageFullName = GetPackageName(processId, NativeMethods.GetPackageFullName);
        return packageFullName is null ? hasMainWindow : !IsWindowsPackage(packageFullName);
    }

    /// <summary>
    /// Gets the size in pixel of a window's border.
    /// </summary>
    /// <param name="window">The handle of the window.</param>
    /// <returns>Returns the border size in pixel.</returns>
    public static BorderDimensions GetWindowBorderSizes(IntPtr window)
    {
        var windowBorderSizes = default(NativeMethods.NativeRectangle);

        var styles = NativeMethods.GetWindowLong(window, NativeMethods.GetWindowLongIndex.GWL_STYLE);

        // Window has title-bar
        if (styles.HasFlag(NativeMethods.WindowStyles.WS_CAPTION))
        {
            windowBorderSizes.top += NativeMethods.GetSystemMetrics(NativeMethods.SystemMetric.SM_CYCAPTION);
        }

        // Window has re-sizable borders
        if (styles.HasFlag(NativeMethods.WindowStyles.WS_THICKFRAME))
        {
            windowBorderSizes.left += NativeMethods.GetSystemMetrics(NativeMethods.SystemMetric.SM_CXSIZEFRAME);
            windowBorderSizes.right += NativeMethods.GetSystemMetrics(NativeMethods.SystemMetric.SM_CXSIZEFRAME);
            windowBorderSizes.top += NativeMethods.GetSystemMetrics(NativeMethods.SystemMetric.SM_CYSIZEFRAME);
            windowBorderSizes.bottom += NativeMethods.GetSystemMetrics(NativeMethods.SystemMetric.SM_CYSIZEFRAME);
        }
        else if (styles.HasFlag(NativeMethods.WindowStyles.WS_BORDER) || styles.HasFlag(NativeMethods.WindowStyles.WS_CAPTION))
        {
            // Window has normal borders
            windowBorderSizes.left += NativeMethods.GetSystemMetrics(NativeMethods.SystemMetric.SM_CXFIXEDFRAME);
            windowBorderSizes.right += NativeMethods.GetSystemMetrics(NativeMethods.SystemMetric.SM_CXFIXEDFRAME);
            windowBorderSizes.top += NativeMethods.GetSystemMetrics(NativeMethods.SystemMetric.SM_CYFIXEDFRAME);
            windowBorderSizes.bottom += NativeMethods.GetSystemMetrics(NativeMethods.SystemMetric.SM_CYFIXEDFRAME);
        }

        return new BorderDimensions(windowBorderSizes.top, windowBorderSizes.bottom, windowBorderSizes.left, windowBorderSizes.right);
    }

    /// <summary>
    /// Gets the border dimensions of the application.
    /// </summary>
    /// <param name="window">The window handle.</param>
    /// <returns>The border dimensions of the window.</returns>
    /// <exception cref="InvalidOperationException">If the native methods could not get the window's rectangle.</exception>
    public static BorderDimensions GetApplicationBorders(IntPtr window)
    {
        if (NativeMethods.GetWindowRect(window, out var rect))
        {
            var border = ApplicationHandler.GetWindowBorderSizes(window);

            rect.top += border.Top;
            rect.bottom -= border.Bottom;
            rect.left += border.Left;
            rect.right -= border.Right;

            return new BorderDimensions(rect.top, rect.bottom, rect.left, rect.right);
        }

        throw new InvalidOperationException("Failed to get window rect.");
    }

    /// <summary>
    /// Gets the border dimensions of the monitor the window is on.
    /// </summary>
    /// <param name="window">The window handle.</param>
    /// <returns>The border dimensions of the monitor the window is on.</returns>
    public static BorderDimensions GetMonitorBorders(IntPtr window)
    {
        var monitor = NativeMethods.MonitorFromWindow(window, NativeMethods.MONITOR_DEFAULTTONEAREST);

        var monitorInfo = new NativeMethods.NativeMonitorInfo();
        NativeMethods.GetMonitorInfo(monitor, monitorInfo);

        return BorderDimensionsExtensions.FromNative(monitorInfo.Monitor);
    }

    /// <summary>
    /// Gets the id of the app process hosted by a UWP frame window.
    /// </summary>
    /// <param name="frameWindow">The frame window handle.</param>
    /// <param name="frameProcessId">The id of the process that owns the frame.</param>
    /// <returns>The hosted process id, or <paramref name="frameProcessId"/> if not found.</returns>
    private static uint GetHostedProcessId(IntPtr frameWindow, uint frameProcessId)
    {
        var coreWindowProcessId = GetCoreWindowProcessId(frameWindow);

        if (coreWindowProcessId != 0)
        {
            return coreWindowProcessId;
        }

        // The content window is not always parented to the frame, but the frame's
        // app user model id ("<package family name>!<app id>") still identifies the app.
        var packageFamilyName = GetAppUserModelId(frameWindow)?.Split('!', 2)[0];
        return string.IsNullOrEmpty(packageFamilyName) ? frameProcessId : FindPackageProcessId(packageFamilyName) ?? frameProcessId;
    }

    /// <summary>
    /// Gets the id of the process that owns the UWP content window inside a frame window.
    /// </summary>
    /// <param name="frameWindow">The frame window handle.</param>
    /// <returns>The process id, or 0 if the frame has no content window.</returns>
    private static uint GetCoreWindowProcessId(IntPtr frameWindow)
    {
        uint processId = 0;

        // Stops at the first CoreWindow child and records the process that owns it.
        bool FindCoreWindow(IntPtr childWindow, IntPtr lParam)
        {
            if (GetClassName(childWindow) != CoreWindowClassName)
            {
                return true; // keep looking
            }

            _ = NativeMethods.GetWindowThreadProcessId(childWindow, out processId);
            return false; // found it, stop enumerating
        }

        NativeMethods.EnumChildWindows(frameWindow, FindCoreWindow, IntPtr.Zero);
        return processId;
    }

    /// <summary>
    /// Finds a running process that belongs to a package.
    /// </summary>
    /// <param name="packageFamilyName">The package family name.</param>
    /// <returns>The process id, or <see langword="null"/> if none is running.</returns>
    private static uint? FindPackageProcessId(string packageFamilyName)
    {
        var processes = Process.GetProcesses();
        try
        {
            foreach (var process in processes)
            {
                var processId = (uint)process.Id;

                if (string.Equals(GetPackageName(processId, NativeMethods.GetPackageFamilyName), packageFamilyName, StringComparison.OrdinalIgnoreCase))
                {
                    return processId;
                }
            }

            return null;
        }
        finally
        {
            foreach (var process in processes)
            {
                process.Dispose();
            }
        }
    }

    /// <summary>
    /// Gets the app user model id of a window.
    /// </summary>
    /// <param name="window">The window handle.</param>
    /// <returns>The app user model id, or <see langword="null"/> if the window has none.</returns>
    private static string? GetAppUserModelId(IntPtr window)
    {
        var propertyStoreId = typeof(NativeMethods.IPropertyStore).GUID;

        if (NativeMethods.SHGetPropertyStoreForWindow(window, ref propertyStoreId, out var propertyStore) != 0)
        {
            return null;
        }

        try
        {
            var propertyKey = NativeMethods.PKEY_AppUserModel_ID;

            if (propertyStore.GetValue(ref propertyKey, out var propertyValue) != 0)
            {
                return null;
            }

            try
            {
                return propertyValue.ValueType == NativeMethods.VT_LPWSTR ? Marshal.PtrToStringUni(propertyValue.Value) : null;
            }
            finally
            {
                NativeMethods.PropVariantClear(ref propertyValue);
            }
        }
        finally
        {
            // the guard tells the platform analyzer this COM call only runs on Windows
            if (OperatingSystem.IsWindows())
            {
                Marshal.ReleaseComObject(propertyStore);
            }
        }
    }

    /// <summary>
    /// Gets a package name of a process using the given Windows function.
    /// </summary>
    /// <param name="processId">The process id.</param>
    /// <param name="getPackageName">Gets the package full name or family name.</param>
    /// <returns>The package name, or <see langword="null"/> if the process is not packaged or cannot be opened.</returns>
    private static string? GetPackageName(uint processId, NativeMethods.PackageNameGetter getPackageName)
    {
        var processHandle = NativeMethods.OpenProcess(NativeMethods.PROCESS_QUERY_LIMITED_INFORMATION, false, processId);

        if (processHandle == IntPtr.Zero)
        {
            return null;
        }

        try
        {
            uint nameLength = 0;

            if (getPackageName(processHandle, ref nameLength, null) != NativeMethods.ERROR_INSUFFICIENT_BUFFER)
            {
                return null;
            }

            var packageName = new StringBuilder((int)nameLength);
            return getPackageName(processHandle, ref nameLength, packageName) == 0 ? packageName.ToString() : null;
        }
        finally
        {
            NativeMethods.CloseHandle(processHandle);
        }
    }

    /// <summary>
    /// Gets whether a package is built into Windows, judged by whether it is installed under the Windows directory.
    /// </summary>
    /// <param name="packageFullName">The package full name.</param>
    /// <returns>Whether the package is built into Windows.</returns>
    private static bool IsWindowsPackage(string packageFullName)
    {
        uint pathLength = 0;

        if (NativeMethods.GetPackagePathByFullName(packageFullName, ref pathLength, null) != NativeMethods.ERROR_INSUFFICIENT_BUFFER)
        {
            return false;
        }

        var packagePath = new StringBuilder((int)pathLength);
        return NativeMethods.GetPackagePathByFullName(packageFullName, ref pathLength, packagePath) == 0 && packagePath.ToString().StartsWith(WindowsDirectory, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Gets the class name of a window.
    /// </summary>
    /// <param name="window">The window handle.</param>
    /// <returns>The class name, or an empty string if it cannot be retrieved.</returns>
    private static string GetClassName(IntPtr window)
    {
        var className = new StringBuilder(256);
        return NativeMethods.GetClassName(window, className, className.Capacity) > 0 ? className.ToString() : string.Empty;
    }
}
