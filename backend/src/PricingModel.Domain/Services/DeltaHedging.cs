using PricingModel.Domain.Entities;

namespace PricingModel.Domain.Services;

public static class DeltaHedging
{
    public static HedgeOutcome Calculate(PricingOutcome result)
    {
        if (result.Model != PricingModelType.BlackScholes || result.Delta is null)
            throw new ArgumentException("Delta hedging requires Black-Scholes Greeks.");

        var positionSign = result.PositionSide == PositionSide.Long ? 1.0 : -1.0;
        var netOptionDelta = positionSign * result.NumberOfContracts * result.ContractMultiplier * result.Delta.Value;
        var stockHedgeQuantity = -netOptionDelta;

        return new HedgeOutcome(result.QuoteId, result.Symbol, result.Model, result.Price, result.Delta.Value,
            result.PositionSide, result.NumberOfContracts, result.ContractMultiplier, netOptionDelta,
            stockHedgeQuantity, netOptionDelta + stockHedgeQuantity, DateTimeOffset.UtcNow);
    }
}
