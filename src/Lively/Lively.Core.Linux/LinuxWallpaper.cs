using Lively.Core.Contracts;
using Lively.Models;
using Lively.Models.Enums;
using Lively.Models.Message;
using System;
using System.Diagnostics;
using System.Threading.Tasks;

namespace Lively.Core.Linux
{
    public class LinuxWallpaper : IWallpaper
    {
        private readonly Process wallpaperProcess;
        private PlaybackState playbackState = PlaybackState.Stopped;

        public Guid Id { get; }
        public LibraryModel Wallpaper { get; }
        public DisplayMonitor Display { get; }
        public WallpaperType Type { get; }
        public bool IsLoaded { get; private set; }

        public PlaybackState PlaybackState
        {
            get => playbackState;
            private set
            {
                if (playbackState != value)
                {
                    playbackState = value;
                    PlaybackStateChanged?.Invoke(this, EventArgs.Empty);
                }
            }
        }

        public event EventHandler PlaybackStateChanged;
        public event EventHandler WallpaperLoaded;
        public event EventHandler<Exception> WallpaperLoadFailed;

        public LinuxWallpaper(LibraryModel wallpaper, DisplayMonitor display, Process process)
        {
            Id = Guid.NewGuid();
            Wallpaper = wallpaper;
            Display = display;
            Type = wallpaper.LivelyInfo.Type;
            wallpaperProcess = process;
            
            process.Exited += (s, e) =>
            {
                if (!process.HasExited || process.ExitCode != 0)
                {
                    WallpaperLoadFailed?.Invoke(this, new Exception("Wallpaper process exited unexpectedly"));
                }
                PlaybackState = PlaybackState.Stopped;
            };
            
            IsLoaded = true;
            PlaybackState = PlaybackState.Playing;
            WallpaperLoaded?.Invoke(this, EventArgs.Empty);
        }

        public Task PlayAsync()
        {
            if (playbackState == PlaybackState.Paused && wallpaperProcess != null && !wallpaperProcess.HasExited)
            {
                ExecuteCommand("kill", $"-CONT {wallpaperProcess.Id}");
                PlaybackState = PlaybackState.Playing;
            }
            return Task.CompletedTask;
        }

        public Task PauseAsync()
        {
            if (playbackState == PlaybackState.Playing && wallpaperProcess != null && !wallpaperProcess.HasExited)
            {
                ExecuteCommand("kill", $"-STOP {wallpaperProcess.Id}");
                PlaybackState = PlaybackState.Paused;
            }
            return Task.CompletedTask;
        }

        public Task StopAsync()
        {
            if (wallpaperProcess != null && !wallpaperProcess.HasExited)
            {
                wallpaperProcess.Kill();
            }
            PlaybackState = PlaybackState.Stopped;
            return Task.CompletedTask;
        }

        public Task SetVolumeAsync(int volume)
        {
            // Set volume using pactl or amixer
            if (wallpaperProcess != null && !wallpaperProcess.HasExited)
            {
                ExecuteCommand("pactl", $"set-sink-input-volume {wallpaperProcess.Id} {volume}%");
            }
            return Task.CompletedTask;
        }

        public Task SendMessageAsync(IpcMessage msg)
        {
            // TODO: Implement IPC for Linux wallpapers
            return Task.CompletedTask;
        }

        public Task<string> ScreenshotAsync(string filePath)
        {
            // Use scrot to take screenshot
            ExecuteCommand("scrot", $"-a {Display.X},{Display.Y},{Display.Width},{Display.Height} {filePath}");
            return Task.FromResult(filePath);
        }

        private void ExecuteCommand(string command, string arguments = null)
        {
            try
            {
                var process = new Process
                {
                    StartInfo = new ProcessStartInfo
                    {
                        FileName = command,
                        Arguments = arguments,
                        UseShellExecute = false,
                        CreateNoWindow = true
                    }
                };
                process.Start();
                process.WaitForExit();
            }
            catch {}
        }

        public void Dispose()
        {
            StopAsync().Wait();
            wallpaperProcess?.Dispose();
        }
    }
}
