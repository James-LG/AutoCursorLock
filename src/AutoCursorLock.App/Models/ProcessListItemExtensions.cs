// Copyright (c) James La Novara-Gsell. All Rights Reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AutoCursorLock.App.Models;

using AutoCursorLock.Sdk.Models;
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using System.Xml;
using System.Xml.Linq;

/// <summary>
/// Extensions for <see cref="ProcessListItem"/>.
/// </summary>
internal static class ProcessListItemExtensions
{
    /// <summary>
    /// Creates a <see cref="ProcessListItem"/> from a path.
    /// </summary>
    /// <param name="path">The process' path.</param>
    /// <returns>The process list item.</returns>
    /// <exception cref="AutoCursorLockException">If the process could not be found.</exception>
    public static ProcessListItem FromPath(string path)
    {
        var process = Process.GetProcessesByName(Path.GetFileNameWithoutExtension(path))
            .FirstOrDefault()
            ?? throw new AutoCursorLockException($"Could not find process for path: {path}");

        return FromAppLockSettings(new AppLockSettingsModel(process.ProcessName, path, AppLockType.Window, Margin: default, ReapplyLockInterval: default));
    }

    /// <summary>
    /// Creates a <see cref="ProcessListItem"/> from a name and path.
    /// </summary>
    /// <param name="appLockSettings">The app lock settings.</param>
    /// <returns>The process list item.</returns>
    public static ProcessListItem FromAppLockSettings(AppLockSettingsModel appLockSettings)
    {
        var bitmapIcon = default(BitmapSource?);

        if (appLockSettings.Path is not null && GetPackageLogoPath(appLockSettings.Path) is { } logoPath && LoadImage(logoPath) is { } logo)
        {
            bitmapIcon = logo;
        }
        else if (appLockSettings.Path is not null && File.Exists(appLockSettings.Path))
        {
            using var icon = System.Drawing.Icon.ExtractAssociatedIcon(appLockSettings.Path);
            bitmapIcon = icon is null ? null : Imaging.CreateBitmapSourceFromHIcon(icon.Handle, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
        }
        else
        {
            bitmapIcon = new BitmapImage(new Uri("pack://application:,,,/media/question-mark.png", UriKind.Absolute));
        }

        return new ProcessListItem(appLockSettings.Name, appLockSettings.Path, appLockSettings.Type, appLockSettings.Margin, appLockSettings.ReapplyLockInterval, bitmapIcon);
    }

    /// <summary>
    /// Converts a <see cref="ProcessListItem"/> to a <see cref="AppLockSettingsModel"/>.
    /// </summary>
    /// <param name="processListItem">The process list item.</param>
    /// <returns>The model.</returns>
    public static AppLockSettingsModel ToModel(this ProcessListItem processListItem)
    {
        return new AppLockSettingsModel(
            processListItem.Name,
            processListItem.Path,
            processListItem.AppLockType,
            processListItem.Margin,
            processListItem.ReapplyLockInterval
        );
    }

    /// <summary>
    /// Converts a <see cref="AppLockSettingsModel"/> to a <see cref="ProcessListItem"/>.
    /// </summary>
    /// <param name="appLockSettingsModel">The model.</param>
    /// <returns>The process list item.</returns>
    public static ProcessListItem ToViewModel(AppLockSettingsModel appLockSettingsModel)
    {
        return FromAppLockSettings(appLockSettingsModel);
    }

    /// <summary>
    /// Gets the logo of the app package an executable belongs to, since packaged executables often have no icon.
    /// </summary>
    /// <param name="executablePath">The executable's path.</param>
    /// <returns>The logo's path, or <see langword="null"/> if the executable is not packaged or has no logo.</returns>
    private static string? GetPackageLogoPath(string executablePath)
    {
        try
        {
            for (var directory = Path.GetDirectoryName(executablePath); directory is not null; directory = Path.GetDirectoryName(directory))
            {
                var manifestPath = Path.Combine(directory, "AppxManifest.xml");

                if (!File.Exists(manifestPath))
                {
                    continue;
                }

                var logo = XDocument.Load(manifestPath).Descendants().Select(element => element.Attribute("Square44x44Logo")?.Value).FirstOrDefault(value => value is not null);

                if (logo is null)
                {
                    return null;
                }

                // Packages ship scaled variants such as "Square44x44Logo.scale-200.png" instead of the named file; take the largest.
                return new DirectoryInfo(Path.Combine(directory, Path.GetDirectoryName(logo) ?? string.Empty)).EnumerateFiles($"{Path.GetFileNameWithoutExtension(logo)}*{Path.GetExtension(logo)}").MaxBy(file => file.Length)?.FullName;
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or XmlException)
        {
            // fall back to the executable's icon
        }

        return null;
    }

    /// <summary>
    /// Loads an image fully into memory, so the file is not kept open and can be deleted, such as on uninstall.
    /// </summary>
    /// <param name="path">The image's path.</param>
    /// <returns>The frozen image, or <see langword="null"/> if it is missing or broken.</returns>
    private static BitmapImage? LoadImage(string path)
    {
        try
        {
            var image = new BitmapImage();

            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.UriSource = new Uri(path);
            image.EndInit();
            image.Freeze();

            return image;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException or FileFormatException)
        {
            // fall back to the executable's icon or the default image
            return null;
        }
    }
}
