namespace PricingModel.Domain.Entities;

public enum OptionType { Call, Put }
public enum PricingModelType { BlackScholes, BinomialTree }
public enum PositionSide { Long, Short }

public sealed record OptionQuote(
    string Symbol,
    double SpotPrice,
    double StrikePrice,
    double Volatility,
    double RiskFreeRate,
    double TimeToMaturity,
    OptionType OptionType,
    PricingModelType Model,
    PositionSide PositionSide = PositionSide.Long,
    int NumberOfContracts = 1,
    int ContractMultiplier = 100,
    bool EnableHedging = false);

