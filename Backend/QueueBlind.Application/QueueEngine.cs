using QueueBlind.Domain;
namespace QueueBlind.Application;

public record Signal(Source Source, int Count, double Quality, DateTimeOffset At, double Reliability = 1);
public record Estimate(double Count, double Confidence, double Agreement, string Congestion, DateTimeOffset ObservedAt);
public class QueueOptions
{
    public double CameraWeight { get; set; } = .50;
    public double StaffWeight { get; set; } = .35;
    public double VisitorWeight { get; set; } = .15;
    public double MaxAgeMinutes { get; set; } = 30;
    public double HalfLifeMinutes { get; set; } = 10;
}
public class QueueEngine(QueueOptions options)
{
    public Estimate? Estimate(IEnumerable<Signal> input, DateTimeOffset now)
    {
        var signals = input.Where(s => s.Count >= 0 && s.Count <= 10000 && double.IsFinite(s.Quality)
            && double.IsFinite(s.Reliability) && s.Quality > 0 && s.Reliability > 0
            && s.At <= now.AddMinutes(1) && now - s.At <= TimeSpan.FromMinutes(options.MaxAgeMinutes))
            .GroupBy(s => s.Source).Select(g => g.MaxBy(s => s.At)!).ToList();
        if (signals.Count == 0) return null;
        var median = signals.Select(s => s.Count).Order().ElementAt(signals.Count / 2);
        if (signals.Count >= 3)
            signals = signals.Where(s => Math.Abs(s.Count - median) <= Math.Max(5, median * .75)).ToList();
        double Weight(Signal s) => (s.Source switch { Source.Camera => options.CameraWeight, Source.Staff => options.StaffWeight, _ => options.VisitorWeight })
            * Math.Clamp(s.Quality, 0, 1) * Math.Clamp(s.Reliability, 0, 1)
            * Math.Pow(.5, Math.Max(0, (now - s.At).TotalMinutes) / Math.Max(.01, options.HalfLifeMinutes));
        var total = signals.Sum(Weight);
        if (total <= 0) return null;
        var count = signals.Sum(s => s.Count * Weight(s)) / total;
        var deviation = signals.Sum(s => Math.Abs(s.Count - count) * Weight(s)) / total;
        var agreement = Math.Clamp(1 - deviation / Math.Max(5, count), 0, 1);
        var confidence = Math.Clamp(total * (.5 + .5 * agreement), 0, 1);
        return new(count, confidence, agreement, count < 5 ? "Low" : count < 15 ? "Moderate" : "High", signals.Max(s => s.At));
    }
}
public record PredictionInput(double Count, double ServiceMinutes, int ActiveCounters,
    double? HistoricalMinutesPerPerson = null, double? DepartureRatePerMinute = null);
public interface IWaitPredictor
{
    double? Predict(double count, double serviceMinutes, int activeCounters);
    double? Predict(PredictionInput input);
}
public class MathematicalWaitPredictor : IWaitPredictor
{
    public double? Predict(double count, double serviceMinutes, int activeCounters) =>
        activeCounters <= 0 || serviceMinutes <= 0 || count < 0 ? null : Math.Round(count * serviceMinutes / activeCounters, 1);
    public double? Predict(PredictionInput input)
    {
        var baseline = Predict(input.Count, input.ServiceMinutes, input.ActiveCounters);
        if (baseline is null) return null;
        var minutes = baseline.Value;
        if (input.HistoricalMinutesPerPerson is > 0 and < 480)
            minutes = .8 * minutes + .2 * input.Count * input.HistoricalMinutesPerPerson.Value;
        if (input.DepartureRatePerMinute is > 0)
            minutes = .7 * minutes + .3 * input.Count / input.DepartureRatePerMinute.Value;
        return Math.Round(minutes, 1);
    }
}
