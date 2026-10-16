using SupplyGuard.Core;
using Xunit;

namespace SupplyGuard.Core.Tests;

public sealed class SupplyForecastingTests
{
    private static readonly DateTimeOffset AsOf = new(2026, 10, 16, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void EveryMedicineHasSixMonthsHistoryAndSixMonthsForecast()
    {
        foreach (var medicine in MedicineCatalog.All)
        {
            var result = SupplyForecasting.CreateSynthetic(medicine, AsOf);
            Assert.Equal(26, result.History.Count);
            Assert.Equal(26, result.Forecast.Count);
            Assert.Equal(AsOf, result.History[^1].WeekEnding);
            Assert.All(result.History, week => Assert.True(week.WeekEnding <= AsOf));
            Assert.Equal(AsOf.AddDays(7), result.Forecast[0].WeekEnding);
            Assert.Equal(AsOf.AddDays(182), result.Forecast[^1].WeekEnding);
            Assert.Equal(new[] { 6, 8 }, result.Backtests.Select(test => test.HorizonWeeks));
            Assert.All(result.Backtests, test => Assert.True(test.Origins >= 7));
            Assert.Equal(result.Forecast, SupplyForecasting.CreateSynthetic(medicine, AsOf).Forecast);
            Assert.Contains("not a calibrated probability", result.Limitations);
        }
    }

    [Fact]
    public void StockProjectionConservesUnitsAndOrdersStressBounds()
    {
        foreach (var medicine in MedicineCatalog.All)
        {
            var result = SupplyForecasting.CreateSynthetic(medicine, AsOf);
            decimal stock = medicine.OnHand, low = stock, high = stock;
            foreach (var week in result.Forecast)
            {
                stock += week.PlannedReceipts - week.Demand;
                low += week.PlannedReceipts - week.DemandHigh;
                high += week.PlannedReceipts - week.DemandLow;
                Assert.InRange(Math.Abs(stock - week.NetStock), 0m, 0.15m);
                Assert.InRange(Math.Abs(low - week.StockLow), 0m, 0.15m);
                Assert.InRange(Math.Abs(high - week.StockHigh), 0m, 0.15m);
                Assert.True(week.DemandLow >= 0 && week.DemandLow <= week.Demand && week.Demand <= week.DemandHigh);
                Assert.True(week.StockLow <= week.NetStock && week.NetStock <= week.StockHigh);
            }
        }
    }

    [Fact]
    public void SyntheticPortfolioContainsSixToEightWeekWarningsWithoutChangingCurrentStock()
    {
        var firstShortages = MedicineCatalog.All.Select(medicine =>
            SupplyForecasting.CreateSynthetic(medicine, AsOf).Forecast.FirstOrDefault(week => week.NetStock <= 0)?.Week).ToArray();
        Assert.Contains(firstShortages, week => week is >= 6 and <= 8);
        Assert.True(firstShortages.Distinct().Count() > 1);
        Assert.Equal(160, MedicineCatalog.Get("MED-1042").OnHand);
    }

    [Theory]
    [InlineData(6)]
    [InlineData(8)]
    public void RollingOriginFitLearnsTrendAndBeatsLastValueBaseline(int horizon)
    {
        var values = Enumerable.Range(0, 26).Select(i => 100m + i * 5m).ToArray();
        var result = SupplyForecasting.Backtest(values, horizon);
        Assert.Equal(0m, result.ModelWape);
        Assert.True(result.BaselineWape > 0);
        Assert.Equal(26 - horizon - 11, result.Origins);
    }

    [Fact]
    public void BacktestRejectsInsufficientHistoryAndInvalidDemand()
    {
        Assert.Throws<ArgumentException>(() => SupplyForecasting.Backtest(new[] { 1m, 2m }, 8));
        Assert.Throws<ArgumentException>(() => SupplyForecasting.Backtest(Enumerable.Repeat(0m, 26).ToArray(), 8));
        Assert.Throws<ArgumentException>(() => SupplyForecasting.Backtest(Enumerable.Repeat(-1m, 26).ToArray(), 8));
    }
}
