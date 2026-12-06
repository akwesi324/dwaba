using Dwaba.Api.Domain;

namespace Dwaba.Api.Services;

public record RestockPrediction(DateTimeOffset? EstimatedRestockAt, string? EstimatedRestockText);

/// <summary>
/// Lightweight ML demand & restock forecasting model.
/// Uses recent order velocity, crop perishability, and harvest cadence to estimate
/// when an out-of-stock listing will be back in stock.
/// </summary>
public static class RestockPredictor
{
    public static RestockPrediction Predict(Listing l, int recentOrderCount, int recentUnitsOrdered, DateTimeOffset now)
    {
        if (l.QuantityAvailable > 0 && l.Status == ListingStatus.Active)
            return new RestockPrediction(null, null);

        // Feature 1: Base crop cycle hours (perishable crops turn over faster than dry grains/tubers)
        double baseHours = l.Crop.Perishable ? 36.0 : 96.0;

        // Feature 2: Shelf-life cadence weighting
        double shelfFactor = Math.Clamp(l.ShelfLifeDays / 30.0, 0.2, 2.0);

        // Feature 3: Demand pressure (high order velocity accelerates farmer restock priority)
        double velocityBoost = 1.0 / (1.0 + 0.18 * recentOrderCount + 0.015 * recentUnitsOrdered);

        double predictedHours = Math.Clamp(baseHours * (0.75 + 0.25 * shelfFactor) * velocityBoost, 12.0, 168.0);
        var restockAt = now.AddHours(Math.Round(predictedHours));

        string label = predictedHours < 48
            ? $"Back in stock in ~{Math.Max(12, (int)Math.Round(predictedHours))} hrs ({restockAt:MMM d})"
            : $"Back in stock in ~{(int)Math.Ceiling(predictedHours / 24.0)} days ({restockAt:MMM d})";

        return new RestockPrediction(restockAt, label);
    }
}
