using Microsoft.EntityFrameworkCore;
using QueueBlind.Application;
using QueueBlind.Domain;

namespace QueueBlind.Infrastructure;

public record QueueResult(Guid AreaId, double? Count, double? Minutes, double Confidence, string Status, DateTimeOffset? ObservedAt);
public class QueueService(QueueDb db, QueueEngine engine, IWaitPredictor predictor, QueueOptions options)
{
    public async Task<QueueResult> Read(Guid areaId, CancellationToken ct)
    {
        var snap = await db.QueueSnapshots.AsNoTracking().Where(x => x.ServiceAreaId == areaId)
            .OrderByDescending(x => x.CreatedAt).FirstOrDefaultAsync(ct);
        if (snap is null || snap.Congestion == "Unknown" || DateTimeOffset.UtcNow - snap.ObservedAt > TimeSpan.FromMinutes(options.MaxAgeMinutes))
            return new(areaId, null, null, 0, "Unknown", null);
        var minutes = await Predict(areaId, snap.EstimatedCount, ct);
        return new(areaId, Math.Round(snap.EstimatedCount, 1),
            minutes,
            snap.Confidence, snap.Congestion, snap.ObservedAt);
    }
    private async Task<double?> Predict(Guid areaId, double count, CancellationToken ct)
    {
        var area = await db.ServiceAreas.AsNoTracking().Where(x => x.Id == areaId)
            .Select(x => new { x.AverageServiceMinutes, x.DepartureRatePerMinute, Active = x.Counters.Count(c => c.Active) }).SingleAsync(ct);
        var actual = await db.WaitPredictions.AsNoTracking().Where(x => x.ServiceAreaId == areaId && x.ActualMinutes != null && x.QueueLength > 0)
            .OrderByDescending(x => x.CreatedAt).Take(30).Select(x => x.ActualMinutes!.Value / x.QueueLength).ToListAsync(ct);
        return predictor.Predict(new PredictionInput(count, area.AverageServiceMinutes, area.Active,
            actual.Count >= 3 ? actual.Average() : null, area.DepartureRatePerMinute));
    }
    public async Task<QueueResult> Refresh(Guid areaId, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        // Serialize refreshes across API replicas for this area.
        var lockKey = BitConverter.ToInt64(areaId.ToByteArray(), 0);
        await db.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock({lockKey})", ct);
        var now = DateTimeOffset.UtcNow;
        var observations = await db.QueueObservations.AsNoTracking()
            .Where(x => x.ServiceAreaId == areaId && x.ObservedAt >= now.AddMinutes(-options.MaxAgeMinutes)
                && !db.VisitorReports.Any(r => r.ObservationId == x.Id && r.Status == "Rejected"))
            .OrderByDescending(x => x.ObservedAt).Take(300).ToListAsync(ct);
        var history = await db.QueueSnapshots.AsNoTracking().Where(x => x.ServiceAreaId == areaId && x.Congestion != "Unknown" && x.ObservedAt >= now.AddDays(-1))
            .OrderByDescending(x => x.ObservedAt).Take(200).ToListAsync(ct);
        double Reliability(QueueObservation o)
        {
            var match = history.Where(h => h.ObservedAt <= o.ObservedAt && o.ObservedAt - h.ObservedAt <= TimeSpan.FromMinutes(10))
                .OrderByDescending(h => h.ObservedAt).FirstOrDefault();
            return match is null ? 1 : Math.Clamp(1 - Math.Abs(o.Count - match.EstimatedCount) / Math.Max(10, match.EstimatedCount), .4, 1);
        }
        var reliability = observations.GroupBy(o => o.Source).ToDictionary(g => g.Key,
            g => (5 + g.Take(30).Average(Reliability) * Math.Min(30, g.Count())) / (5 + Math.Min(30, g.Count())));
        var signals = observations.Where(o => o.Source != Source.Visitor)
            .Select(o => new Signal(o.Source, o.Count, o.Quality, o.ObservedAt, reliability[o.Source])).ToList();
        var visitors = observations.Where(o => o.Source == Source.Visitor && o.ObservedAt >= now.AddMinutes(-5))
            .GroupBy(o => o.ActorId).Select(g => g.First()).ToList();
        if (visitors.Count > 0)
        {
            var counts = visitors.Select(o => o.Count).Order().ToArray();
            signals.Add(new Signal(Source.Visitor, counts[counts.Length / 2], visitors.Average(o => o.Quality),
                visitors.Max(o => o.ObservedAt), reliability[Source.Visitor]));
        }
        var estimate = engine.Estimate(signals, now);
        if (estimate is null)
        {
            var previous = await db.QueueSnapshots.Where(x => x.ServiceAreaId == areaId)
                .OrderByDescending(x => x.CreatedAt).FirstOrDefaultAsync(ct);
            if (previous is not null && previous.Congestion != "Unknown")
            {
                db.QueueSnapshots.Add(new QueueSnapshot { ServiceAreaId = areaId, Congestion = "Unknown", ObservedAt = now });
                await db.SaveChangesAsync(ct);
            }
            await tx.CommitAsync(ct);
            return new(areaId, null, null, 0, "Unknown", null);
        }
        var minutes = await Predict(areaId, estimate.Count, ct);
        var last = await db.QueueSnapshots.Where(x => x.ServiceAreaId == areaId).OrderByDescending(x => x.CreatedAt).FirstOrDefaultAsync(ct);
        if (last is null || last.Congestion == "Unknown" || last.ObservedAt != estimate.ObservedAt || Math.Abs(last.Confidence - estimate.Confidence) > .05
            || Math.Abs(last.EstimatedCount - estimate.Count) > .05)
        {
            db.QueueSnapshots.Add(new QueueSnapshot { ServiceAreaId = areaId, EstimatedCount = estimate.Count,
                Confidence = estimate.Confidence, Congestion = estimate.Congestion, ObservedAt = estimate.ObservedAt });
        }
        if (minutes.HasValue)
        {
            var lastPrediction = await db.WaitPredictions.Where(x => x.ServiceAreaId == areaId)
                .OrderByDescending(x => x.CreatedAt).FirstOrDefaultAsync(ct);
            if (lastPrediction is null || Math.Abs(lastPrediction.Minutes - minutes.Value) > .05
                || Math.Abs(lastPrediction.QueueLength - estimate.Count) > .05)
                db.WaitPredictions.Add(new WaitPrediction { ServiceAreaId = areaId, Minutes = minutes.Value, QueueLength = estimate.Count });
        }
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return new(areaId, Math.Round(estimate.Count, 1), minutes, estimate.Confidence, estimate.Congestion, estimate.ObservedAt);
    }
}
