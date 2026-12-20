using PricingModel.Domain.Entities;

namespace PricingModel.Domain.Services;

public static class OptionPricing
{
    public static PricingOutcome Price(OptionQuote quote)
    {
        var id = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        return quote.Model switch
        {
            PricingModelType.BlackScholes => BlackScholes(quote, id, now),
            PricingModelType.BinomialTree => BinomialTree(quote, id, now),
            _ => throw new ArgumentException("Unsupported pricing model.")
        };
    }

    public static PricingOutcome BlackScholes(OptionQuote q, Guid? quoteId = null, DateTimeOffset? timestamp = null)
    {
        var rootT = Math.Sqrt(q.TimeToMaturity);
        var d1 = (Math.Log(q.SpotPrice / q.StrikePrice) + (q.RiskFreeRate + 0.5 * q.Volatility * q.Volatility) * q.TimeToMaturity) / (q.Volatility * rootT);
        var d2 = d1 - q.Volatility * rootT;
        var nD1 = Cdf(d1); var nD2 = Cdf(d2);
        var discount = Math.Exp(-q.RiskFreeRate * q.TimeToMaturity);
        var price = q.OptionType == OptionType.Call
            ? q.SpotPrice * nD1 - q.StrikePrice * discount * nD2
            : q.StrikePrice * discount * Cdf(-d2) - q.SpotPrice * Cdf(-d1);
        var delta = q.OptionType == OptionType.Call ? nD1 : nD1 - 1;
        var gamma = Pdf(d1) / (q.SpotPrice * q.Volatility * rootT);
        return new(quoteId ?? Guid.NewGuid(), q.Symbol, price, PricingModelType.BlackScholes, timestamp ?? DateTimeOffset.UtcNow,
            delta, gamma, q.OptionType, q.PositionSide, q.NumberOfContracts, q.ContractMultiplier,
            q.SpotPrice, q.StrikePrice, q.Volatility, q.RiskFreeRate, q.TimeToMaturity);
    }

    public static PricingOutcome BinomialTree(OptionQuote q, Guid? quoteId = null, DateTimeOffset? timestamp = null)
    {
        const int steps = 100;
        var dt = q.TimeToMaturity / steps;
        var up = Math.Exp(q.Volatility * Math.Sqrt(dt)); var down = 1 / up;
        var p = (Math.Exp(q.RiskFreeRate * dt) - down) / (up - down);
        if (!double.IsFinite(p) || p < 0 || p > 1)
            throw new ArgumentException("Inputs produce an invalid risk-neutral probability; it must be between 0 and 1.");
        var values = new double[steps + 1];
        for (var i = 0; i <= steps; i++)
        {
            var stock = q.SpotPrice * Math.Pow(up, steps - i) * Math.Pow(down, i);
            values[i] = q.OptionType == OptionType.Call ? Math.Max(stock - q.StrikePrice, 0) : Math.Max(q.StrikePrice - stock, 0);
        }
        for (var step = steps - 1; step >= 0; step--)
            for (var i = 0; i <= step; i++) values[i] = Math.Exp(-q.RiskFreeRate * dt) * (p * values[i] + (1 - p) * values[i + 1]);
        return new(quoteId ?? Guid.NewGuid(), q.Symbol, values[0], PricingModelType.BinomialTree, timestamp ?? DateTimeOffset.UtcNow,
            null, null, q.OptionType, q.PositionSide, q.NumberOfContracts, q.ContractMultiplier,
            q.SpotPrice, q.StrikePrice, q.Volatility, q.RiskFreeRate, q.TimeToMaturity);
    }

    private static double Pdf(double x) => Math.Exp(-0.5 * x * x) / Math.Sqrt(2 * Math.PI);
    // Abramowitz-Stegun approximation, accurate enough for standard option pricing.
    private static double Cdf(double x)
    {
        var sign = x < 0 ? -1 : 1; x = Math.Abs(x) / Math.Sqrt(2);
        var t = 1 / (1 + 0.3275911 * x);
        var erf = 1 - (((((1.061405429*t - 1.453152027)*t + 1.421413741)*t - 0.284496736)*t + 0.254829592)*t)*Math.Exp(-x*x);
        return 0.5 * (1 + sign * erf);
    }
}
