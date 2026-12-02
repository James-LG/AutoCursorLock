// Copyright (c) James La Novara-Gsell. All Rights Reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AutoCursorLock.App.Views;

using System;
using System.Windows;
using AutoCursorLock.App.Extensions;
using AutoCursorLock.App.Models;
using AutoCursorLock.Sdk.Models;

/// <summary>
/// Interaction logic for AppLockSettingsWindow.xaml.
/// </summary>
public partial class AppLockSettingsWindow : Window
{
    /// <summary>
    /// Initializes a new instance of the <see cref="AppLockSettingsWindow"/> class.
    /// </summary>
    /// <param name="processListItem">The process to modify settings for.</param>
    /// <param name="placement">The saved position and size of this window, if any.</param>
    public AppLockSettingsWindow(ProcessListItem processListItem, WindowPlacementModel? placement)
    {
        AppLockSettings = processListItem;
        Placement = placement;
        InitializeComponent();

        this.mainGrid.DataContext = this;
        _ = new WindowPlacementTracker(this, placement, p => Placement = p);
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
    /// Gets the position and size of this window, updated when it closes.
    /// </summary>
    public WindowPlacementModel? Placement { get; private set; }
}
