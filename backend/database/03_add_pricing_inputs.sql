-- Run this against an existing pricing_model_db before starting the updated API.
-- Historical rows keep NULL for inputs that were not previously stored.
ALTER TABLE pricing_results ADD COLUMN IF NOT EXISTS spot_price DOUBLE PRECISION;
ALTER TABLE pricing_results ADD COLUMN IF NOT EXISTS strike_price DOUBLE PRECISION;
ALTER TABLE pricing_results ADD COLUMN IF NOT EXISTS volatility DOUBLE PRECISION;
ALTER TABLE pricing_results ADD COLUMN IF NOT EXISTS risk_free_rate DOUBLE PRECISION;
ALTER TABLE pricing_results ADD COLUMN IF NOT EXISTS time_to_maturity DOUBLE PRECISION;

DROP PROCEDURE IF EXISTS sp_save_pricing_result(
    UUID, TEXT, DOUBLE PRECISION, TEXT, TEXT, TEXT, INTEGER, INTEGER,
    DOUBLE PRECISION, DOUBLE PRECISION, TIMESTAMPTZ);

CREATE OR REPLACE PROCEDURE sp_save_pricing_result(
    IN p_quote_id UUID, IN p_symbol TEXT, IN p_spot_price DOUBLE PRECISION,
    IN p_strike_price DOUBLE PRECISION, IN p_volatility DOUBLE PRECISION,
    IN p_risk_free_rate DOUBLE PRECISION, IN p_time_to_maturity DOUBLE PRECISION,
    IN p_price DOUBLE PRECISION, IN p_model TEXT, IN p_option_type TEXT,
    IN p_position_side TEXT, IN p_number_of_contracts INTEGER,
    IN p_contract_multiplier INTEGER, IN p_delta DOUBLE PRECISION,
    IN p_gamma DOUBLE PRECISION, IN p_timestamp TIMESTAMPTZ)
LANGUAGE SQL AS $$
    INSERT INTO pricing_results (quote_id, symbol, spot_price, strike_price, volatility,
        risk_free_rate, time_to_maturity, price, model, option_type, position_side,
        number_of_contracts, contract_multiplier, delta, gamma, timestamp)
    VALUES (p_quote_id, p_symbol, p_spot_price, p_strike_price, p_volatility,
        p_risk_free_rate, p_time_to_maturity, p_price, p_model, p_option_type,
        p_position_side, p_number_of_contracts, p_contract_multiplier, p_delta,
        p_gamma, p_timestamp)
    ON CONFLICT (quote_id) DO NOTHING;
$$;
