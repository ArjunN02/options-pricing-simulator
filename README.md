# Pricing Model

A small options-pricing and delta-hedging demo with an ASP.NET Core API, PostgreSQL persistence, and a React UI.

## Architecture

- `backend/src/PricingModel.Domain` contains option data and the Black–Scholes, CRR binomial, and Delta-hedging calculations.
- `backend/src/PricingModel.Application` validates requests and coordinates pricing, optional hedging, and persistence.
- `backend/src/PricingModel.Infrastructure` uses Npgsql and Dapper to call PostgreSQL procedures and functions.
- `backend/src/PricingModel.WebApi` receives HTTP requests and registers application services.
- `frontend` is the React and Material UI client. Vite proxies `/api` requests to the Web API on port 5209.

## Models and assumptions

The app supports European calls and puts on a non-dividend-paying underlying. Market inputs are entered manually; no live market-data provider is connected.

- **Black–Scholes** calculates call and put prices, Delta, and Gamma. Volatility and the risk-free rate are annualized decimals (for example, `0.20` means 20%); maturity is in years. The rate is continuously compounded.
- **Binomial Tree** uses a 100-step Cox–Ross–Rubinstein tree and backward induction to price European calls and puts. It rejects inputs that produce a risk-neutral probability outside `[0, 1]`. It currently returns price only; Greeks and hedging are unavailable for this model.
- **Delta hedge** is optional and available only with Black–Scholes. It computes `net option Delta = position sign × contracts × multiplier × option Delta`, then `stock hedge quantity = -net option Delta`. Negative means short/sell shares; positive means long/buy shares.

The option price is quoted per underlying unit. Contract count and multiplier scale the Delta exposure, not the displayed option price. The hedge is a theoretical, instantaneous Delta-neutral position. The app does not execute trades or continuously rebalance a portfolio.

## Database setup

Use PostgreSQL and database name `pricing_model_db`.

For a new database, run `backend/database/01_create_database.sql` while connected to the default `postgres` database, then run `backend/database/02_schema_and_procedures.sql` while connected to `pricing_model_db`.

If the database was created using the earlier schema, run `backend/database/03_add_pricing_inputs.sql` against `pricing_model_db` to add the five original market inputs to `pricing_results` and update the save procedure. Existing rows keep `NULL` for inputs that were not stored before.

The API reads its connection string from `backend/src/PricingModel.WebApi/confidential.json`. Create that local file with this shape and use your PostgreSQL credentials:

```json
{
  "ConnectionStrings": {
    "PricingModel": "Host=localhost;Port=5432;Database=pricing_model_db;Username=YOUR_USERNAME;Password=YOUR_LOCAL_PASSWORD"
  }
}
```

The real file is gitignored and should not be committed.

The two existing tables are:

- `pricing_results` stores each quote, its market inputs, model, price, available Greeks, and timestamp.
- `hedging_log` stores optional Black–Scholes hedge results, linked to their pricing row by `quote_id`.

## Run locally

Start PostgreSQL first and apply the database scripts above.

```powershell
cd backend/src/PricingModel.WebApi
dotnet run
```

In another terminal:

```powershell
cd frontend
npm ci
npm run dev
```

Open the Vite URL printed in the frontend terminal. The API launch profile uses `http://localhost:5209`.

## Build checks

```powershell
dotnet build backend/PricingModel.sln -c Release
cd frontend
npm run lint
npm run build
```

This project is an educational simulator, not a trading or investment system.
