using FluentValidation;
using PricingModel.Application.Quotes;
using PricingModel.Domain.Entities;

namespace PricingModel.Application.FluentValidation;

public sealed class QuoteRequestValidator : AbstractValidator<QuoteRequest>
{
    public QuoteRequestValidator()
    {
        RuleFor(x => x.Symbol).NotEmpty().WithMessage("Symbol must not be blank.");
        RuleFor(x => x.SpotPrice).Must(x => double.IsFinite(x) && x > 0).WithMessage("Spot price must be greater than zero.");
        RuleFor(x => x.StrikePrice).Must(x => double.IsFinite(x) && x > 0).WithMessage("Strike price must be greater than zero.");
        RuleFor(x => x.Volatility).Must(x => double.IsFinite(x) && x > 0).WithMessage("Volatility must be greater than zero.");
        RuleFor(x => x.RiskFreeRate).Must(double.IsFinite).WithMessage("Risk-free rate must be finite.");
        RuleFor(x => x.TimeToMaturity).Must(x => double.IsFinite(x) && x > 0).WithMessage("Time to maturity must be greater than zero.");
        RuleFor(x => x.OptionType).Must(IsValid<OptionType>).WithMessage("Option type must be Call or Put.");
        RuleFor(x => x.Model).Must(IsValid<PricingModelType>).WithMessage("Model must be BlackScholes or BinomialTree.");
        When(x => x.EnableHedging, () =>
        {
            RuleFor(x => x.Model).Must(x => Enum.TryParse<PricingModelType>(x, true, out var value) && value == PricingModelType.BlackScholes)
                .WithMessage("Delta hedging is available only for Black-Scholes.");
            RuleFor(x => x.PositionSide).Must(IsValid<PositionSide>).WithMessage("Position side must be Long or Short.");
            RuleFor(x => x.NumberOfContracts).GreaterThan(0).WithMessage("Number of contracts must be positive.");
            RuleFor(x => x.ContractMultiplier).GreaterThan(0).WithMessage("Contract multiplier must be positive.");
        });
    }

    private static bool IsValid<TEnum>(string value) where TEnum : struct, Enum =>
        Enum.TryParse<TEnum>(value, true, out var parsed) && Enum.IsDefined(parsed);
}
