namespace Jellyfin.Plugin.JellySurf.Services;

/// <summary>
/// Parameters controlling start-biased timestamp selection.
/// </summary>
public sealed record StartTimeOptions(
    double MinStartPercent,
    double MaxStartPercent,
    double BiasExponent,
    int MinRemainingMinutes);

/// <summary>
/// Result of a start-time calculation.
/// </summary>
public sealed record StartTimeResult(
    long StartPositionTicks,
    double PercentOfRuntime,
    TimeSpan StartOffset);

/// <summary>
/// Computes start-biased playback offsets using a power curve.
/// </summary>
public class StartTimeCalculator
{
    public StartTimeResult Calculate(long runTimeTicks, StartTimeOptions options, Random? random = null)
    {
        if (runTimeTicks <= 0)
        {
            return new StartTimeResult(0, 0.0, TimeSpan.Zero);
        }

        var minPct = Math.Clamp(options.MinStartPercent, 0.0, 100.0) / 100.0;
        var maxPct = Math.Clamp(options.MaxStartPercent, 0.0, 100.0) / 100.0;
        if (maxPct < minPct)
        {
            maxPct = minPct;
        }

        var minRemainingTicks = (long)Math.Max(0, options.MinRemainingMinutes) * TimeSpan.TicksPerMinute;
        var remainingCapTicks = Math.Max(0L, runTimeTicks - minRemainingTicks);
        var pctMaxTicks = (long)Math.Round(runTimeTicks * maxPct);
        var maxTicks = Math.Min(pctMaxTicks, remainingCapTicks);

        var rawMinTicks = (long)Math.Round(runTimeTicks * minPct);
        var minTicks = Math.Min(rawMinTicks, maxTicks);

        if (maxTicks <= 0)
        {
            return new StartTimeResult(0, 0.0, TimeSpan.Zero);
        }

        var bias = options.BiasExponent > 0.0 ? options.BiasExponent : 1.0;
        var u = (random ?? Random.Shared).NextDouble();
        var f = Math.Pow(u, bias);
        var rawTicks = minTicks + (long)((maxTicks - minTicks) * f);

        var minWholeSeconds = (long)Math.Ceiling((double)minTicks / TimeSpan.TicksPerSecond);
        var maxWholeSeconds = maxTicks / TimeSpan.TicksPerSecond;

        long snappedTicks;
        if (minWholeSeconds <= maxWholeSeconds)
        {
            var chosenSecond = Math.Clamp(rawTicks / TimeSpan.TicksPerSecond, minWholeSeconds, maxWholeSeconds);
            snappedTicks = chosenSecond * TimeSpan.TicksPerSecond;
        }
        else
        {
            snappedTicks = maxWholeSeconds * TimeSpan.TicksPerSecond;
        }

        var percentOfRuntime = Math.Round((double)snappedTicks / runTimeTicks * 100.0, 2);
        var startOffset = TimeSpan.FromTicks(snappedTicks);

        return new StartTimeResult(snappedTicks, percentOfRuntime, startOffset);
    }
}
