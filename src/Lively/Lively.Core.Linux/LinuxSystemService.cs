using Lively.Core.Contracts;
using Lively.Models;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;

namespace Lively.Core.Linux
{
    public class LinuxSystemService : IPlatformSystemService
    {
        private readonly Timer displayTimer;
        private List<DisplayMonitor> lastDisplays;
        private string desktopEnvironment;

        public event EventHandler DisplaysChanged;
        public event EventHandler<SystemPowerState> PowerStateChanged;

        public LinuxSystemService()
        {
            desktopEnvironment = GetDesktopEnvironment();
            lastDisplays = GetDisplays().ToList();
            
            // Check for display changes every 2 seconds
            displayTimer = new Timer(CheckDisplayChanges, null, 0, 2000);
            
            // Setup power state monitoring
            SetupPowerStateMonitoring();
        }

        public IReadOnlyList<DisplayMonitor> GetDisplays()
        {
            var displays = new List<DisplayMonitor>();
            
            try
            {
                // Using xrandr to get display information
                var process = new Process
                {
                    StartInfo = new ProcessStartInfo
                    {
                        FileName = "xrandr",
                        Arguments = "--query",
                        RedirectStandardOutput = true,
                        UseShellExecute = false,
                        CreateNoWindow = true
                    }
                };

                process.Start();
                var output = process.StandardOutput.ReadToEnd();
                process.WaitForExit();

                var lines = output.Split('\n');
                int displayId = 0;
                
                foreach (var line in lines)
                {
                    if (line.Contains(" connected") && !line.Contains("disconnected"))
                    {
                        var parts = line.Split(new[] { ' ', 'x', '+' }, StringSplitOptions.RemoveEmptyEntries);
                        if (parts.Length >= 4)
                        {
                            if (int.TryParse(parts[1], out int width) && int.TryParse(parts[2], out int height))
                            {
                                displays.Add(new DisplayMonitor
                                {
                                    Id = displayId.ToString(),
                                    DeviceName = parts[0],
                                    WorkingArea = new Models.Rect
                                    {
                                        X = 0,
                                        Y = 0,
                                        Width = width,
                                        Height = height
                                    },
                                    Bounds = new Models.Rect
                                    {
                                        X = 0,
                                        Y = 0,
                                        Width = width,
                                        Height = height
                                    },
                                    IsPrimary = displayId == 0
                                });
                                displayId++;
                            }
                        }
                    }
                }
            }
            catch {}

            if (displays.Count == 0)
            {
                // Fallback to default display
                displays.Add(new DisplayMonitor
                {
                    Id = "0",
                    DeviceName = "Default Display",
                    WorkingArea = new Models.Rect { X = 0, Y = 0, Width = 1920, Height = 1080 },
                    Bounds = new Models.Rect { X = 0, Y = 0, Width = 1920, Height = 1080 },
                    IsPrimary = true
                });
            }

            return displays;
        }

        public void OpenFileInExplorer(string filePath)
        {
            ExecuteCommand("xdg-open", Path.GetDirectoryName(filePath));
        }

        public void OpenDirectoryInExplorer(string dirPath)
        {
            ExecuteCommand("xdg-open", dirPath);
        }

        public void OpenUrl(string url)
        {
            ExecuteCommand("xdg-open", url);
        }

        public string GetSystemWallpaperDirectory()
        {
            var picturesDir = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
            var wallpaperDir = Path.Combine(picturesDir, "Lively Wallpapers");
            Directory.CreateDirectory(wallpaperDir);
            return wallpaperDir;
        }

        public string GetAppDataDirectory()
        {
            var homeDir = Environment.GetEnvironmentVariable("HOME");
            return Path.Combine(homeDir, ".config", "Lively Wallpaper");
        }

        public string GetTempDirectory()
        {
            return Path.Combine(Path.GetTempPath(), "Lively");
        }

        public bool IsElevated()
        {
            try
            {
                var process = new Process
                {
                    StartInfo = new ProcessStartInfo
                    {
                        FileName = "id",
                        Arguments = "-u",
                        RedirectStandardOutput = true,
                        UseShellExecute = false,
                        CreateNoWindow = true
                    }
                };

                process.Start();
                var output = process.StandardOutput.ReadToEnd().Trim();
                process.WaitForExit();

                return output == "0";
            }
            catch
            {
                return false;
            }
        }

        public void SetStartupOnBoot(bool enable)
        {
            var autostartDir = Path.Combine(
                Environment.GetEnvironmentVariable("HOME"), 
                ".config", "autostart");
            Directory.CreateDirectory(autostartDir);

            var desktopFile = Path.Combine(autostartDir, "lively-wallpaper.desktop");

            if (enable)
            {
                var execPath = Process.GetCurrentProcess().MainModule.FileName;
                var content = $"[Desktop Entry]\n" +
                              "Type=Application\n" +
                              "Name=Lively Wallpaper\n" +
                              $"Exec={execPath}\n" +
                              "Hidden=false\n" +
                              "NoDisplay=false\n" +
                              "X-GNOME-Autostart-enabled=true\n" +
                              "X-KDE-autostart-phase=1\n" +
                              "Comment=Dynamic Wallpaper Engine\n";

                File.WriteAllText(desktopFile, content);
                // Make executable
                ExecuteCommand("chmod", $"+x {desktopFile}");
            }
            else
            {
                if (File.Exists(desktopFile))
                {
                    File.Delete(desktopFile);
                }
            }
        }

        public bool GetStartupOnBoot()
        {
            var autostartDir = Path.Combine(
                Environment.GetEnvironmentVariable("HOME"), 
                ".config", "autostart");
            var desktopFile = Path.Combine(autostartDir, "lively-wallpaper.desktop");
            return File.Exists(desktopFile);
        }

        public void ShowNotification(string title, string message)
        {
            try
            {
                ExecuteCommand("notify-send", $"\"{title}\" \"{message}\"");
            }
            catch {}
        }

        public string GetDesktopEnvironment()
        {
            // Try to detect the current desktop environment
            var de = Environment.GetEnvironmentVariable("XDG_CURRENT_DESKTOP");
            if (!string.IsNullOrEmpty(de))
            {
                return de.ToLower();
            }

            de = Environment.GetEnvironmentVariable("DESKTOP_SESSION");
            if (!string.IsNullOrEmpty(de))
            {
                return de.ToLower();
            }

            // Fallback to detection via running processes
            var processes = Process.GetProcesses();
            if (processes.Any(p => p.ProcessName.Contains("gnome")))
            {
                return "gnome";
            }
            if (processes.Any(p => p.ProcessName.Contains("kde")))
            {
                return "kde";
            }
            if (processes.Any(p => p.ProcessName.Contains("xfce")))
            {
                return "xfce";
            }
            if (processes.Any(p => p.ProcessName.Contains("mate")))
            {
                return "mate";
            }
            if (processes.Any(p => p.ProcessName.Contains("cinnamon")))
            {
                return "cinnamon";
            }

            return "unknown";
        }

        public async Task StartPowerStateMonitoring()
        {
            // Start monitoring power state changes using UPower DBus service
            try
            {
                var process = new Process
                {
                    StartInfo = new ProcessStartInfo
                    {
                        FileName = "dbus-monitor",
                        Arguments = "interface=org.freedesktop.UPower",
                        UseShellExecute = false,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        CreateNoWindow = true
                    }
                };

                process.OutputDataReceived += (sender, e) =>
                {
                    if (!string.IsNullOrEmpty(e.Data))
                    {
                        if (e.Data.Contains("Sleeping"))
                        {
                            PowerStateChanged?.Invoke(this, SystemPowerState.Suspend);
                        }
                        else if (e.Data.Contains("Resuming"))
                        {
                            PowerStateChanged?.Invoke(this, SystemPowerState.Resume);
                        }
                    }
                };

                process.Start();
                process.BeginOutputReadLine();
            }
            catch {}
        }

        public async Task StartDisplayMonitoring()
        {
            // Start monitoring display changes using xrandr
            try
            {
                var process = new Process
                {
                    StartInfo = new ProcessStartInfo
                    {
                        FileName = "xrandr",
                        Arguments = "--monitor",
                        UseShellExecute = false,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        CreateNoWindow = true
                    }
                };

                process.OutputDataReceived += (sender, e) =>
                {
                    if (!string.IsNullOrEmpty(e.Data) && e.Data.Contains("changed"))
                    {
                        DisplaysChanged?.Invoke(this, EventArgs.Empty);
                    }
                };

                process.Start();
                process.BeginOutputReadLine();
            }
            catch {}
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

        private void CheckDisplayChanges(object state)
        {
            var currentDisplays = GetDisplays().ToList();
            
            if (currentDisplays.Count != lastDisplays.Count || 
                currentDisplays.Any((d, i) => d.Bounds.Width != lastDisplays[i].Bounds.Width || 
                                            d.Bounds.Height != lastDisplays[i].Bounds.Height))
            {
                lastDisplays = currentDisplays;
                DisplaysChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        private void SetupPowerStateMonitoring()
        {
            // TODO: Implement power state monitoring using DBus
        }

        public void Dispose()
        {
            displayTimer?.Dispose();
        }
    }
}