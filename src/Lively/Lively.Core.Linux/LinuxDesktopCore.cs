using Lively.Core.Contracts;
using Lively.Models;
using Lively.Models.Enums;
using Lively.Models.Message;
using Lively.Common.Services;
using System;
using System.Collections.ObjectModel;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Diagnostics;
using System.IO;

namespace Lively.Core.Linux
{
    public class LinuxDesktopCore : IDesktopCore
    {
        private readonly List<IWallpaper> wallpapers = new List<IWallpaper>();
        private readonly IPlatformSystemService systemService;
        private readonly IUserSettingsService userSettings;
        private readonly Dictionary<string, Process> wallpaperProcesses = new Dictionary<string, Process>();

        public ReadOnlyCollection<IWallpaper> Wallpapers => wallpapers.AsReadOnly();

        public event EventHandler WallpaperChanged;
        public event EventHandler<Exception> WallpaperError;
        public event EventHandler WallpaperReset;

        public LinuxDesktopCore(IPlatformSystemService systemService, IUserSettingsService userSettings)
        {
            this.systemService = systemService;
            this.userSettings = userSettings;
            this.systemService.DisplaysChanged += SystemService_DisplaysChanged;
        }

        public void CloseAllWallpapers()
        {
            foreach (var wp in wallpapers.ToList())
            {
                wp.Dispose();
            }
            wallpapers.Clear();

            foreach (var process in wallpaperProcesses.Values)
            {
                try
                {
                    if (!process.HasExited)
                    {
                        process.Kill();
                    }
                }
                catch {}
            }
            wallpaperProcesses.Clear();

            WallpaperChanged?.Invoke(this, EventArgs.Empty);
        }

        public void CloseWallpaper(LibraryModel wp)
        {
            var wallpaper = wallpapers.FirstOrDefault(x => x.Wallpaper.FilePath == wp.FilePath);
            if (wallpaper != null)
            {
                wallpaper.Dispose();
                wallpapers.Remove(wallpaper);
                WallpaperChanged?.Invoke(this, EventArgs.Empty);
            }
        }
        
        public void CloseWallpaper(DisplayMonitor display)
        {
            var wallpaper = wallpapers.FirstOrDefault(x => x.Display.Id == display.Id);
            if (wallpaper != null)
            {
                wallpaper.Dispose();
                wallpapers.Remove(wallpaper);
                WallpaperChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        public void CloseWallpaper(WallpaperType type)
        {
            var toRemove = wallpapers.Where(x => x.Type == type).ToList();
            foreach (var wallpaper in toRemove)
            {
                wallpaper.Dispose();
                wallpapers.Remove(wallpaper);
            }
            
            if (toRemove.Any())
            {
                WallpaperChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        public async Task ResetWallpaperAsync()
        {
            CloseAllWallpapers();
            await Task.Delay(100);
            WallpaperReset?.Invoke(this, EventArgs.Empty);
        }

        public async Task RestartWallpaper()
        {
            var currentWallpapers = wallpapers.ToList();
            CloseAllWallpapers();
            
            foreach (var wallpaper in currentWallpapers)
            {
                await SetWallpaperAsync(wallpaper.Wallpaper, wallpaper.Display);
            }
        }

        public async Task RestartWallpaper(DisplayMonitor display)
        {
            var wallpaper = wallpapers.FirstOrDefault(x => x.Display.Id == display.Id);
            if (wallpaper != null)
            {
                CloseWallpaper(display);
                await SetWallpaperAsync(wallpaper.Wallpaper, display);
            }
        }

        public void RestoreWallpaper()
        {
            // Restore default wallpaper based on desktop environment
            if (systemService is LinuxSystemService linuxService)
            {
                var de = linuxService.GetDesktopEnvironment();
                
                if (de.Contains("gnome"))
                {
                    ExecuteCommand("gsettings", "set org.gnome.desktop.background picture-uri ''");
                }
                else if (de.Contains("kde"))
                {
                    ExecuteCommand("qdbus", "org.kde.plasmashell /PlasmaShell org.kde.PlasmaShell.evaluateScript '"
                        + "var allDesktops = desktops();"
                        + "for (var i=0;i<allDesktops.length;i++) {"
                        + "    var desktop = allDesktops[i];"
                        + "    desktop.wallpaperPlugin = 'org.kde.image';"
                        + "    desktop.currentConfigGroup = Array('Wallpaper', 'org.kde.image', 'General');"
                        + "    desktop.writeConfig('Image', '');"
                        + "}"'"

        public async Task SetWallpaperAsync(LibraryModel wallpaper, DisplayMonitor display)
        {
            try
            {
                // Close existing wallpaper on this display
                CloseWallpaper(display);

                var de = (systemService as LinuxSystemService)?.GetDesktopEnvironment();
                
                if (wallpaper.LivelyInfo.Type == WallpaperType.video || wallpaper.LivelyInfo.Type == WallpaperType.gif)
                {
                    await SetVideoWallpaperAsync(wallpaper, display, de);
                }
                else if (wallpaper.LivelyInfo.Type == WallpaperType.web)
                {
                    await SetWebWallpaperAsync(wallpaper, display, de);
                }
                else
                {
                    await SetImageWallpaperAsync(wallpaper, display, de);
                }

                WallpaperChanged?.Invoke(this, EventArgs.Empty);
            }
            catch (Exception ex)
            {
                WallpaperError?.Invoke(this, ex);
            }
        }

        private async Task SetImageWallpaperAsync(LibraryModel wallpaper, DisplayMonitor display, string desktopEnvironment)
        {
            var imagePath = wallpaper.FilePath;
            if (!Path.IsPathRooted(imagePath))
            {
                imagePath = Path.Combine(Path.GetDirectoryName(wallpaper.LivelyInfoFolderPath), imagePath);
            }

            var uri = new Uri(imagePath).AbsoluteUri;

            if (desktopEnvironment.Contains("gnome"))
            {
                ExecuteCommand("gsettings", $"set org.gnome.desktop.background picture-uri '{uri}'");
                ExecuteCommand("gsettings", "set org.gnome.desktop.background picture-options 'scaled'");
            }
            else if (desktopEnvironment.Contains("kde"))
            {
                var script = $"var allDesktops = desktops();for (var i=0;i<allDesktops.length;i++) {{var desktop = allDesktops[i];desktop.wallpaperPlugin = \"org.kde.image\";desktop.currentConfigGroup = Array(\"Wallpaper\", \"org.kde.image\", \"General\");desktop.writeConfig(\"Image\", \"{imagePath}\");}}";
                ExecuteCommand("qdbus", "org.kde.plasmashell /PlasmaShell org.kde.PlasmaShell.evaluateScript", script);
            }
            else if (desktopEnvironment.Contains("xfce"))
            {
                ExecuteCommand("xfconf-query", $"-c xfce4-desktop -p /backdrop/screen0/monitor{display.Id}/workspace0/last-image -s '{imagePath}'");
            }
            else if (desktopEnvironment.Contains("mate"))
            {
                ExecuteCommand("dconf", $"write /org/mate/desktop/background/picture-filename '{imagePath}'");
            }
            else if (desktopEnvironment.Contains("cinnamon"))
            {
                ExecuteCommand("gsettings", $"set org.cinnamon.desktop.background picture-uri '{uri}'");
            }
        }

        private async Task SetVideoWallpaperAsync(LibraryModel wallpaper, DisplayMonitor display, string desktopEnvironment)
        {
            var videoPath = wallpaper.FilePath;
            if (!Path.IsPathRooted(videoPath))
            {
                videoPath = Path.Combine(Path.GetDirectoryName(wallpaper.LivelyInfoFolderPath), videoPath);
            }

            // Use mpv to play video wallpaper
            var mpvArgs = new List<string>
            {
                "--no-osc",
                "--no-osd-bar",
                "--loop-file=inf",
                "--no-audio",
                "--no-border",
                "--geometry=" + $"{display.Width}x{display.Height}+{display.X}+{display.Y}",
                "--bloopipcs=unix:\"/tmp/mpv_{display.Id}\"",
                "--wid=" + GetRootWindowId(display),
                videoPath
            };

            var process = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = "mpv",
                    Arguments = string.Join(" ", mpvArgs),
                    UseShellExecute = false,
                    CreateNoWindow = true
                }
            };

            process.Start();
            wallpaperProcesses[$"display_{display.Id}"] = process;
        }

        private async Task SetWebWallpaperAsync(LibraryModel wallpaper, DisplayMonitor display, string desktopEnvironment)
        {
            var webPath = wallpaper.FilePath;
            if (!Path.IsPathRooted(webPath) && !webPath.StartsWith("http"))
            {
                webPath = Path.Combine(Path.GetDirectoryName(wallpaper.LivelyInfoFolderPath), webPath);
            }

            // Use Electron browser to display web wallpaper
            var electronArgs = new List<string>
            {
                "--kiosk",
                "--width=" + display.Width,
                "--height=" + display.Height,
                "--x=" + display.X,
                "--y=" + display.Y,
                "--frame=0",
                "--transparent",
                webPath
            };

            var process = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = "electron",
                    Arguments = string.Join(" ", electronArgs),
                    UseShellExecute = false,
                    CreateNoWindow = true
                }
            };

            process.Start();
            wallpaperProcesses[$"display_{display.Id}"] = process;
        }

        private string GetRootWindowId(DisplayMonitor display)
        {
            // Get root window ID for X11
            var result = ExecuteCommand("xwininfo", "-root").StandardOutput.ReadToEnd();
            var match = System.Text.RegularExpressions.Regex.Match(result, "Window id: (0x[0-9a-fA-F]+)");
            return match.Success ? match.Groups[1].Value : "0x01000001";
        }

        private Process ExecuteCommand(string fileName, params string[] arguments)
        {
            var processStartInfo = new ProcessStartInfo
            {
                FileName = fileName,
                Arguments = string.Join(" ", arguments),
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };

            var process = new Process { StartInfo = processStartInfo };
            process.Start();
            return process;
        }

        private void SystemService_DisplaysChanged(object sender, EventArgs e)
        {
            // Handle display changes
            RestartWallpaper().Wait();
        }

        public void Dispose()
        {
            CloseAllWallpapers();
            this.systemService.DisplaysChanged -= SystemService_DisplaysChanged;
        }
    }