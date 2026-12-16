// Copyright (c) James La Novara-Gsell. All Rights Reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AutoCursorLock.App.Views;

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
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
    private readonly WindowInteropHelper windowInteropHelper;
    private readonly SaveUserSettingsOperation saveUserSettingsOperation;
    private readonly ILogger<MainWindow> logger;

    private readonly ApplicationEventSource applicationEventSource;
    private readonly CursorLockController cursorLockController;
    private readonly object activeProcessLock = new ();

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
    /// <param name="cursorLockController">Locks the cursor to the focused app.</param>
    /// <param name="saveUserSettingsOperation">The save user settings operation.</param>
    /// <param name="userSettings">The user settings.</param>
    /// <param name="logger">The logger.</param>
    public MainWindow(
        ApplicationEventSource applicationEventSource,
        CursorLockController cursorLockController,
        SaveUserSettingsOperation saveUserSettingsOperation,
        UserSettings userSettings,
        ILogger<MainWindow> logger)
    {
        this.applicationEventSource = applicationEventSource;
        this.cursorLockController = cursorLockController;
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

        this.cursorLockController.Release();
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

        var activeProcess = UserSettings.EnabledProcesses.FirstOrDefault(x => x.Name == e.ProcessName);
        ActiveProcess = activeProcess;

        var target = GlobalLockEnabled && activeProcess is not null
            ? new CursorLockTarget(activeProcess.Name, activeProcess.AppLockType, activeProcess.Margin, activeProcess.ReapplyLockInterval)
            : null;

        this.cursorLockController.Apply(e.Handle, target);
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

    private void BrowseButton_Click(object sender, RoutedEventArgs e)
    {
        // Some games never appear in the process list, for example when anti-cheat hides their window,
        // so let the user pick the executable directly; locking only needs its process name.
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Title = "Choose a game's executable",
            Filter = "Programs (*.exe)|*.exe",
            CheckFileExists = true,
        };

        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        var processItem = ProcessListItemExtensions.FromPath(dialog.FileName);

        if (UserSettings.EnabledProcesses.Any(x => string.Equals(x.Name, processItem.Name, StringComparison.OrdinalIgnoreCase)))
        {
            this.logger.LogInformation("{ProcessName} is already in the list", processItem.Name);
            return;
        }

        UserSettings.EnabledProcesses.Add(processItem);
    }

    private void RefreshButton_Click(object sender, RoutedEventArgs e)
    {
        Processes.Clear();

        var listedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var framedAppProcessIds = ApplicationHandler.GetFramedAppProcessIds();

        Process[] processes;

        try
        {
            processes = Process.GetProcesses();
        }
        catch (Exception ex)
        {
            this.logger.LogError(ex, "Failed to get the running processes");
            return;
        }

        foreach (var p in processes)
        {
            string processName;

            try
            {
                processName = p.ProcessName;

                var processId = (uint)p.Id;

                if (listedNames.Contains(processName) || !(framedAppProcessIds.Contains(processId) || ApplicationHandler.IsUserApp(processId, p.MainWindowHandle != IntPtr.Zero)))
                {
                    continue;
                }
            }
            catch (InvalidOperationException)
            {
                // the process exited while listing
                continue;
            }

            listedNames.Add(processName);

            try
            {
                if (p.MainModule?.FileName != null)
                {
                    var process = ProcessListItemExtensions.FromAppLockSettings(AppLockSettingsModel.FromNameAndPath(processName, p.MainModule.FileName));
                    Processes.Add(process);
                }
            }
            catch (Exception ex)
            {
                this.logger.LogWarning(ex, "Failed to get module info for process: {ProcessName}", processName);

                try
                {
                    var process = ProcessListItemExtensions.FromAppLockSettings(AppLockSettingsModel.FromNameAndPath(processName, path: null));
                    Processes.Add(process);
                }
                catch (Exception ex2)
                {
                    this.logger.LogError(ex2, "Failed to create process list item for process: {ProcessName}", processName);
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
