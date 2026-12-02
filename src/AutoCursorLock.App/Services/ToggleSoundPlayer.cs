// Copyright (c) James La Novara-Gsell. All Rights Reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AutoCursorLock.App.Services;

using System;
using System.IO;
using System.Media;
using Microsoft.Extensions.Logging;

/// <summary>
/// Plays a different sound when the cursor lock is turned on and when it is turned off.
/// </summary>
public sealed class ToggleSoundPlayer : IDisposable
{
    private static readonly string MediaFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Media");

    private readonly ILogger logger;

    // Rising and falling tones. Most system sounds map to the same file in the default Windows scheme, so they cannot tell the two states apart.
    private readonly SoundPlayer enabledSound = new (Path.Combine(MediaFolder, "Windows Hardware Insert.wav"));
    private readonly SoundPlayer disabledSound = new (Path.Combine(MediaFolder, "Windows Hardware Remove.wav"));

    /// <summary>
    /// Initializes a new instance of the <see cref="ToggleSoundPlayer"/> class.
    /// </summary>
    /// <param name="logger">The logger.</param>
    public ToggleSoundPlayer(ILogger logger)
    {
        this.logger = logger;
    }

    /// <summary>
    /// Plays the sound for the new lock state.
    /// </summary>
    /// <param name="enabled">Whether the lock was turned on.</param>
    public void Play(bool enabled)
    {
        var player = enabled ? this.enabledSound : this.disabledSound;

        try
        {
            // Play is asynchronous; it only reads the wave header on this thread.
            player.Play();
        }
        catch (Exception ex) when (ex is IOException or InvalidOperationException or UnauthorizedAccessException)
        {
            this.logger.LogWarning(ex, "Failed to play toggle sound {SoundLocation}, falling back to a system sound", player.SoundLocation);

            // Asterisk and Hand use different files in the default Windows scheme.
            (enabled ? SystemSounds.Asterisk : SystemSounds.Hand).Play();
        }
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        this.enabledSound.Dispose();
        this.disabledSound.Dispose();
    }
}
