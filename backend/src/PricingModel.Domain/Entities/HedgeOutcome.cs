namespace PricingModel.Domain.Entities;

public sealed record HedgeOutcome(Guid QuoteId, string Symbol, PricingModelType Model, double OptionPrice,
    double OptionDelta, PositionSide PositionSide, int NumberOfContracts, int ContractMultiplier,
    double NetOptionDelta, double RequiredStockHedgeQuantity, double NetDeltaAfterHedging,
    DateTimeOffset Timestamp);
