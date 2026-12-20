using Dapper;
using Npgsql;
using PricingModel.Application.Quotes;
using PricingModel.Domain.Entities;

namespace PricingModel.Infrastructure.Persistence;

public sealed class QuoteRepository(NpgsqlDataSource dataSource) : IQuoteRepository
{
    static QuoteRepository() => DefaultTypeMap.MatchNamesWithUnderscores = true;

    public async Task SavePricingAsync(PricingOutcome result)
    {
        const string sql = "CALL sp_save_pricing_result(@p_quote_id,@p_symbol,@p_spot_price,@p_strike_price,@p_volatility,@p_risk_free_rate,@p_time_to_maturity,@p_price,@p_model,@p_option_type,@p_position_side,@p_number_of_contracts,@p_contract_multiplier,@p_delta,@p_gamma,@p_timestamp)";
        await ExecuteProcedureAsync(sql, command =>
        {
            command.Parameters.AddWithValue("p_quote_id", result.QuoteId);
            command.Parameters.AddWithValue("p_symbol", result.Symbol);
            command.Parameters.AddWithValue("p_spot_price", result.SpotPrice!.Value);
            command.Parameters.AddWithValue("p_strike_price", result.StrikePrice!.Value);
            command.Parameters.AddWithValue("p_volatility", result.Volatility!.Value);
            command.Parameters.AddWithValue("p_risk_free_rate", result.RiskFreeRate!.Value);
            command.Parameters.AddWithValue("p_time_to_maturity", result.TimeToMaturity!.Value);
            command.Parameters.AddWithValue("p_price", result.Price);
            command.Parameters.AddWithValue("p_model", result.Model.ToString());
            command.Parameters.AddWithValue("p_option_type", result.OptionType.ToString());
            command.Parameters.AddWithValue("p_position_side", result.PositionSide.ToString());
            command.Parameters.AddWithValue("p_number_of_contracts", result.NumberOfContracts);
            command.Parameters.AddWithValue("p_contract_multiplier", result.ContractMultiplier);
            command.Parameters.AddWithValue("p_delta", (object?)result.Delta ?? DBNull.Value);
            command.Parameters.AddWithValue("p_gamma", (object?)result.Gamma ?? DBNull.Value);
            command.Parameters.AddWithValue("p_timestamp", result.Timestamp);
        });
    }

    public async Task SaveHedgeAsync(HedgeOutcome result)
    {
        const string sql = "CALL sp_save_hedge_result(@p_quote_id,@p_symbol,@p_model,@p_option_price,@p_option_delta,@p_position_side,@p_number_of_contracts,@p_contract_multiplier,@p_net_option_delta,@p_required_stock_hedge_quantity,@p_net_delta_after_hedging,@p_timestamp)";
        await ExecuteProcedureAsync(sql, command =>
        {
            command.Parameters.AddWithValue("p_quote_id", result.QuoteId);
            command.Parameters.AddWithValue("p_symbol", result.Symbol);
            command.Parameters.AddWithValue("p_model", result.Model.ToString());
            command.Parameters.AddWithValue("p_option_price", result.OptionPrice);
            command.Parameters.AddWithValue("p_option_delta", result.OptionDelta);
            command.Parameters.AddWithValue("p_position_side", result.PositionSide.ToString());
            command.Parameters.AddWithValue("p_number_of_contracts", result.NumberOfContracts);
            command.Parameters.AddWithValue("p_contract_multiplier", result.ContractMultiplier);
            command.Parameters.AddWithValue("p_net_option_delta", result.NetOptionDelta);
            command.Parameters.AddWithValue("p_required_stock_hedge_quantity", result.RequiredStockHedgeQuantity);
            command.Parameters.AddWithValue("p_net_delta_after_hedging", result.NetDeltaAfterHedging);
            command.Parameters.AddWithValue("p_timestamp", result.Timestamp);
        });
    }

    public async Task<HedgeOutcome?> GetHedgeByQuoteIdAsync(Guid quoteId)
    {
        const string sql = "SELECT quote_id, symbol, model, option_price, option_delta, position_side, number_of_contracts, contract_multiplier, net_option_delta, required_stock_hedge_quantity, net_delta_after_hedging, timestamp FROM fn_get_hedge_by_quote_id(@QuoteId)";
        await using var connection = await dataSource.OpenConnectionAsync();
        var row = await connection.QuerySingleOrDefaultAsync<HedgeRow>(sql, new { QuoteId = quoteId });
        return row?.ToOutcome();
    }

    public async Task<IReadOnlyList<PricingOutcome>> GetPricingHistoryAsync()
    {
        const string sql = "SELECT quote_id, symbol, price, model, timestamp, delta, gamma, option_type, position_side, number_of_contracts, contract_multiplier, spot_price, strike_price, volatility, risk_free_rate, time_to_maturity FROM fn_get_pricing_history()";
        await using var connection = await dataSource.OpenConnectionAsync();
        var rows = await connection.QueryAsync<PricingRow>(sql);
        return rows.Select(row => row.ToOutcome()).ToArray();
    }

    public async Task<IReadOnlyList<HedgeOutcome>> GetHedgeHistoryAsync()
    {
        const string sql = "SELECT quote_id, symbol, model, option_price, option_delta, position_side, number_of_contracts, contract_multiplier, net_option_delta, required_stock_hedge_quantity, net_delta_after_hedging, timestamp FROM fn_get_hedge_history()";
        await using var connection = await dataSource.OpenConnectionAsync();
        var rows = await connection.QueryAsync<HedgeRow>(sql);
        return rows.Select(row => row.ToOutcome()).ToArray();
    }

    private async Task ExecuteProcedureAsync(string sql, Action<NpgsqlCommand> addParameters)
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        addParameters(command);
        await command.ExecuteNonQueryAsync();
    }

    private sealed record PricingRow(Guid QuoteId, string Symbol, double Price, string Model, DateTimeOffset Timestamp,
        double? Delta, double? Gamma, string OptionType, string PositionSide, int NumberOfContracts, int ContractMultiplier,
        double? SpotPrice, double? StrikePrice, double? Volatility, double? RiskFreeRate, double? TimeToMaturity)
    {
        public PricingOutcome ToOutcome() => new(QuoteId, Symbol, Price, Enum.Parse<PricingModelType>(Model), Timestamp,
            Delta, Gamma, Enum.Parse<OptionType>(OptionType), Enum.Parse<PositionSide>(PositionSide), NumberOfContracts, ContractMultiplier,
            SpotPrice, StrikePrice, Volatility, RiskFreeRate, TimeToMaturity);
    }

    private sealed record HedgeRow(Guid QuoteId, string Symbol, string Model, double OptionPrice, double OptionDelta,
        string PositionSide, int NumberOfContracts, int ContractMultiplier, double NetOptionDelta,
        double RequiredStockHedgeQuantity, double NetDeltaAfterHedging, DateTimeOffset Timestamp)
    {
        public HedgeOutcome ToOutcome() => new(QuoteId, Symbol, Enum.Parse<PricingModelType>(Model), OptionPrice, OptionDelta,
            Enum.Parse<PositionSide>(PositionSide), NumberOfContracts, ContractMultiplier, NetOptionDelta,
            RequiredStockHedgeQuantity, NetDeltaAfterHedging, Timestamp);
    }
}
