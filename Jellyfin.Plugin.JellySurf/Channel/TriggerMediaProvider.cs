using MediaBrowser.Common.Configuration;
using MediaBrowser.Model.Dto;
using MediaBrowser.Model.Entities;
using MediaBrowser.Model.MediaInfo;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.JellySurf.Channel;

/// <summary>
/// Extracts and provides the local trigger video file used by JellySurf's native channel items.
/// </summary>
public class TriggerMediaProvider
{
    public const string TriggerResourceName = "Jellyfin.Plugin.JellySurf.Resources.trigger.mp4";
    public static readonly long TriggerRunTimeTicks = TimeSpan.FromSeconds(3).Ticks;

    private readonly IApplicationPaths _applicationPaths;
    private readonly ILogger<TriggerMediaProvider> _logger;
    private readonly object _extractLock = new();

    public TriggerMediaProvider(
        IApplicationPaths applicationPaths,
        ILogger<TriggerMediaProvider> logger)
    {
        _applicationPaths = applicationPaths;
        _logger = logger;
    }

    public string GetTriggerFilePath()
    {
        var dir = Path.Combine(_applicationPaths.CachePath, "JellySurf");
        var filePath = Path.Combine(dir, "trigger.mp4");

        lock (_extractLock)
        {
            var info = new FileInfo(filePath);
            if (info.Exists && info.Length > 0)
            {
                return filePath;
            }

            Directory.CreateDirectory(dir);

            using var resourceStream = typeof(Plugin).Assembly.GetManifestResourceStream(TriggerResourceName)
                ?? throw new InvalidOperationException($"Embedded resource '{TriggerResourceName}' was not found.");

            using var fileStream = new FileStream(filePath, FileMode.Create, FileAccess.Write, FileShare.Read);
            resourceStream.CopyTo(fileStream);
            _logger.LogInformation("Extracted JellySurf trigger media to {FilePath}", filePath);
        }

        return filePath;
    }

    public MediaSourceInfo BuildMediaSourceInfo(JellySurfPreset preset)
    {
        var triggerPath = GetTriggerFilePath();

        return new MediaSourceInfo
        {
            Id = preset.MediaSourceId,
            Name = preset.Name,
            Path = triggerPath,
            Protocol = MediaProtocol.File,
            Type = MediaSourceType.Default,
            Container = "mp4",
            RunTimeTicks = TriggerRunTimeTicks,
            SupportsDirectPlay = true,
            SupportsDirectStream = true,
            SupportsTranscoding = true,
            IsRemote = false
        };
    }
}
