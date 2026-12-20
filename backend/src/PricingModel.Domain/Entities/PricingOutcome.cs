namespace PricingModel.Domain.Entities;

public sealed record PricingOutcome(Guid QuoteId, string Symbol, double Price, PricingModelType Model,
    DateTimeOffset Timestamp, double? Delta, double? Gamma, OptionType OptionType,
    PositionSide PositionSide, int NumberOfContracts, int ContractMultiplier,
    double? SpotPrice, double? StrikePrice, double? Volatility, double? RiskFreeRate, double? TimeToMaturity);
