using Jellyfin.Plugin.JellySurf.Services;
using Xunit;

namespace Jellyfin.Plugin.JellySurf.Tests;

public class StartTimeCalculatorTests
{
    private readonly StartTimeCalculator _calculator = new();

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-100_000_000)]
    public void Calculate_NonPositiveRuntime_ReturnsZero(long runTimeTicks)
    {
        var options = new StartTimeOptions(0.0, 75.0, 2.2, 15);

        var result = _calculator.Calculate(runTimeTicks, options, new Random(123));

        Assert.Equal(0L, result.StartPositionTicks);
        Assert.Equal(0.0, result.PercentOfRuntime);
        Assert.Equal(TimeSpan.Zero, result.StartOffset);
    }

    [Fact]
    public void Calculate_RuntimeShorterThanMinRemaining_ReturnsZero()
    {
        var twoMinutesTicks = TimeSpan.FromMinutes(2).Ticks;
        var options = new StartTimeOptions(0.0, 75.0, 2.2, 5);

        var result = _calculator.Calculate(twoMinutesTicks, options, new Random(42));

        Assert.Equal(0L, result.StartPositionTicks);
        Assert.Equal(0.0, result.PercentOfRuntime);
        Assert.Equal(TimeSpan.Zero, result.StartOffset);
    }

    [Fact]
    public void Calculate_AlwaysSnapsToWholeSecondsAndRespectsBounds()
    {
        var runtimeTicks = TimeSpan.FromMinutes(97).Ticks + 4_321_000L;
        var options = new StartTimeOptions(10.0, 80.0, 2.2, 15);
        var rng = new Random(999);

        var minExpectedTicks = (long)Math.Ceiling((runtimeTicks * 0.10) / TimeSpan.TicksPerSecond) * TimeSpan.TicksPerSecond;
        var maxCapTicks = Math.Min(
            (long)Math.Round(runtimeTicks * 0.80),
            runtimeTicks - TimeSpan.FromMinutes(15).Ticks);

        for (var i = 0; i < 500; i++)
        {
            var result = _calculator.Calculate(runtimeTicks, options, rng);

            Assert.Equal(0L, result.StartPositionTicks % TimeSpan.TicksPerSecond);
            Assert.Equal(result.StartPositionTicks, result.StartOffset.Ticks);
            Assert.InRange(result.StartPositionTicks, minExpectedTicks, maxCapTicks);
            Assert.InRange(result.PercentOfRuntime, 0.0, 100.0);
        }
    }

    [Fact]
    public void Calculate_ClampsOutOfRangePercentagesAndMinGreaterThanMax()
    {
        var runtimeTicks = TimeSpan.FromMinutes(100).Ticks;

        // Min > Max and negative/over-100 bounds should clamp safely.
        var clampedHigh = _calculator.Calculate(
            runtimeTicks,
            new StartTimeOptions(90.0, 60.0, 2.2, 20),
            new Random(7));

        // Max remaining cap is 100 - 20 = 80 min; minPct (90%) exceeds 80 min so clamps to 80 min.
        Assert.Equal(TimeSpan.FromMinutes(80).Ticks, clampedHigh.StartPositionTicks);
        Assert.Equal(80.0, clampedHigh.PercentOfRuntime);

        var clampedNegative = _calculator.Calculate(
            runtimeTicks,
            new StartTimeOptions(-25.0, -5.0, 2.2, 15),
            new Random(7));

        Assert.Equal(0L, clampedNegative.StartPositionTicks);
    }

    [Fact]
    public void Calculate_MinRemainingCapsBelowMaxStartPercent()
    {
        // 30-minute episode with MaxStartPercent = 90% (27 min) and MinRemaining = 10 min (cap at 20 min).
        var runtimeTicks = TimeSpan.FromMinutes(30).Ticks;
        var options = new StartTimeOptions(0.0, 90.0, 1.0, 10);
        var rng = new Random(31415);
        var twentyMinTicks = TimeSpan.FromMinutes(20).Ticks;

        for (var i = 0; i < 300; i++)
        {
            var result = _calculator.Calculate(runtimeTicks, options, rng);
            Assert.InRange(result.StartPositionTicks, 0L, twentyMinTicks);
        }
    }

    [Fact]
    public void Calculate_NonPositiveBiasFallsBackToUniform()
    {
        var runtimeTicks = TimeSpan.FromMinutes(100).Ticks;
        var zeroBiasResult = _calculator.Calculate(
            runtimeTicks,
            new StartTimeOptions(0.0, 80.0, 0.0, 0),
            new Random(1234));
        var uniformResult = _calculator.Calculate(
            runtimeTicks,
            new StartTimeOptions(0.0, 80.0, 1.0, 0),
            new Random(1234));

        Assert.Equal(uniformResult.StartPositionTicks, zeroBiasResult.StartPositionTicks);
    }

    [Fact]
    public void Calculate_BiasExponent2Point2_ShiftsMeanAndMedianTowardStartComparedToUniform()
    {
        const int sampleCount = 3000;
        var runtimeTicks = TimeSpan.FromHours(2).Ticks; // 120 minutes, maxTicks = 90 minutes (75%)

        var biasedSamples = new double[sampleCount];
        var uniformSamples = new double[sampleCount];

        var biasedRng = new Random(2026);
        var uniformRng = new Random(2026);

        var biasedOptions = new StartTimeOptions(0.0, 75.0, 2.2, 15);
        var uniformOptions = new StartTimeOptions(0.0, 75.0, 1.0, 15);

        for (var i = 0; i < sampleCount; i++)
        {
            biasedSamples[i] = _calculator.Calculate(runtimeTicks, biasedOptions, biasedRng).StartOffset.TotalMinutes;
            uniformSamples[i] = _calculator.Calculate(runtimeTicks, uniformOptions, uniformRng).StartOffset.TotalMinutes;
        }

        var biasedMean = biasedSamples.Average();
        var uniformMean = uniformSamples.Average();

        Array.Sort(biasedSamples);
        Array.Sort(uniformSamples);
        var biasedMedian = biasedSamples[sampleCount / 2];
        var uniformMedian = uniformSamples[sampleCount / 2];

        // Theoretical on [0, 90] min:
        // Uniform: mean ~ 45.0 min, median ~ 45.0 min
        // Bias 2.2: mean = 90 / 3.2 = 28.125 min, median = 90 * 0.5^2.2 = 19.59 min
        Assert.True(biasedMean < uniformMean - 10.0, $"Expected biased mean ({biasedMean:F2}) << uniform mean ({uniformMean:F2})");
        Assert.True(biasedMedian < uniformMedian - 15.0, $"Expected biased median ({biasedMedian:F2}) << uniform median ({uniformMedian:F2})");
        Assert.InRange(biasedMean, 24.0, 32.0);
        Assert.InRange(biasedMedian, 16.0, 24.0);
        Assert.InRange(uniformMean, 41.0, 49.0);
    }
}
