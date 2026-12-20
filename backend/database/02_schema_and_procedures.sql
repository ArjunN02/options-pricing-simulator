-- Connect to pricing_model_db before running this file.
-- psql -U postgres -d pricing_model_db -f 02_schema_and_procedures.sql

CREATE TABLE IF NOT EXISTS pricing_results (
    quote_id UUID PRIMARY KEY,
    symbol TEXT NOT NULL,
    spot_price DOUBLE PRECISION NOT NULL,
    strike_price DOUBLE PRECISION NOT NULL,
    volatility DOUBLE PRECISION NOT NULL,
    risk_free_rate DOUBLE PRECISION NOT NULL,
    time_to_maturity DOUBLE PRECISION NOT NULL,
    price DOUBLE PRECISION NOT NULL,
    model TEXT NOT NULL CHECK (model IN ('BlackScholes', 'BinomialTree')),
    option_type TEXT NOT NULL CHECK (option_type IN ('Call', 'Put')),
    position_side TEXT NOT NULL CHECK (position_side IN ('Long', 'Short')),
    number_of_contracts INTEGER NOT NULL CHECK (number_of_contracts > 0),
    contract_multiplier INTEGER NOT NULL CHECK (contract_multiplier > 0),
    delta DOUBLE PRECISION NULL,
    gamma DOUBLE PRECISION NULL,
    timestamp TIMESTAMPTZ NOT NULL
);

CREATE TABLE IF NOT EXISTS hedging_log (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    quote_id UUID NOT NULL UNIQUE REFERENCES pricing_results(quote_id),
    symbol TEXT NOT NULL,
    model TEXT NOT NULL CHECK (model = 'BlackScholes'),
    option_price DOUBLE PRECISION NOT NULL,
    option_delta DOUBLE PRECISION NOT NULL,
    position_side TEXT NOT NULL CHECK (position_side IN ('Long', 'Short')),
    number_of_contracts INTEGER NOT NULL CHECK (number_of_contracts > 0),
    contract_multiplier INTEGER NOT NULL CHECK (contract_multiplier > 0),
    net_option_delta DOUBLE PRECISION NOT NULL,
    required_stock_hedge_quantity DOUBLE PRECISION NOT NULL,
    net_delta_after_hedging DOUBLE PRECISION NOT NULL,
    timestamp TIMESTAMPTZ NOT NULL
);

CREATE INDEX IF NOT EXISTS ix_pricing_results_timestamp ON pricing_results(timestamp DESC);
CREATE INDEX IF NOT EXISTS ix_hedging_log_timestamp ON hedging_log(timestamp DESC);

CREATE OR REPLACE PROCEDURE sp_save_pricing_result(
    IN p_quote_id UUID, IN p_symbol TEXT, IN p_spot_price DOUBLE PRECISION,
    IN p_strike_price DOUBLE PRECISION, IN p_volatility DOUBLE PRECISION,
    IN p_risk_free_rate DOUBLE PRECISION, IN p_time_to_maturity DOUBLE PRECISION,
    IN p_price DOUBLE PRECISION,
    IN p_model TEXT, IN p_option_type TEXT, IN p_position_side TEXT,
    IN p_number_of_contracts INTEGER, IN p_contract_multiplier INTEGER,
    IN p_delta DOUBLE PRECISION, IN p_gamma DOUBLE PRECISION, IN p_timestamp TIMESTAMPTZ)
LANGUAGE SQL AS $$
    INSERT INTO pricing_results (quote_id, symbol, spot_price, strike_price, volatility,
        risk_free_rate, time_to_maturity, price, model, option_type, position_side,
        number_of_contracts, contract_multiplier, delta, gamma, timestamp)
    VALUES (p_quote_id, p_symbol, p_spot_price, p_strike_price, p_volatility,
        p_risk_free_rate, p_time_to_maturity, p_price, p_model, p_option_type, p_position_side,
        p_number_of_contracts, p_contract_multiplier, p_delta, p_gamma, p_timestamp)
    ON CONFLICT (quote_id) DO NOTHING;
$$;

CREATE OR REPLACE PROCEDURE sp_save_hedge_result(
    IN p_quote_id UUID, IN p_symbol TEXT, IN p_model TEXT, IN p_option_price DOUBLE PRECISION,
    IN p_option_delta DOUBLE PRECISION, IN p_position_side TEXT,
    IN p_number_of_contracts INTEGER, IN p_contract_multiplier INTEGER,
    IN p_net_option_delta DOUBLE PRECISION, IN p_required_stock_hedge_quantity DOUBLE PRECISION,
    IN p_net_delta_after_hedging DOUBLE PRECISION, IN p_timestamp TIMESTAMPTZ)
LANGUAGE SQL AS $$
    INSERT INTO hedging_log (quote_id, symbol, model, option_price, option_delta, position_side,
        number_of_contracts, contract_multiplier, net_option_delta,
        required_stock_hedge_quantity, net_delta_after_hedging, timestamp)
    VALUES (p_quote_id, p_symbol, p_model, p_option_price, p_option_delta, p_position_side,
        p_number_of_contracts, p_contract_multiplier, p_net_option_delta,
        p_required_stock_hedge_quantity, p_net_delta_after_hedging, p_timestamp)
    ON CONFLICT (quote_id) DO NOTHING;
$$;

-- Read-only SQL functions let the API call the database using parameterized SELECTs.
CREATE OR REPLACE FUNCTION fn_get_hedge_by_quote_id(p_quote_id UUID)
RETURNS SETOF hedging_log LANGUAGE SQL STABLE AS $$
    SELECT * FROM hedging_log WHERE quote_id = p_quote_id;
$$;
CREATE OR REPLACE FUNCTION fn_get_pricing_history()
RETURNS SETOF pricing_results LANGUAGE SQL STABLE AS $$
    SELECT * FROM pricing_results ORDER BY timestamp DESC LIMIT 100;
$$;
CREATE OR REPLACE FUNCTION fn_get_hedge_history()
RETURNS SETOF hedging_log LANGUAGE SQL STABLE AS $$
    SELECT * FROM hedging_log ORDER BY timestamp DESC LIMIT 100;
$$;
