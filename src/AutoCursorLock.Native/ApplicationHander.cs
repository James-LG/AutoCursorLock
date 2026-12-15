// Copyright (c) James La Novara-Gsell. All Rights Reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AutoCursorLock.Native;

using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Xml;
using System.Xml.Linq;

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
        var appUserModelId = GetAppUserModelId(frameWindow)?.Split('!', 2);

        if (appUserModelId is null || appUserModelId.Length != 2 || appUserModelId[0].Length == 0)
        {
            return frameProcessId;
        }

        return FindPackageProcessId(appUserModelId[0], appUserModelId[1]) ?? frameProcessId;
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
    /// Finds the running process of an app in a package.
    /// </summary>
    /// <param name="packageFamilyName">The package family name.</param>
    /// <param name="appId">The app's id within the package, from its app user model id.</param>
    /// <returns>The process id, or <see langword="null"/> if none is running.</returns>
    private static uint? FindPackageProcessId(string packageFamilyName, string appId)
    {
        var processes = Process.GetProcesses();

        try
        {
            var appExecutablePath = default(string?);
            uint? windowMatch = null;
            uint? firstMatch = null;

            foreach (var process in processes)
            {
                // Every process of a package shares its family name, including helpers such as
                // backgroundTaskHost and RuntimeBroker, so match the app's own executable first.
                var processId = (uint)process.Id;

                if (!string.Equals(GetPackageName(processId, NativeMethods.GetPackageFamilyName), packageFamilyName, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                appExecutablePath ??= GetAppExecutablePath(processId, appId);

                if (appExecutablePath is not null && string.Equals(GetProcessImagePath(processId), appExecutablePath, StringComparison.OrdinalIgnoreCase))
                {
                    return processId;
                }

                // A suspended app may have no window, so these are only fallbacks.
                if (windowMatch is null && process.MainWindowHandle != IntPtr.Zero)
                {
                    windowMatch = processId;
                }

                firstMatch ??= processId;
            }

            return windowMatch ?? firstMatch;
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
        return QueryProcess(processId, processHandle => GetNativeString((ref uint length, StringBuilder? buffer) => getPackageName(processHandle, ref length, buffer)));
    }

    /// <summary>
    /// Gets the full path of a process's executable.
    /// </summary>
    /// <param name="processId">The process id.</param>
    /// <returns>The path, or <see langword="null"/> if the process cannot be opened.</returns>
    private static string? GetProcessImagePath(uint processId)
    {
        return QueryProcess(processId, processHandle =>
        {
            var buffer = new StringBuilder(1024);
            var length = (uint)buffer.Capacity;
            return NativeMethods.QueryFullProcessImageName(processHandle, 0, buffer, ref length) ? buffer.ToString() : null;
        });
    }

    /// <summary>
    /// Gets the full path of the executable that an app in a package runs, as declared in the package's manifest.
    /// </summary>
    /// <param name="processId">The id of any process of the package.</param>
    /// <param name="appId">The app's id within the package.</param>
    /// <returns>The path, or <see langword="null"/> if it cannot be read.</returns>
    private static string? GetAppExecutablePath(uint processId, string appId)
    {
        var packageFullName = GetPackageName(processId, NativeMethods.GetPackageFullName);

        if (packageFullName is null)
        {
            return null;
        }

        var packagePath = GetNativeString((ref uint length, StringBuilder? buffer) => NativeMethods.GetPackagePathByFullName(packageFullName, ref length, buffer));

        if (packagePath is null)
        {
            return null;
        }

        try
        {
            // <Application Id="App" Executable="WinStore.App.exe"> in AppxManifest.xml; the path is relative to the package.
            var executable = XDocument.Load(Path.Combine(packagePath, "AppxManifest.xml"))
                .Descendants()
                .Where(element => element.Name.LocalName == "Application" && element.Attribute("Id")?.Value == appId)
                .Select(element => element.Attribute("Executable")?.Value)
                .FirstOrDefault();

            return executable is null ? null : Path.GetFullPath(Path.Combine(packagePath, executable));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or XmlException)
        {
            return null;
        }
    }

    /// <summary>
    /// Opens a process with limited access, runs a query on its handle and closes it.
    /// </summary>
    /// <param name="processId">The process id.</param>
    /// <param name="query">The query to run on the process handle.</param>
    /// <returns>The query's result, or <see langword="null"/> if the process cannot be opened.</returns>
    private static string? QueryProcess(uint processId, Func<IntPtr, string?> query)
    {
        // Limited access is enough for package and path queries and works on most processes without elevation.
        var processHandle = NativeMethods.OpenProcess(NativeMethods.PROCESS_QUERY_LIMITED_INFORMATION, false, processId);

        if (processHandle == IntPtr.Zero)
        {
            return null;
        }

        try
        {
            return query(processHandle);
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
