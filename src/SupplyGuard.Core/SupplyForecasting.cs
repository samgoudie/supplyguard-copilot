namespace SupplyGuard.Core;

public static class SupplyForecasting
{
    public const int HistoryWeeks = 26;
    public const int ForecastWeeks = 26;

    public static SupplyOutlook CreateSynthetic(MedicineCatalog.Entry medicine, DateTimeOffset asOf)
    {
        var index = MedicineCatalog.All.ToList().FindIndex(item => item.Id == medicine.Id);
        if (index < 0) throw new ArgumentException("Medicine must belong to the synthetic catalogue.", nameof(medicine));
        var weekly = medicine.DailyDemand * 7m;
        var history = Enumerable.Range(0, HistoryWeeks).Select(i =>
        {
            var growth = 0.006m + index * 0.001m;
            var noise = ((i * 7 + index * 3) % 11 - 5) * 0.008m;
            var demand = Math.Round(weekly * (1m + (i - 25) * growth + noise), 2);
            return new DemandHistoryWeek(asOf.AddDays(-7 * (25 - i)), demand,
                (int)Math.Round(demand * (i % 7 == 0 ? 0.85m : 1.03m)), 7 + (i + index) % 4);
        }).ToArray();
        var values = history.Select(item => item.Demand).ToArray();
        var model = Fit(values);
        var backtests = new[] { 6, 8 }.Select(horizon => Backtest(values, horizon)).ToArray();
        var forecast = new List<SupplyForecastWeek>();
        decimal stock = medicine.OnHand, stockLow = stock, stockHigh = stock;
        // The delivery interruption is an explicit synthetic scenario, not a model-discovered supplier event.
        var disruptionWeek = 6 + index;
        for (var week = 1; week <= ForecastWeeks; week++)
        {
            var demand = Math.Max(0, model.Intercept + model.Slope * (HistoryWeeks + week - 1));
            var spread = 1.96m * model.ResidualScale * (decimal)Math.Sqrt(
                1d + 1d / HistoryWeeks + Math.Pow(HistoryWeeks + week - 1 - 12.5, 2) / model.SumSquares);
            var low = Math.Max(0, demand - spread);
            var high = demand + spread;
            var receipts = week >= disruptionWeek && week < disruptionWeek + 3
                ? 0 : (int)Math.Ceiling(weekly * 1.20m);
            stock += receipts - demand;
            stockLow += receipts - high;
            stockHigh += receipts - low;
            forecast.Add(new SupplyForecastWeek(week, asOf.AddDays(7 * week), Math.Round(demand, 2),
                Math.Round(low, 2), Math.Round(high, 2), receipts, Math.Round(stock, 2),
                Math.Round(stockLow, 2), Math.Round(stockHigh, 2)));
        }
        return new SupplyOutlook("Fitted linear demand regression + planned-delivery stock balance", asOf,
            history, forecast, backtests, Math.Round(model.Slope, 2),
            "Synthetic weekly data; 26 observations only. Linear trend is learned from history; supplier interruptions are scripted. " +
            "Demand range uses a regression residual approximation; stock range is a cumulative stress envelope, not a calibrated probability. " +
            "Weekly totals can miss within-week shortages. Assumes planned deliveries arrive in their listed week; no seasonality, " +
            "substitutions or clinical prediction. Six-to-eight-week detection is not guaranteed.");
    }

    public static ForecastBacktest Backtest(IReadOnlyList<decimal> values, int horizon)
    {
        if (horizon < 1 || values.Count < 12 + horizon)
            throw new ArgumentException("Backtesting needs at least 12 training weeks plus the requested horizon.");
        decimal modelError = 0, baselineError = 0, actualTotal = 0;
        var origins = 0;
        for (var count = 12; count + horizon <= values.Count; count++)
        {
            var model = Fit(values.Take(count).ToArray());
            var actual = values[count + horizon - 1];
            var predicted = Math.Max(0, model.Intercept + model.Slope * (count + horizon - 1));
            modelError += Math.Abs(actual - predicted);
            baselineError += Math.Abs(actual - values[count - 1]);
            actualTotal += Math.Abs(actual);
            origins++;
        }
        if (actualTotal == 0) throw new ArgumentException("Backtest actual demand must have a positive total.");
        return new ForecastBacktest(horizon, origins, Math.Round(100 * modelError / actualTotal, 2),
            Math.Round(100 * baselineError / actualTotal, 2));
    }

    private static (decimal Intercept, decimal Slope, decimal ResidualScale, double SumSquares) Fit(IReadOnlyList<decimal> values)
    {
        if (values.Count < 3 || values.Any(value => value < 0))
            throw new ArgumentException("Demand fitting requires at least three non-negative observations.");
        var centre = (values.Count - 1) / 2m;
        var mean = values.Average();
        decimal xx = 0, xy = 0;
        for (var i = 0; i < values.Count; i++)
        {
            xx += (i - centre) * (i - centre);
            xy += (i - centre) * (values[i] - mean);
        }
        var slope = xy / xx;
        var intercept = mean - slope * centre;
        var residuals = values.Select((value, i) => value - intercept - slope * i).ToArray();
        var scale = (decimal)Math.Sqrt((double)(residuals.Sum(value => value * value) / (values.Count - 2)));
        return (intercept, slope, scale, (double)xx);
    }
}
