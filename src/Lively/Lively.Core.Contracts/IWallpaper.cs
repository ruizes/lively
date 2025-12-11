using Lively.Models;
using Lively.Models.Enums;
using Lively.Models.Message;
using System;
using System.Threading.Tasks;

namespace Lively.Core.Contracts
{
    public interface IWallpaper : IDisposable
    {
        /// <summary>
        /// Unique wallpaper instance id.
        /// </summary>
        Guid Id { get; }
        /// <summary>
        /// Wallpaper data.
        /// </summary>
        LibraryModel Wallpaper { get; }
        /// <summary>
        /// Display monitor where wallpaper is being rendered.
        /// </summary>
        DisplayMonitor Display { get; }
        /// <summary>
        /// Type of wallpaper.
        /// </summary>
        WallpaperType Type { get; }
        /// <summary>
        /// State of wallpaper playback.
        /// </summary>
        PlaybackState State { get; }
        
        /// <summary>
        /// Start playing wallpaper.
        /// </summary>
        Task Play();
        /// <summary>
        /// Pause wallpaper playback.
        /// </summary>
        Task Pause();
        /// <summary>
        /// Stop wallpaper playback.
        /// </summary>
        Task Stop();
        /// <summary>
        /// Change wallpaper volume.
        /// </summary>
        /// <param name="volume">New volume level (0-100)</param>
        void SetVolume(int volume);
        /// <summary>
        /// Send message to wallpaper instance.
        /// </summary>
        void SendMessage(IpcMessage message);
        /// <summary>
        /// Take screenshot of wallpaper.
        /// </summary>
        /// <returns>Screenshot image bytes</returns>
        Task<byte[]> ScreenshotAsync();
        
        /// <summary>
        /// Wallpaper playback state changed.
        /// </summary>
        event EventHandler<PlaybackState> PlaybackStateChanged;
        /// <summary>
        /// Wallpaper loaded successfully.
        /// </summary>
        event EventHandler WallpaperLoaded;
        /// <summary>
        /// Wallpaper encountered error.
        /// </summary>
        event EventHandler<Exception> WallpaperError;
    }
    
    public enum PlaybackState
    {
        Stopped,
        Playing,
        Paused,
        Loading,
        Error
    }
}