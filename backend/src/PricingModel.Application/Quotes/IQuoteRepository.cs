using PricingModel.Domain.Entities;

namespace PricingModel.Application.Quotes;

public interface IQuoteRepository
{
    Task SavePricingAsync(PricingOutcome result);
    Task SaveHedgeAsync(HedgeOutcome result);
    Task<HedgeOutcome?> GetHedgeByQuoteIdAsync(Guid quoteId);
    Task<IReadOnlyList<PricingOutcome>> GetPricingHistoryAsync();
    Task<IReadOnlyList<HedgeOutcome>> GetHedgeHistoryAsync();
}
