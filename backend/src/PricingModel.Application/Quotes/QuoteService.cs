using PricingModel.Domain.Entities;
using PricingModel.Domain.Services;

namespace PricingModel.Application.Quotes;

public sealed class QuoteService(IQuoteRepository repository)
{
    public async Task<(PricingOutcome Pricing, HedgeOutcome? Hedge)> PriceAsync(OptionQuote quote)
    {
        var pricing = OptionPricing.Price(quote);
        await repository.SavePricingAsync(pricing);

        HedgeOutcome? hedge = null;
        if (quote.EnableHedging && pricing.Model == PricingModelType.BlackScholes)
        {
            hedge = DeltaHedging.Calculate(pricing);
            await repository.SaveHedgeAsync(hedge);
        }
        return (pricing, hedge);
    }

    public Task<HedgeOutcome?> GetHedgeAsync(Guid quoteId) => repository.GetHedgeByQuoteIdAsync(quoteId);

    public Task<IReadOnlyList<PricingOutcome>> GetPricingHistoryAsync() => repository.GetPricingHistoryAsync();

    public Task<IReadOnlyList<HedgeOutcome>> GetHedgeHistoryAsync() => repository.GetHedgeHistoryAsync();
}
