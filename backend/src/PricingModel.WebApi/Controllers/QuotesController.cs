using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using PricingModel.Application.Quotes;
using PricingModel.Domain.Entities;

namespace PricingModel.WebApi.Controllers;

[ApiController]
[Route("api/quotes")]
public sealed class QuotesController(QuoteService quotes, IValidator<QuoteRequest> validator) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Price([FromBody] QuoteRequest request)
    {
        var validation = await validator.ValidateAsync(request);
        if (!validation.IsValid)
            return BadRequest(new { message = string.Join(" ", validation.Errors.Select(x => x.ErrorMessage)) });

        if (!Enum.TryParse<OptionType>(request.OptionType, true, out var optionType) ||
            !Enum.TryParse<PricingModelType>(request.Model, true, out var model))
            return BadRequest(new { message = "Option type or model is invalid." });
        try
        {
            var side = PositionSide.Long;
            var numberOfContracts = 1;
            var contractMultiplier = 100;
            if (request.EnableHedging)
            {
                if (!Enum.TryParse<PositionSide>(request.PositionSide, true, out side))
                    return BadRequest(new { message = "Position side must be Long or Short." });
                numberOfContracts = request.NumberOfContracts;
                contractMultiplier = request.ContractMultiplier;
            }
            var quote = new OptionQuote(request.Symbol, request.SpotPrice, request.StrikePrice, request.Volatility,
                request.RiskFreeRate, request.TimeToMaturity, optionType, model, side,
                numberOfContracts, contractMultiplier, request.EnableHedging);
            var result = await quotes.PriceAsync(quote);
            return Ok(new { pricing = result.Pricing, hedge = result.Hedge });
        }
        catch (ArgumentException ex) { return BadRequest(new { message = ex.Message }); }
    }

    [HttpGet("hedging-actions/quote/{quoteId:guid}")]
    public async Task<IActionResult> GetHedge(Guid quoteId)
    {
        var hedge = await quotes.GetHedgeAsync(quoteId);
        return hedge is null ? NotFound() : Ok(hedge);
    }

    [HttpGet("history/pricing")]
    public async Task<IActionResult> PricingHistory() => Ok(await quotes.GetPricingHistoryAsync());

    [HttpGet("hedging-actions")]
    public async Task<IActionResult> HedgeHistory() => Ok(await quotes.GetHedgeHistoryAsync());
}
