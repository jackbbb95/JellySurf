using System.Security.Claims;
using System.Text.RegularExpressions;
using Jellyfin.Plugin.JellySurf.Api.Models;
using Jellyfin.Plugin.JellySurf.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.JellySurf.Api;

/// <summary>
/// HTTP API controller exposing JellySurf endpoints and channel artwork assets.
/// </summary>
[ApiController]
[Route("JellySurf")]
public partial class JellySurfController : ControllerBase
{
    private const string AssetResourcePrefix = "Jellyfin.Plugin.JellySurf.Resources.assets.";
    private static readonly HashSet<string> AllowedAssetNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "channel-thumb",
        "movies-watched",
        "movies-all",
        "movies-unwatched",
        "episodes-all",
        "both-all"
    };

    private readonly JellySurfService _surfService;
    private readonly ILogger<JellySurfController> _logger;

    public JellySurfController(
        JellySurfService surfService,
        ILogger<JellySurfController> logger)
    {
        _surfService = surfService;
        _logger = logger;
    }

    [HttpGet("Options")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public ActionResult<SurfOptionsResponse> GetOptions()
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        return Ok(_surfService.GetOptions(userId));
    }

    [HttpGet("Sessions")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public ActionResult<IReadOnlyList<SurfSessionDto>> GetSessions()
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        return Ok(_surfService.GetControllableSessions(userId));
    }

    [HttpPost("Pick")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public ActionResult<SurfPickResponse> Pick([FromBody] SurfRequest? request)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var pick = _surfService.PickRandom(userId, request);
        if (pick is null)
        {
            return NotFound(new { message = "No matching movies or episodes were found." });
        }

        return Ok(pick);
    }

    [HttpPost("Play")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SurfPlayResponse>> Play(
        [FromBody] SurfRequest? request,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var callerSessionId = ResolveCallerSessionId(userId);
        var (response, errorReason) = await _surfService
            .PlayRandomAsync(userId, callerSessionId, request, cancellationToken)
            .ConfigureAwait(false);

        if (response is null)
        {
            return NotFound(new { message = errorReason ?? "Unable to start playback." });
        }

        return Ok(response);
    }

    [HttpGet("assets/{name}.jpg")]
    [HttpGet("assets/{version}/{name}.jpg")]
    [AllowAnonymous]
    [Produces("image/jpeg")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public IActionResult GetAssetImage(string name, string? version = null)
    {
        if (string.IsNullOrWhiteSpace(name) || !AllowedAssetNames.Contains(name))
        {
            return NotFound();
        }

        var normalized = name.ToLowerInvariant();
        var resourceName = $"{AssetResourcePrefix}{normalized}.jpg";
        var stream = typeof(Plugin).Assembly.GetManifestResourceStream(resourceName);
        if (stream is null)
        {
            return NotFound();
        }

        Response.Headers.CacheControl = "public, max-age=86400";
        return File(stream, "image/jpeg");
    }

    private bool TryGetUserId(out Guid userId)
    {
        var claimValue = User.FindFirstValue("Jellyfin-UserId")
            ?? User.FindFirstValue("sub")
            ?? User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (Guid.TryParse(claimValue, out userId) && userId != Guid.Empty)
        {
            return true;
        }

        var claimTypes = string.Join(", ", User.Claims.Select(c => c.Type));
        _logger.LogWarning(
            "JellySurf could not extract user ID (IsAuthenticated={IsAuthenticated}, Claims=[{ClaimTypes}])",
            User.Identity?.IsAuthenticated,
            claimTypes);

        userId = Guid.Empty;
        return false;
    }

    private string? ResolveCallerSessionId(Guid userId)
    {
        var deviceId = User.FindFirstValue("Jellyfin-DeviceId");
        if (string.IsNullOrWhiteSpace(deviceId))
        {
            var authHeader = Request.Headers.Authorization.ToString();
            if (string.IsNullOrWhiteSpace(authHeader))
            {
                authHeader = Request.Headers["X-Emby-Authorization"].ToString();
            }

            if (!string.IsNullOrWhiteSpace(authHeader))
            {
                var match = DeviceIdHeaderRegex().Match(authHeader);
                if (match.Success)
                {
                    deviceId = match.Groups[1].Value;
                }
            }
        }

        return _surfService.ResolveSessionIdByDeviceOrToken(userId, deviceId);
    }

    [GeneratedRegex(@"DeviceId=""([^""]+)""", RegexOptions.IgnoreCase)]
    private static partial Regex DeviceIdHeaderRegex();
}
