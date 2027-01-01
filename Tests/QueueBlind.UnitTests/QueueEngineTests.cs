using Xunit;
using QueueBlind.Application;
using QueueBlind.Domain;

namespace QueueBlind.UnitTests;
public class QueueEngineTests
{
    private readonly DateTimeOffset now = DateTimeOffset.UtcNow;
    private readonly QueueEngine engine = new(new QueueOptions());
    [Fact]
    public void FusesAvailableSignalsWithConfiguredWeights()
    {
        var r = engine.Estimate([new(Source.Camera, 10, 1, now), new(Source.Staff, 14, 1, now), new(Source.Visitor, 12, 1, now)], now)!;
        Assert.Equal(11.7, r.Count, 5);
        Assert.InRange(r.Confidence, 0, 1);
    }
    [Fact]
    public void RejectsStaleAndFutureSignals()
    {
        Assert.Null(engine.Estimate([new(Source.Camera, 10, 1, now.AddMinutes(-31)), new(Source.Staff, 8, 1, now.AddMinutes(2))], now));
    }
    [Fact]
    public void DecayReducesOlderSignalWeight()
    {
        var r = engine.Estimate([new(Source.Camera, 10, 1, now.AddMinutes(-10)), new(Source.Staff, 20, 1, now)], now)!;
        Assert.Equal((10 * .25 + 20 * .35) / .6, r.Count, 5);
    }
    [Fact]
    public void RejectsExtremeOutlierWhenThreeSourcesAgree()
    {
        var r = engine.Estimate([new(Source.Camera, 11, 1, now), new(Source.Staff, 12, 1, now), new(Source.Visitor, 900, 1, now)], now)!;
        Assert.InRange(r.Count, 11, 12);
    }
    [Fact]
    public void MissingSourcesAreRenormalized()
    {
        var r = engine.Estimate([new(Source.Visitor, 7, .8, now)], now)!;
        Assert.Equal(7, r.Count, 5);
        Assert.True(r.Confidence < .15);
    }
    [Fact]
    public void PredictionRequiresActiveCounters()
    {
        var p = new MathematicalWaitPredictor();
        Assert.Equal(15, p.Predict(6, 5, 2));
        Assert.Null(p.Predict(6, 5, 0));
    }
}
