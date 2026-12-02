// Copyright (c) James La Novara-Gsell. All Rights Reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AutoCursorLock.App.Views;

using System;
using System.ComponentModel;
using System.Windows;
using AutoCursorLock.App.Extensions;
using AutoCursorLock.App.Models;
using AutoCursorLock.Sdk.Models;

/// <summary>
/// Interaction logic for AppLockSettingsWindow.xaml.
/// </summary>
public partial class AppLockSettingsWindow : Window
{
    private readonly UserSettings userSettings;

    /// <summary>
    /// Initializes a new instance of the <see cref="AppLockSettingsWindow"/> class.
    /// </summary>
    /// <param name="processListItem">The process to modify settings for.</param>
    /// <param name="userSettings">The user settings.</param>
    public AppLockSettingsWindow(ProcessListItem processListItem, UserSettings userSettings)
    {
        AppLockSettings = processListItem;
        this.userSettings = userSettings;
        InitializeComponent();

        this.mainGrid.DataContext = this;
        this.RestorePlacement(userSettings.AppLockSettingsWindowPlacement);
    }

    /// <summary>
    /// Gets the app lock settings.
    /// </summary>
    public ProcessListItem AppLockSettings { get; init; }

    /// <summary>
    /// Gets the app lock type options.
    /// </summary>
    public AppLockType[] AppLockTypeOptions { get; } = Enum.GetValues<AppLockType>();

    /// <summary>
    /// Saves the window position when it is closing.
    /// </summary>
    /// <param name="e">Event args.</param>
    protected override void OnClosing(CancelEventArgs e)
    {
        base.OnClosing(e);

        if (this.CapturePlacement() is { } placement)
        {
            this.userSettings.AppLockSettingsWindowPlacement = placement;
        }
    }
}
