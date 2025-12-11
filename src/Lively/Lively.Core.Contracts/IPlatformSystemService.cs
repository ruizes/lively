using Lively.Models;
using System;
using System.Collections.Generic;

namespace Lively.Core.Contracts
{
    public interface IPlatformSystemService
    {
        /// <summary>
        /// Get list of available display monitors.
        /// </summary>
        /// <returns>List of displays</returns>
        IReadOnlyList<DisplayMonitor> GetDisplays();
        
        /// <summary>
        /// Open file in native file explorer.
        /// </summary>
        /// <param name="filePath">Path to file</param>
        void OpenFileInExplorer(string filePath);
        
        /// <summary>
        /// Open directory in native file explorer.
        /// </summary>
        /// <param name="dirPath">Path to directory</param>
        void OpenDirectoryInExplorer(string dirPath);
        
        /// <summary>
        /// Open URL in default web browser.
        /// </summary>
        /// <param name="url">URL to open</param>
        void OpenUrl(string url);
        
        /// <summary>
        /// Get system wallpaper directory path.
        /// </summary>
        /// <returns>Directory path</returns>
        string GetSystemWallpaperDirectory();
        
        /// <summary>
        /// Get application data directory path.
        /// </summary>
        /// <returns>Directory path</returns>
        string GetAppDataDirectory();
        
        /// <summary>
        /// Get temporary directory path.
        /// </summary>
        /// <returns>Directory path</returns>
        string GetTempDirectory();
        
        /// <summary>
        /// Check if application is running with elevated privileges.
        /// </summary>
        /// <returns>True if running as admin/root</returns>
        bool IsElevated();
        
        /// <summary>
        /// Set application to start on system boot.
        /// </summary>
        /// <param name="enable">True to enable startup</param>
        void SetStartupOnBoot(bool enable);
        
        /// <summary>
        /// Check if application starts on system boot.
        /// </summary>
        /// <returns>True if startup is enabled</returns>
        bool GetStartupOnBoot();
        
        /// <summary>
        /// Show notification to user.
        /// </summary>
        /// <param name="title">Notification title</param>
        /// <param name="message">Notification message</param>
        void ShowNotification(string title, string message);
        
        /// <summary>
        /// Display configuration changed event.
        /// </summary>
        event EventHandler DisplaysChanged;
        
        /// <summary>
        /// System suspend/resume event.
        /// </summary>
        event EventHandler<SystemPowerState> PowerStateChanged;
    }
    
    public enum SystemPowerState
    {
        Suspending,
        Resuming
    }
}