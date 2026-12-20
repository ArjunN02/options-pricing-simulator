namespace PricingModel.Application.Quotes;

public sealed record QuoteRequest(string Symbol, double SpotPrice, double StrikePrice, double Volatility,
    double RiskFreeRate, double TimeToMaturity, string OptionType, string Model,
    bool EnableHedging = false, string PositionSide = "Long", int NumberOfContracts = 1, int ContractMultiplier = 100);
