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
    /// A Win32 package function that takes a process handle and fills a string buffer.
    /// </summary>
    /// <param name="processHandle">The process handle.</param>
    /// <param name="length">The buffer length in characters, updated with the required length.</param>
    /// <param name="buffer">The buffer, or <see langword="null"/> to query the length.</param>
    /// <returns>A Win32 error code.</returns>
    private delegate int PackageStringGetter(IntPtr processHandle, ref uint length, StringBuilder? buffer);

    /// <summary>
    /// A Win32 function that fills a string buffer, called once for the length and once for the value.
    /// </summary>
    /// <param name="length">The buffer length in characters, updated with the required length.</param>
    /// <param name="buffer">The buffer, or <see langword="null"/> to query the length.</param>
    /// <returns>A Win32 error code.</returns>
    private delegate int NativeStringGetter(ref uint length, StringBuilder? buffer);

    /// <summary>
    /// Gets the process that owns a window's content, resolving UWP frame windows to the hosted app.
    /// </summary>
    /// <param name="window">The window handle.</param>
    /// <param name="processId">The id of the process that owns the window.</param>
    /// <returns>The process; the caller must dispose it.</returns>
    /// <exception cref="ArgumentException">If the process is not running.</exception>
    public static Process GetContentProcess(IntPtr window, uint processId)
    {
        // UWP apps are focused through a frame owned by ApplicationFrameHost or explorer, not the app itself.
        if (GetClassName(window) == FrameWindowClassName)
        {
            processId = GetHostedProcessId(window, processId);
        }

        return Process.GetProcessById((int)processId);
    }

    /// <summary>
    /// Gets whether a process is a user app: it has a main window and is not built into Windows.
    /// </summary>
    /// <param name="processId">The process id.</param>
    /// <param name="hasMainWindow">Whether the process has a main window.</param>
    /// <returns>Whether the process is a user app.</returns>
    public static bool IsUserApp(uint processId, bool hasMainWindow)
    {
        if (!hasMainWindow)
        {
            return false;
        }

        var packageFullName = GetPackageName(processId, NativeMethods.GetPackageFullName);
        return packageFullName is null || !IsWindowsPackage(packageFullName);
    }

    /// <summary>
    /// Gets the ids of the Store app processes shown in visible UWP frame windows.
    /// </summary>
    /// <returns>The process ids.</returns>
    public static HashSet<uint> GetFramedAppProcessIds()
    {
        var processIds = new HashSet<uint>();

        // Store apps often have no main window of their own; only their frame is a visible top-level window.
        // Requiring one skips packaged background processes such as WidgetBoard, crashpad_handler or SpotifyLauncher.
        bool AddFramedApp(IntPtr window, IntPtr lParam)
        {
            if (NativeMethods.IsWindowVisible(window) && GetClassName(window) == FrameWindowClassName)
            {
                _ = NativeMethods.GetWindowThreadProcessId(window, out var frameProcessId);
                var hostedProcessId = GetHostedProcessId(window, frameProcessId);

                if (hostedProcessId != frameProcessId)
                {
                    processIds.Add(hostedProcessId);
                }
            }

            return true;
        }

        NativeMethods.EnumWindows(AddFramedApp, IntPtr.Zero);
        return processIds;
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
        // Usually the app's content window is a child of its frame.
        var coreWindowProcessId = GetCoreWindowProcessId(frameWindow);

        if (coreWindowProcessId is not 0)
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
    /// Finds the running process of a package, preferring one with a main window.
    /// </summary>
    /// <param name="packageFamilyName">The package family name.</param>
    /// <returns>The process id, or <see langword="null"/> if none is running.</returns>
    private static uint? FindPackageProcessId(string packageFamilyName)
    {
        var processes = Process.GetProcesses();

        try
        {
            uint? firstMatch = null;

            foreach (var process in processes)
            {
                // Every process of a package shares its family name, so prefer the one with a window
                // (e.g. Spotify over SpotifyLauncher); a UWP game hosted in a frame may have none at all.
                var processId = (uint)process.Id;

                if (!string.Equals(GetPackageName(processId, NativeMethods.GetPackageFamilyName), packageFamilyName, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (process.MainWindowHandle != IntPtr.Zero)
                {
                    return processId;
                }

                firstMatch ??= processId;
            }

            return firstMatch;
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
        // The taskbar reads the same property to group a window under its app.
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
    private static string? GetPackageName(uint processId, PackageStringGetter getPackageName)
    {
        // Limited access is enough for package queries and works on most processes without elevation.
        var processHandle = NativeMethods.OpenProcess(NativeMethods.PROCESS_QUERY_LIMITED_INFORMATION, false, processId);

        if (processHandle == IntPtr.Zero)
        {
            return null;
        }

        try
        {
            return GetNativeString((ref uint length, StringBuilder? buffer) => getPackageName(processHandle, ref length, buffer));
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
        // Built-in packages such as TextInputHost live in C:\Windows\SystemApps; Store apps live in WindowsApps.
        var packagePath = GetNativeString((ref uint length, StringBuilder? buffer) => NativeMethods.GetPackagePathByFullName(packageFullName, ref length, buffer));
        return packagePath?.StartsWith(WindowsDirectory, StringComparison.OrdinalIgnoreCase) ?? false;
    }

    /// <summary>
    /// Calls a Win32 string function twice: first for the required length, then to fill the buffer.
    /// </summary>
    /// <param name="getString">The Win32 string function.</param>
    /// <returns>The string, or <see langword="null"/> if the call fails.</returns>
    private static string? GetNativeString(NativeStringGetter getString)
    {
        uint length = 0;

        if (getString(ref length, null) != NativeMethods.ERROR_INSUFFICIENT_BUFFER)
        {
            return null;
        }

        var buffer = new StringBuilder((int)length);
        return getString(ref length, buffer) == 0 ? buffer.ToString() : null;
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
