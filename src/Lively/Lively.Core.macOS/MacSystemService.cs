using Lively.Core.Contracts;
using Lively.Models;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Lively.Core.macOS
{
    public class MacSystemService : IPlatformSystemService
    {
        private readonly Timer displayTimer;
        private List<DisplayMonitor> lastDisplays;

        public event EventHandler DisplaysChanged;
        public event EventHandler<SystemPowerState> PowerStateChanged;

        public MacSystemService()
        {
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
                // Using system_profiler to get display information
                var process = new Process
                {
                    StartInfo = new ProcessStartInfo
                    {
                        FileName = "system_profiler",
                        Arguments = "SPDisplaysDataType",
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
                string currentDisplay = null;
                int width = 0, height = 0;
                
                foreach (var line in lines)
                {
                    if (line.Contains("Display:"))
                    {
                        if (currentDisplay != null && width > 0 && height > 0)
                        {
                            displays.Add(new DisplayMonitor
                            {
                                Id = displayId.ToString(),
                                DeviceName = currentDisplay,
                                WorkingArea = new Models.Rect { X = 0, Y = 0, Width = width, Height = height },
                                Bounds = new Models.Rect { X = 0, Y = 0, Width = width, Height = height },
                                IsPrimary = displayId == 0
                            });
                            displayId++;
                        }
                        currentDisplay = line.Split(new[] { ':' }, StringSplitOptions.RemoveEmptyEntries).Last().Trim();
                        width = 0;
                        height = 0;
                    }
                    else if (line.Contains("Resolution:") && currentDisplay != null)
                    {
                        var parts = line.Split(new[] { ':' }, StringSplitOptions.RemoveEmptyEntries).Last().Trim().Split('x');
                        if (parts.Length >= 2 && int.TryParse(parts[0], out width) && int.TryParse(parts[1], out height))
                        {
                            // Parse successful
                        }
                    }
                }
                
                // Add the last display
                if (currentDisplay != null && width > 0 && height > 0)
                {
                    displays.Add(new DisplayMonitor
                    {
                        Id = displayId.ToString(),
                        DeviceName = currentDisplay,
                        WorkingArea = new Models.Rect { X = 0, Y = 0, Width = width, Height = height },
                        Bounds = new Models.Rect { X = 0, Y = 0, Width = width, Height = height },
                        IsPrimary = displayId == 0
                    });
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
            ExecuteCommand("open", Path.GetDirectoryName(filePath));
        }

        public void OpenDirectoryInExplorer(string dirPath)
        {
            ExecuteCommand("open", dirPath);
        }

        public void OpenUrl(string url)
        {
            ExecuteCommand("open", url);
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
            var plistPath = Path.Combine(
                Environment.GetEnvironmentVariable("HOME"), 
                "Library", "LaunchAgents", "com.lively.wallpaper.plist");

            if (enable)
            {
                var execPath = Process.GetCurrentProcess().MainModule.FileName;
                var content = $"<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n" +
                              "<!DOCTYPE plist PUBLIC \"-//Apple//DTD PLIST 1.0//EN\" \"http://www.apple.com/DTDs/PropertyList-1.0.dtd\">\n" +
                              "<plist version=\"1.0\">\n" +
                              "<dict>\n" +
                              "    <key>Label</key>\n" +
                              "    <string>com.lively.wallpaper</string>\n" +
                              "    <key>ProgramArguments</key>\n" +
                              "    <array>\n" +
                              $"        <string>{execPath}</string>\n" +
                              "    </array>\n" +
                              "    <key>RunAtLoad</key>\n" +
                              "    <true/>\n" +
                              "    <key>KeepAlive</key>\n" +
                              "    <false/>\n" +
                              "</dict>\n" +
                              "</plist>\n";

                File.WriteAllText(plistPath, content);
                // Load the plist
                ExecuteCommand("launchctl", $"load {plistPath}");
            }
            else
            {
                if (File.Exists(plistPath))
                {
                    ExecuteCommand("launchctl", $"unload {plistPath}");
                    File.Delete(plistPath);
                }
            }
        }

        public bool GetStartupOnBoot()
        {
            var plistPath = Path.Combine(
                Environment.GetEnvironmentVariable("HOME"), 
                "Library", "LaunchAgents", "com.lively.wallpaper.plist");
            return File.Exists(plistPath);
        }

        public void ShowNotification(string title, string message)
        {
            try
            {
                var script = $"display notification \"{message}\" with title \"{title}\"";
                ExecuteCommand("osascript", $"-e '{script}'");
            }
            catch {}
        }

        public string GetDesktopEnvironment()
        {
            // Get macOS desktop environment
            var osVersion = Environment.OSVersion.Version;
            if (osVersion.Major >= 10 && osVersion.Minor >= 14)
            {
                return "Mojave+";
            }
            else
            {
                return "Aqua";
            }
        }

        public void StartPowerStateMonitoring()
        {
            // Monitor power state using pmset
            var process = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = "pmset",
                    Arguments = "-g ps",
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    CreateNoWindow = true
                }
            };

            process.OutputDataReceived += (s, e) =>
            {
                if (!string.IsNullOrEmpty(e.Data))
                {
                    if (e.Data.Contains("AC Power"))
                    {
                        PowerStateChanged?.Invoke(this, SystemPowerState.Resume);
                    }
                    else if (e.Data.Contains("Battery Power"))
                    {
                        PowerStateChanged?.Invoke(this, SystemPowerState.Suspend);
                    }
                }
            };

            process.Start();
            process.BeginOutputReadLine();
        }

        public void StartDisplayMonitoring()
        {
            // Monitor display changes using displayplacer
            var process = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = "displayplacer",
                    Arguments = "watch",
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    CreateNoWindow = true
                }
            };

            process.OutputDataReceived += (s, e) =>
            {
                if (!string.IsNullOrEmpty(e.Data) && e.Data.Contains("Display configuration changed"))
                {
                    DisplaysChanged?.Invoke(this, EventArgs.Empty);
                }
            };

            process.Start();
            process.BeginOutputReadLine();
        }
        
        public void StopPowerStateMonitoring()
        {
            // Stop power monitoring
        }

        public void StopDisplayMonitoring()
        {
            // Stop display monitoring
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
            // Setup power state monitoring using IOKit
            // TODO: Implement using MacInterop
        }

        public void Dispose()
        {
            displayTimer?.Dispose();
        }
    }
}