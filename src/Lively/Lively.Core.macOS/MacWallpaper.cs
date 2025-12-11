using Lively.Core.Contracts;
using Lively.Models;
using Lively.Models.Enums;
using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;

namespace Lively.Core.macOS
{
    public class MacWallpaper : IWallpaper
    {
        private readonly LibraryModel wallpaper;
        private readonly DisplayMonitor display;
        private Process wallpaperProcess;
        private string controlSocketPath;
        private bool isPlaying = true;
        private float volume = 0f;

        public event EventHandler WallpaperDisposed;
        public event EventHandler WallpaperUpdated;

        public WallpaperType Type => wallpaper.LivelyInfo.Type;
        public LibraryModel Wallpaper => wallpaper;
        public DisplayMonitor Display => display;
        public bool IsRunning => wallpaperProcess != null && !wallpaperProcess.HasExited;
        public bool IsPlaying => isPlaying;
        public string Name => wallpaper.Title;
        public float Volume
        {
            get => volume;
            set
            {
                volume = Math.Clamp(value, 0f, 1f);
                SetVolume();
            }
        }

        public MacWallpaper(LibraryModel wallpaper, DisplayMonitor display)
        {
            this.wallpaper = wallpaper;
            this.display = display;
            controlSocketPath = $"/tmp/lively_mpv_{display.Id}";
        }

        public async Task<bool> StartAsync()
        {
            try
            {
                if (IsRunning)
                {
                    return true;
                }

                var filePath = wallpaper.FilePath;
                if (!Path.IsPathRooted(filePath) && !filePath.StartsWith("http"))
                {
                    filePath = Path.Combine(Path.GetDirectoryName(wallpaper.LivelyInfoFolderPath), filePath);
                }

                var startInfo = new ProcessStartInfo
                {
                    UseShellExecute = false,
                    CreateNoWindow = true
                };

                switch (Type)
                {
                    case WallpaperType.video:
                    case WallpaperType.gif:
                        startInfo.FileName = "mpv";
                        startInfo.Arguments = $"--no-osc --no-osd-bar --loop-file=inf --no-border --geometry={display.Width}x{display.Height}+{display.X}+{display.Y} --input-ipc-server={controlSocketPath} --wid={GetRootWindowId(display)} \"{filePath}\"";
                        break;
                    case WallpaperType.web:
                        startInfo.FileName = "electron";
                        startInfo.Arguments = $"--kiosk --width={display.Width} --height={display.Height} --x={display.X} --y={display.Y} --frame=0 --transparent \"{filePath}\"";
                        break;
                }

                wallpaperProcess = Process.Start(startInfo);
                isPlaying = true;
                return true;
            }
            catch (Exception ex)
            {
                return false;
            }
        }

        public void Pause()
        {
            if (Type == WallpaperType.video || Type == WallpaperType.gif)
            {
                ExecuteMpvCommand("cycle pause");
                isPlaying = false;
            }
        }

        public void Play()
        {
            if (Type == WallpaperType.video || Type == WallpaperType.gif)
            {
                ExecuteMpvCommand("cycle pause");
                isPlaying = true;
            }
        }

        public void Stop()
        {
            try
            {
                if (wallpaperProcess != null && !wallpaperProcess.HasExited)
                {
                    wallpaperProcess.Kill();
                }
            }
            catch {}
        }

        public void TogglePlayPause()
        {
            if (isPlaying)
            {
                Pause();
            }
            else
            {
                Play();
            }
        }

        public Task<byte[]> GetScreenshotAsync()
        {
            return Task.Run(() =>
            {
                var screenshotPath = $"/tmp/lively_screenshot_{display.Id}.png";
                ExecuteCommand("screencapture", $"-R{display.X},{display.Y},{display.Width},{display.Height} {screenshotPath}");

                if (File.Exists(screenshotPath))
                {
                    var bytes = File.ReadAllBytes(screenshotPath);
                    File.Delete(screenshotPath);
                    return bytes;
                }

                return Array.Empty<byte>();
            });
        }

        public void SetPosition(double position)
        {
            if (Type == WallpaperType.video || Type == WallpaperType.gif)
            {
                ExecuteMpvCommand($"seek {position} absolute");
            }
        }

        public void SetSpeed(double speed)
        {
            if (Type == WallpaperType.video || Type == WallpaperType.gif)
            {
                ExecuteMpvCommand($"set speed {speed}");
            }
        }

        public void UpdateWallpaper(LibraryModel newWallpaper)
        {
            Stop();
            wallpaper = newWallpaper;
            StartAsync().Wait();
            WallpaperUpdated?.Invoke(this, EventArgs.Empty);
        }

        private void SetVolume()
        {
            if (Type == WallpaperType.video || Type == WallpaperType.gif)
            {
                ExecuteMpvCommand($"set volume {volume * 100}");
            }
        }

        private string GetRootWindowId(DisplayMonitor display)
        {
            var result = ExecuteCommand("osascript", "-e 'tell application \"System Events\" to get id of every window of application process \"Finder\"'").StandardOutput.ReadToEnd();
            return result.Trim().Split('\n').FirstOrDefault() ?? "0x01000001";
        }

        private Process ExecuteCommand(string fileName, string arguments)
        {
            var processStartInfo = new ProcessStartInfo
            {
                FileName = fileName,
                Arguments = arguments,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };

            var process = new Process { StartInfo = processStartInfo };
            process.Start();
            return process;
        }

        private void ExecuteMpvCommand(string command)
        {
            try
            {
                ExecuteCommand("echo", $"'{command}' | socat - {controlSocketPath}");
            }
            catch {}
        }

        public void Dispose()
        {
            Stop();
            WallpaperDisposed?.Invoke(this, EventArgs.Empty);
        }
    }
}
