// Copyright (c) James La Novara-Gsell. All Rights Reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AutoCursorLock.App.Views;

using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using AutoCursorLock.App.Extensions;
using AutoCursorLock.App.Models;
using AutoCursorLock.App.Services;
using AutoCursorLock.Native;
using AutoCursorLock.Sdk.Models;
using Microsoft.Extensions.Logging;

/// <summary>
/// Interaction logic for MainWindow.xaml.
/// </summary>
public partial class MainWindow : Window, INotifyPropertyChanged
{
    /// <summary>
    /// How long after an app gains focus to check the cursor lock again, since many games clear it on focus.
    /// </summary>
    private const int FocusReapplyDelayMs = 250;

    private readonly WindowInteropHelper windowInteropHelper;
    private readonly SaveUserSettingsOperation saveUserSettingsOperation;
    private readonly ILogger<MainWindow> logger;

    private readonly ApplicationEventSource applicationEventSource;
    private readonly object activeProcessLock = new ();
    private readonly object cursorLockSync = new ();

    private readonly ToggleSoundPlayer toggleSoundPlayer;
    private readonly WindowPlacementTracker placementTracker;

    private bool globalLockEnabled = true;
    private bool applicationLockEnabled = false;
    private ProcessListItem? activeProcess;
    private Key selectedKey;

    /// <summary>
    /// Initializes a new instance of the <see cref="MainWindow"/> class.
    /// </summary>
    /// <param name="applicationEventSource">The application event source.</param>
    /// <param name="saveUserSettingsOperation">The save user settings operation.</param>
    /// <param name="userSettings">The user settings.</param>
    /// <param name="logger">The logger.</param>
    public MainWindow(
        ApplicationEventSource applicationEventSource,
        SaveUserSettingsOperation saveUserSettingsOperation,
        UserSettings userSettings,
        ILogger<MainWindow> logger)
    {
        this.applicationEventSource = applicationEventSource;
        this.saveUserSettingsOperation = saveUserSettingsOperation;
        this.logger = logger;
        this.toggleSoundPlayer = new ToggleSoundPlayer(logger);
        InitializeComponent();

        NotifyPropertyChanged(nameof(UserSettings));

        this.mainGrid.DataContext = this;

        UserSettings = userSettings;
        this.placementTracker = new WindowPlacementTracker(this, UserSettings.MainWindowPlacement, placement => UserSettings.MainWindowPlacement = placement);

        // create a window handle to start monitoring for hotkey presses and application focus changes
        this.windowInteropHelper = new WindowInteropHelper(this);
        this.windowInteropHelper.EnsureHandle();
    }

    /// <summary>
    /// Event for property changed.
    /// </summary>
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>
    /// Gets the list of processes.
    /// </summary>
    public ObservableCollection<ProcessListItem> Processes { get; } = new ObservableCollection<ProcessListItem>();

    /// <summary>
    /// Gets the user settings.
    /// </summary>
    public UserSettings UserSettings { get; }

    /// <summary>
    /// Gets the state to give the window when restoring it from minimized.
    /// </summary>
    public WindowState RestoreState => this.placementTracker.RestoreState;

    /// <summary>
    /// Gets or sets the selected key.
    /// </summary>
    public Key SelectedKey
    {
        get
        {
            return this.selectedKey;
        }

        set
        {
            this.selectedKey = value;
            NotifyPropertyChanged(nameof(SelectedKey));
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether global lock is enabled.
    /// </summary>
    public bool GlobalLockEnabled
    {
        get
        {
            return this.globalLockEnabled;
        }

        set
        {
            this.globalLockEnabled = value;
            NotifyPropertyChanged(nameof(GlobalLockEnabled));
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether application lock is enabled.
    /// </summary>
    public bool ApplicationLockEnabled
    {
        get
        {
            return this.applicationLockEnabled;
        }

        set
        {
            this.applicationLockEnabled = value;
            NotifyPropertyChanged(nameof(ApplicationLockEnabled));
        }
    }

    /// <summary>
    /// Gets or sets the currently in focus process, if it is an enabled process.
    /// </summary>
    /// <remarks>
    /// Does not keep track of the process if it is not a process enabled by the user.
    /// </remarks>
    public ProcessListItem? ActiveProcess
    {
        get
        {
            lock (this.activeProcessLock)
            {
                return this.activeProcess;
            }
        }

        set
        {
            lock (this.activeProcessLock)
            {
                this.activeProcess = value;
                ApplicationLockEnabled = value != null;
                NotifyPropertyChanged(nameof(ActiveProcess));
            }
        }
    }

    private IntPtr Hwnd => this.windowInteropHelper.Handle;

    private Timer? ReapplyTimer { get; set; }

    /// <summary>
    /// Gets or sets the border most recently requested for the cursor lock, or <see langword="null"/> if not locked by this app.
    /// </summary>
    private BorderDimensions? AppliedLockBorder { get; set; }

    /// <summary>
    /// Gets or sets the cursor clip Windows reported right after the lock was applied.
    /// May differ from <see cref="AppliedLockBorder"/> because Windows clamps the clip to the screen.
    /// </summary>
    private BorderDimensions? AppliedCursorClip { get; set; }

    /// <summary>
    /// Runs when the Window handle is available.
    /// </summary>
    /// <param name="e">Event args.</param>
    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        var source = (HwndSource)HwndSource.FromHwnd(this.windowInteropHelper.EnsureHandle());
        source.AddHook(WndProc);

        RegisterHotKey();

        var success = this.applicationEventSource.Register();
        this.logger.LogDebug("Register application hook: {Success}", success);

        if (!success)
        {
            var errorCode = Marshal.GetLastWin32Error();
            this.logger.LogError("Application hook error code {ErrorCode}", errorCode);
        }

        this.applicationEventSource.ApplicationChanged += OnApplicationChanged;

        this.applicationEventSource.Update();
    }

    /// <summary>
    /// Event for when the window is closed.
    /// </summary>
    /// <param name="e">Event args.</param>
    protected override async void OnClosed(EventArgs e)
    {
        base.OnClosed(e);
        if (UserSettings.HotKey != null)
        {
            KeyHandler.Unregister(UserSettings.HotKey, Hwnd);
        }

        lock (this.cursorLockSync)
        {
            // stop the reapply timer first so a pending tick cannot lock the cursor again
            ReapplyTimer?.Dispose();
            ReapplyTimer = null;
            ReleaseLock();
        }

        this.toggleSoundPlayer.Dispose();

        var userSettingsModel = UserSettings.ToModel();

        await this.saveUserSettingsOperation.InvokeAsync(userSettingsModel);
    }

    private void HandleHotkey()
    {
        this.logger.LogDebug("Hotkey pressed");

        GlobalLockEnabled = !GlobalLockEnabled;

        if (UserSettings.PlaySoundOnToggle)
        {
            this.toggleSoundPlayer.Play(GlobalLockEnabled);
        }

        this.applicationEventSource?.Update();
    }

    private void OnApplicationChanged(object? sender, ApplicationEventArgs e)
    {
        this.logger.LogDebug("Application changed: {ProcessName}", e.ProcessName);

        ActiveProcess = UserSettings.EnabledProcesses.FirstOrDefault(x => x.Name == e.ProcessName);

        lock (this.cursorLockSync)
        {
            // dispose previous timer
            ReapplyTimer?.Dispose();
            ReapplyTimer = null;

            // Many games clear the cursor clip shortly after they gain focus, so always
            // check the lock again after a short delay, then on every reapply interval if one is set.
            if (ActiveProcess is not null && GlobalLockEnabled)
            {
                var interval = ActiveProcess.ReapplyLockInterval;
                var dueTime = interval > 0 ? Math.Min(interval, FocusReapplyDelayMs) : FocusReapplyDelayMs;
                var period = interval > 0 ? interval : Timeout.Infinite;

                Timer? timer = null;
                timer = new Timer(_ => OnReapplyTimerTick(timer, e.Handle), null, Timeout.Infinite, Timeout.Infinite);
                ReapplyTimer = timer;
                timer.Change(dueTime, period);
            }

            AdjustLock(e.Handle, force: true);
        }
    }

    private void OnReapplyTimerTick(Timer? timer, IntPtr hwnd)
    {
        lock (this.cursorLockSync)
        {
            // ignore ticks from a timer that has since been replaced
            if (timer is null || !ReferenceEquals(timer, ReapplyTimer))
            {
                return;
            }

            AdjustLock(hwnd, force: false);
        }
    }

    /// <summary>
    /// Locks or unlocks the cursor based on the current state.
    /// </summary>
    /// <param name="hwnd">The handle of the focused window.</param>
    /// <param name="force">
    /// When <see langword="false"/> the cursor is only re-clipped if the lock is missing or the target area changed,
    /// since calling ClipCursor repeatedly makes the pointer stutter.
    /// </param>
    /// <remarks>Must be called while holding <see cref="cursorLockSync"/>.</remarks>
    private void AdjustLock(IntPtr hwnd, bool force)
    {
        var activeProcess = ActiveProcess;
        if (GlobalLockEnabled && activeProcess is not null)
        {
            BorderDimensions border;
            try
            {
                border = activeProcess.AppLockType switch
                {
                    AppLockType.Window => ApplicationHandler.GetApplicationBorders(hwnd),
                    AppLockType.Monitor => ApplicationHandler.GetMonitorBorders(hwnd),
                    _ => throw new NotImplementedException("Invalid AppLockType")
                };
            }
            catch (InvalidOperationException ex)
            {
                // The window may have closed between the focus change and a timer tick.
                // Release any existing lock so the cursor is not left clipped to a stale area.
                this.logger.LogDebug(ex, "Could not get the borders of {ProcessName}", activeProcess.Name);
                ReleaseLock();
                return;
            }

            if (activeProcess.Margin is not null)
            {
                border = border.ApplyMargin(activeProcess.Margin);
            }

            if (!force && border == AppliedLockBorder && MouseHandler.GetCursorClip() == AppliedCursorClip)
            {
                // already locked to the right area
                return;
            }

            this.logger.LogInformation("Locking cursor to {ProcessName} {AppLockType}", activeProcess.Name, activeProcess.AppLockType);

            if (!MouseHandler.LockCursorToBorder(border))
            {
                this.logger.LogError("Lock cursor error code {ErrorCode}", Marshal.GetLastWin32Error());
                AppliedLockBorder = null;
                AppliedCursorClip = null;
            }
            else
            {
                this.logger.LogDebug("Cursor locked");
                AppliedLockBorder = border;
                AppliedCursorClip = MouseHandler.GetCursorClip();
            }
        }
        else
        {
            ReleaseLock();
        }
    }

    /// <summary>
    /// Unlocks the cursor and forgets the applied lock.
    /// </summary>
    /// <remarks>Must be called while holding <see cref="cursorLockSync"/>.</remarks>
    private void ReleaseLock()
    {
        AppliedLockBorder = null;
        AppliedCursorClip = null;

        if (!MouseHandler.UnlockCursor())
        {
            this.logger.LogError("Unlock cursor error code {ErrorCode}", Marshal.GetLastWin32Error());
        }
        else
        {
            this.logger.LogDebug("Cursor unlocked");
        }
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == NativeMethods.WM_HOTKEY_MSG_ID)
        {
            HandleHotkey();
        }

        return IntPtr.Zero;
    }

    private void RegisterHotKey()
    {
        if (UserSettings.HotKey != null)
        {
            var success = KeyHandler.Register(UserSettings.HotKey, Hwnd);
            this.logger.LogDebug("Register hotkey hook: {Success}", success);

            if (!success)
            {
                var errorCode = Marshal.GetLastWin32Error();
                this.logger.LogError("Error registering hotkey: {ErrorCode}", errorCode);
            }
        }
    }

    private void RemoveButton_Click(object sender, RoutedEventArgs e)
    {
        var processItem = (ProcessListItem)this.enabledProcessList.SelectedItem;
        UserSettings.EnabledProcesses.Remove(processItem);
    }

    private void AddButton_Click(object sender, RoutedEventArgs e)
    {
        var processItem = (ProcessListItem)this.processList.SelectedItem;

        if (processItem != null)
        {
            UserSettings.EnabledProcesses.Add(processItem);
        }
    }

    private void RefreshButton_Click(object sender, RoutedEventArgs e)
    {
        Processes.Clear();
        var processes = Process.GetProcesses();
        foreach (var p in processes)
        {
            try
            {
                if (p.MainWindowHandle != IntPtr.Zero && p.MainModule?.FileName != null)
                {
                    var process = ProcessListItemExtensions.FromAppLockSettings(AppLockSettingsModel.FromNameAndPath(p.ProcessName, p.MainModule.FileName));
                    Processes.Add(process);
                }
            }
            catch (Exception ex)
            {
                this.logger.LogWarning(ex, "Failed to get module info for process: {ProcessName}", p.ProcessName);

                try
                {
                    var process = ProcessListItemExtensions.FromAppLockSettings(AppLockSettingsModel.FromNameAndPath(p.ProcessName, path: null));
                    Processes.Add(process);
                }
                catch (Exception ex2)
                {
                    this.logger.LogError(ex2, "Failed to create process list item for process: {ProcessName}", p.ProcessName);
                }
            }
        }
    }

    private void AboutItem_Click(object sender, RoutedEventArgs e)
    {
        var about = new AboutWindow();
        about.ShowDialog();
    }

    private void BtnRegisterHotKey_Click(object sender, RoutedEventArgs e)
    {
        if (this.selectedKey != Key.None)
        {
            var modifierKeys = new ModifierKey[2];
            if (this.cmbModifierKey.SelectedValue != null)
            {
                modifierKeys[0] = (ModifierKey)this.cmbModifierKey.SelectedValue;
            }

            if (this.cmbModifier2Key.SelectedValue != null)
            {
                modifierKeys[1] = (ModifierKey)this.cmbModifier2Key.SelectedValue;
            }

            UserSettings.HotKey = new HotKey(0, modifierKeys, this.selectedKey.ToVirtualKey());

            RegisterHotKey();
        }
    }

    private void BtnSetKey_Click(object sender, RoutedEventArgs e)
    {
        var keyDialog = new SelectKeyDialog();
        keyDialog.ShowDialog();

        SelectedKey = keyDialog.SelectedKey;
    }

    private void NotifyPropertyChanged(string propertyName)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    private void AppLockSettingsButton_Click(object sender, RoutedEventArgs e)
    {
        var button = (Button)sender;
        var processItem = (ProcessListItem)button.DataContext;

        var appLockSettingsWindow = new AppLockSettingsWindow(processItem, UserSettings.AppLockSettingsWindowPlacement);
        appLockSettingsWindow.ShowDialog();

        UserSettings.AppLockSettingsWindowPlacement = appLockSettingsWindow.Placement;
    }

    private void SettingsItem_Click(object sender, RoutedEventArgs e)
    {
        var settingsWindow = new GeneralSettingsWindow(UserSettings);
        settingsWindow.ShowDialog();
    }
}
