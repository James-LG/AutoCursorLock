// Copyright (c) James La Novara-Gsell. All Rights Reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AutoCursorLock
{
    using System;
    using System.Diagnostics;
    using System.Drawing;
    using System.Reflection;
    using System.Windows;
    using System.Windows.Forms;
    using System.Windows.Interop;
    using AutoCursorLock.App.Models;
    using AutoCursorLock.Native;

    /// <summary>
    /// Class implementing support for "minimize to tray" functionality.
    /// </summary>
    public class MinimizeToTray
    {
        private const int SwShowMaximized = 3;
        private const int SwRestore = 9;
        private readonly Window window;
        private readonly UserSettings userSettings;
        private readonly Func<WindowState> getRestoreState;
        private NotifyIcon? notifyIcon;
        private bool balloonShown;

        /// <summary>
        /// Initializes a new instance of the <see cref="MinimizeToTray"/> class.
        /// </summary>
        /// <param name="window">Window instance to attach to.</param>
        /// <param name="userSettings">The user's preferences.</param>
        /// <param name="getRestoreState">Gets the state to restore the window to, so a maximized window stays maximized.</param>
        public MinimizeToTray(Window window, UserSettings userSettings, Func<WindowState> getRestoreState)
        {
            Debug.Assert(window != null, "window parameter is null.");
            Debug.Assert(userSettings != null, "userSettings parameter is null.");
            this.window = window;
            this.userSettings = userSettings;
            this.getRestoreState = getRestoreState;
        }

        /// <summary>
        /// Starts watching for window state changes.
        /// </summary>
        public void StartWatching()
        {
            this.window.StateChanged += new EventHandler(HandleStateChanged);
        }

        /// <summary>
        /// Updates the notification area icon state.
        /// </summary>
        /// <param name="showBalloon">Whether to show the notification area balloon.</param>
        public void UpdateTrayState(bool showBalloon = true)
        {
            var minimizedToTray = this.userSettings.MinimizeToTray && this.window.WindowState == WindowState.Minimized;

            if (!minimizedToTray && this.notifyIcon == null)
            {
                this.window.ShowInTaskbar = true;
                return;
            }

            if (this.notifyIcon == null)
            {
                var icon = Assembly.GetEntryAssembly()?.Location;

                // Initialize NotifyIcon instance "on demand"
                this.notifyIcon = new NotifyIcon();

                if (icon != null)
                {
                    this.notifyIcon.Icon = Icon.ExtractAssociatedIcon(icon);
                }

                this.notifyIcon.MouseClick += new MouseEventHandler(HandleNotifyIconOrBalloonClicked);
                this.notifyIcon.BalloonTipClicked += new EventHandler(HandleNotifyIconOrBalloonClicked);
            }

            // Update copy of Window Title in case it has changed
            this.notifyIcon.Text = this.window.Title;

            // Show/hide Window and NotifyIcon
            this.window.ShowInTaskbar = !minimizedToTray;
            this.notifyIcon.Visible = minimizedToTray;

            if (minimizedToTray && this.window.IsVisible)
            {
                this.window.Hide();
            }
            else if (!minimizedToTray && this.window.IsLoaded && !this.window.IsVisible)
            {
                this.window.Show();
            }

            if (showBalloon && minimizedToTray && !this.balloonShown)
            {
                // If this is the first time minimizing to the tray, show the user what happened
                this.notifyIcon.ShowBalloonTip(1000, this.window.Title, "Minimized to tray...", ToolTipIcon.None);
                this.balloonShown = true;
            }
        }

        /// <summary>
        /// Handles the Window's StateChanged event.
        /// </summary>
        /// <param name="sender">Event source.</param>
        /// <param name="e">Event arguments.</param>
        private void HandleStateChanged(object? sender, EventArgs e)
        {
            UpdateTrayState(showBalloon: true);
        }

        /// <summary>
        /// Handles a click on the notify icon or its balloon.
        /// </summary>
        /// <param name="sender">Event source.</param>
        /// <param name="e">Event arguments.</param>
        private void HandleNotifyIconOrBalloonClicked(object? sender, EventArgs e)
        {
            // Restore the Window to how it was before it was minimized
            var restoreState = this.getRestoreState();
            this.window.WindowState = restoreState;

            // If the program was started with the --minimize argument, the Window has not been shown yet.
            // Show the program and update the tray state one time since the StateChanged event does not fire on show.
            // This also restores a Window hidden in the notification area.
            if (!this.window.IsVisible)
            {
                this.window.Show();
            }

            UpdateTrayState(showBalloon: false);

            // ShowInTaskbar changes recreate the HWND; use the new handle and activate synchronously while the tray click still grants foreground rights.
            var handle = new WindowInteropHelper(this.window).EnsureHandle();

            // SW_RESTORE would un-maximize a maximized window.
            NativeMethods.ShowWindow(handle, restoreState == WindowState.Maximized ? SwShowMaximized : SwRestore);
            NativeMethods.SetForegroundWindow(handle);
            this.window.Activate();
        }
    }
}
