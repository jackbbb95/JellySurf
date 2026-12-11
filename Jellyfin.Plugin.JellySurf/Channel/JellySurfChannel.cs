using System.Net;
using MediaBrowser.Controller;
using MediaBrowser.Controller.Channels;
using MediaBrowser.Controller.Providers;
using MediaBrowser.Model.Channels;
using MediaBrowser.Model.Drawing;
using MediaBrowser.Model.Dto;
using MediaBrowser.Model.Entities;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.JellySurf.Channel;

/// <summary>
/// Native Jellyfin channel exposing JellySurf presets to Google TV, Android TV, and other clients.
/// </summary>
public class JellySurfChannel : IChannel, IRequiresMediaInfoCallback
{
    private const string AssetVersion = "11";
    private const string ChannelThumbResourceName = "Jellyfin.Plugin.JellySurf.Resources.assets.channel-thumb.jpg";
    private static readonly DateTime BaseSortDateUtc = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    private readonly TriggerMediaProvider _triggerMediaProvider;
    private readonly IServerApplicationHost _applicationHost;
    private readonly ILogger<JellySurfChannel> _logger;

    public JellySurfChannel(
        TriggerMediaProvider triggerMediaProvider,
        IServerApplicationHost applicationHost,
        ILogger<JellySurfChannel> logger)
    {
        _triggerMediaProvider = triggerMediaProvider;
        _applicationHost = applicationHost;
        _logger = logger;
    }

    public string Name => "JellySurf";

    public string Description => "Flip to a random movie or TV episode at a start-biased timestamp.";

    public string DataVersion
    {
        get
        {
            var config = Plugin.Instance?.Configuration;
            var ordered = JellySurfPresets.GetOrdered(config?.ChannelPresetOrder, config?.HiddenChannelPresets);
            return $"{AssetVersion}-{string.Join(",", ordered.Select(p => p.Key))}";
        }
    }

    public string HomePageUrl => string.Empty;

    public ChannelParentalRating ParentalRating => ChannelParentalRating.GeneralAudience;

    public bool IsEnabledFor(string userId) => true;

    public InternalChannelFeatures GetChannelFeatures()
    {
        return new InternalChannelFeatures
        {
            ContentTypes =
            [
                ChannelMediaContentType.Movie,
                ChannelMediaContentType.Clip
            ],
            MediaTypes =
            [
                ChannelMediaType.Video
            ],
            MaxPageSize = 20,
            AutoRefreshLevels = 1
        };
    }

    public Task<ChannelItemResult> GetChannelItems(InternalChannelItemQuery query, CancellationToken cancellationToken)
    {
        var config = Plugin.Instance?.Configuration;
        var orderedPresets = JellySurfPresets.GetOrdered(config?.ChannelPresetOrder, config?.HiddenChannelPresets);
        var baseApiUrl = ResolveLoopbackApiBaseUrl();

        var allItems = orderedPresets
            .Select((preset, index) => new ChannelItemInfo
            {
                Id = preset.ItemId,
                Name = $"{index + 1:D2} - {preset.Name}",
                IndexNumber = index + 1,
                DateCreated = BaseSortDateUtc.AddMinutes(-index),
                ImageUrl = $"{baseApiUrl}/JellySurf/assets/v{AssetVersion}/{preset.Key}.jpg",
                Overview = preset.Overview,
                Type = ChannelItemType.Media,
                ContentType = ChannelMediaContentType.Movie,
                MediaType = ChannelMediaType.Video,
                RunTimeTicks = TriggerMediaProvider.TriggerRunTimeTicks,
                MediaSources = [_triggerMediaProvider.BuildMediaSourceInfo(preset)]
            })
            .ToList();

        IEnumerable<ChannelItemInfo> paged = allItems;
        if (query.StartIndex is > 0)
        {
            paged = paged.Skip(query.StartIndex.Value);
        }

        if (query.Limit is > 0)
        {
            paged = paged.Take(query.Limit.Value);
        }

        return Task.FromResult(new ChannelItemResult
        {
            Items = paged.ToList(),
            TotalRecordCount = allItems.Count
        });
    }

    public Task<IEnumerable<MediaSourceInfo>> GetChannelItemMediaInfo(string id, CancellationToken cancellationToken)
    {
        var preset = JellySurfPresets.FindByItemId(id);
        if (preset is null)
        {
            return Task.FromResult<IEnumerable<MediaSourceInfo>>(Array.Empty<MediaSourceInfo>());
        }

        return Task.FromResult<IEnumerable<MediaSourceInfo>>(
            [_triggerMediaProvider.BuildMediaSourceInfo(preset)]);
    }

    public IEnumerable<ImageType> GetSupportedChannelImages()
    {
        return
        [
            ImageType.Primary,
            ImageType.Thumb,
            ImageType.Backdrop
        ];
    }

    public Task<DynamicImageResponse> GetChannelImage(ImageType type, CancellationToken cancellationToken)
    {
        if (type is not (ImageType.Primary or ImageType.Thumb or ImageType.Backdrop))
        {
            return Task.FromResult(new DynamicImageResponse { HasImage = false });
        }

        var stream = typeof(Plugin).Assembly.GetManifestResourceStream(ChannelThumbResourceName);
        if (stream is null)
        {
            _logger.LogWarning("Embedded channel image resource '{Resource}' not found", ChannelThumbResourceName);
            return Task.FromResult(new DynamicImageResponse { HasImage = false });
        }

        return Task.FromResult(new DynamicImageResponse
        {
            Stream = stream,
            Format = ImageFormat.Jpg,
            HasImage = true
        });
    }

    private string ResolveLoopbackApiBaseUrl()
    {
        try
        {
            var url = _applicationHost.GetSmartApiUrl(IPAddress.Loopback);
            if (!string.IsNullOrWhiteSpace(url))
            {
                return url.TrimEnd('/');
            }
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "GetSmartApiUrl(Loopback) failed; falling back to localhost HttpPort");
        }

        var port = _applicationHost.HttpPort > 0 ? _applicationHost.HttpPort : 8096;
        return $"http://127.0.0.1:{port}";
    }
}
