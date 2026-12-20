import React, { useState } from "react";
import {
  Alert,
  Box,
  Button,
  CircularProgress,
  Container,
  Divider,
  FormControl,
  FormControlLabel,
  InputLabel,
  MenuItem,
  Paper,
  Select,
  Switch,
  TextField,
  Typography,
} from "@mui/material";

const models = ["BlackScholes", "BinomialTree"];
const exportFormats = ["csv", "json"];
const API_URL = "/api/quotes";
const modelName = (value) => value === 0 ? "BlackScholes" : value === 1 ? "BinomialTree" : value;

function Metric({ label, value, emphasis = false }) {
  return (
    <Box sx={{ minWidth: 0, p: 1.5, borderRadius: 2, bgcolor: "#f7f9fc" }}>
      <Typography variant="caption" color="text.secondary" display="block">
        {label}
      </Typography>
      <Typography
        variant={emphasis ? "h6" : "body1"}
        fontWeight={emphasis ? 700 : 600}
        sx={{ overflowWrap: "anywhere", color: emphasis ? "primary.main" : "text.primary" }}
      >
        {value}
      </Typography>
    </Box>
  );
}

export default function App() {
  const [symbol, setSymbol] = useState("");
  const [spotPrice, setSpotPrice] = useState("");
  const [strikePrice, setStrikePrice] = useState("");
  const [volatility, setVolatility] = useState("");
  const [riskFreeRate, setRiskFreeRate] = useState("");
  const [timeToMaturity, setTimeToMaturity] = useState("");
  const [optionType, setOptionType] = useState("Call");
  const [model, setModel] = useState(models[0]);
  const [enableHedging, setEnableHedging] = useState(false);
  const [positionSide, setPositionSide] = useState("Long");
  const [numberOfContracts, setNumberOfContracts] = useState("1");
  const [contractMultiplier, setContractMultiplier] = useState("100");
  const [exportFormat, setExportFormat] = useState("");
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState("");
  const [pricing, setPricing] = useState(null);
  const [hedge, setHedge] = useState(null);

  const fetchData = async (event) => {
    event.preventDefault();
    setLoading(true);
    setError("");
    setPricing(null);
    setHedge(null);

    try {
      const response = await fetch(API_URL, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({
          symbol,
          spotPrice: Number(spotPrice),
          strikePrice: Number(strikePrice),
          volatility: Number(volatility),
          riskFreeRate: Number(riskFreeRate),
          timeToMaturity: Number(timeToMaturity),
          optionType,
          model,
          enableHedging,
          ...(enableHedging ? {
            positionSide,
            numberOfContracts: Number(numberOfContracts),
            contractMultiplier: Number(contractMultiplier),
          } : {}),
        }),
      });
      const data = await response.json().catch(() => ({}));
      if (!response.ok) throw new Error(data.message ?? "Pricing request failed.");
      setPricing(data.pricing);
      setHedge(data.hedge);
    } catch (requestError) {
      setError(requestError.message || "Could not connect to the pricing API.");
    } finally {
      setLoading(false);
    }
  };

  const handleExport = () => {
    if (!pricing) return;
    const content = exportFormat === "json"
      ? JSON.stringify({ pricing, hedge }, null, 2)
      : [
          ["Result", "Symbol", "Option price", "Model", "Option delta", "Position side", "Contracts", "Multiplier", "Net option delta", "Stock hedge quantity", "Net delta after hedging", "Timestamp"],
          ["Pricing", pricing.symbol, pricing.price, pricing.model, pricing.delta ?? "N/A", pricing.positionSide, pricing.numberOfContracts, pricing.contractMultiplier, "", "", "", pricing.timestamp],
          ...(hedge ? [["Hedge", hedge.symbol, hedge.optionPrice, hedge.model, hedge.optionDelta, hedge.positionSide, hedge.numberOfContracts, hedge.contractMultiplier, hedge.netOptionDelta, hedge.requiredStockHedgeQuantity, hedge.netDeltaAfterHedging, hedge.timestamp]] : []),
        ].map((row) => row.map((cell) => `"${String(cell ?? "").replaceAll('"', '""')}"`).join(",")).join("\n");

    const blob = new Blob([content], { type: exportFormat === "json" ? "application/json" : "text/csv" });
    const url = window.URL.createObjectURL(blob);
    const link = document.createElement("a");
    link.href = url;
    link.download = `pricing_and_hedging_export.${exportFormat}`;
    link.click();
    window.URL.revokeObjectURL(url);
  };

  const numericField = {
    type: "number",
    required: true,
    fullWidth: true,
    slotProps: { htmlInput: { step: "any" } },
  };
  const fieldGrid = {
    display: "grid",
    gridTemplateColumns: { xs: "1fr", sm: "repeat(2, minmax(0, 1fr))", lg: "repeat(3, minmax(0, 1fr))" },
    gap: 2,
  };

  return (
    <Box sx={{ minHeight: "100vh", bgcolor: "#f3f6fb", py: { xs: 3, md: 6 } }}>
      <Container maxWidth="lg">
        <Box sx={{ mb: 3 }}>
          <Typography variant="overline" color="primary.main" fontWeight={700} letterSpacing={1.2}>
            Options analytics
          </Typography>
          <Typography variant="h4" fontWeight={750} sx={{ letterSpacing: -0.5 }}>
            Option pricing &amp; delta hedge
          </Typography>
          <Typography color="text.secondary" sx={{ mt: 0.75 }}>
            Enter contract assumptions to price a European option and calculate its stock hedge.
          </Typography>
        </Box>

        <Paper component="form" onSubmit={fetchData} elevation={0} sx={{ p: { xs: 2, sm: 3 }, border: "1px solid #e2e8f0", borderRadius: 3, mb: 3 }}>
          <Typography variant="h6" fontWeight={700}>Quote inputs</Typography>
          <Typography variant="body2" color="text.secondary" sx={{ mb: 2.5 }}>
            Required fields are marked with *. Volatility and rates use decimal values, such as 0.20 and 0.05.
          </Typography>

          <Box sx={fieldGrid}>
            <TextField label="Symbol" value={symbol} onChange={(e) => setSymbol(e.target.value)} placeholder="AAPL" required fullWidth />
            <TextField label="Spot price" value={spotPrice} onChange={(e) => setSpotPrice(e.target.value)} {...numericField} />
            <TextField label="Strike price" value={strikePrice} onChange={(e) => setStrikePrice(e.target.value)} {...numericField} />
            <TextField label="Volatility" value={volatility} onChange={(e) => setVolatility(e.target.value)} {...numericField} />
            <TextField label="Risk-free rate" value={riskFreeRate} onChange={(e) => setRiskFreeRate(e.target.value)} {...numericField} />
            <TextField label="Maturity (years)" value={timeToMaturity} onChange={(e) => setTimeToMaturity(e.target.value)} {...numericField} />
          </Box>

          <Divider sx={{ my: 3 }} />
          <Typography variant="subtitle2" fontWeight={700} sx={{ mb: 1.5 }}>Contract and model</Typography>
          <Box sx={fieldGrid}>
            <FormControl required fullWidth>
              <InputLabel>Option type</InputLabel>
              <Select value={optionType} label="Option type" onChange={(e) => setOptionType(e.target.value)}>
                <MenuItem value="Call">Call</MenuItem><MenuItem value="Put">Put</MenuItem>
              </Select>
            </FormControl>
            <FormControl required fullWidth>
              <InputLabel>Pricing model</InputLabel>
              <Select value={model} label="Pricing model" onChange={(e) => {
                setModel(e.target.value);
                if (e.target.value !== "BlackScholes") setEnableHedging(false);
              }}>
                {models.map((item) => <MenuItem key={item} value={item}>{item}</MenuItem>)}
              </Select>
            </FormControl>
          </Box>

          <Box sx={{ mt: 2, p: 2, border: "1px solid #e2e8f0", borderRadius: 2, bgcolor: "#fafbfd" }}>
            <FormControlLabel
              control={<Switch checked={enableHedging} disabled={model !== "BlackScholes"} onChange={(e) => setEnableHedging(e.target.checked)} />}
              label={<Typography fontWeight={650}>Enable hedging <Typography component="span" color="text.secondary" fontWeight={400}>(optional)</Typography></Typography>}
            />
            <Typography variant="body2" color="text.secondary">
              {model === "BlackScholes"
                ? "When enabled, choose a position and contract size to calculate the stock hedge."
                : "Hedging is available only with Black-Scholes pricing."}
            </Typography>
            {enableHedging && model === "BlackScholes" && (
              <Box sx={{ ...fieldGrid, mt: 2 }}>
                <FormControl required fullWidth>
                  <InputLabel>Position side</InputLabel>
                  <Select value={positionSide} label="Position side" onChange={(e) => setPositionSide(e.target.value)}>
                    <MenuItem value="Long">Long</MenuItem><MenuItem value="Short">Short</MenuItem>
                  </Select>
                </FormControl>
                <TextField label="Number of contracts" value={numberOfContracts} onChange={(e) => setNumberOfContracts(e.target.value)} {...numericField} />
                <TextField label="Contract multiplier" value={contractMultiplier} onChange={(e) => setContractMultiplier(e.target.value)} {...numericField} />
              </Box>
            )}
          </Box>

          <Box sx={{ display: "flex", justifyContent: "flex-end", mt: 2.5 }}>
            <Button type="submit" variant="contained" size="large" disabled={loading} sx={{ minWidth: 160, borderRadius: 2, textTransform: "none", fontWeight: 700 }}>
              {loading ? <CircularProgress size={23} color="inherit" /> : "Calculate quote"}
            </Button>
          </Box>
        </Paper>

        {error && <Alert severity="error" sx={{ mb: 2 }}>{error}</Alert>}
        {modelName(pricing?.model) === "BinomialTree" && (
          <Alert severity="info" sx={{ mb: 2 }}>
            Binomial Tree currently calculates the option price only. It does not calculate Delta or Gamma, so Delta hedging is unavailable for this model.
          </Alert>
        )}

        <Paper elevation={0} sx={{ p: { xs: 2, sm: 3 }, border: "1px solid #e2e8f0", borderRadius: 3, mb: 2.5 }}>
          <Box sx={{ display: "flex", alignItems: "center", justifyContent: "space-between", gap: 2, mb: 2 }}>
            <Box>
              <Typography variant="h6" fontWeight={700}>Pricing result</Typography>
              <Typography variant="body2" color="text.secondary">Price and available Greeks for this quote</Typography>
            </Box>
            <Box sx={{ display: "flex", alignItems: "center", gap: 1 }}>
              <FormControl size="small" sx={{ minWidth: 100 }}>
                <InputLabel>Export</InputLabel>
                <Select value={exportFormat} label="Export" onChange={(e) => setExportFormat(e.target.value)}>
                  {exportFormats.map((item) => <MenuItem key={item} value={item}>{item.toUpperCase()}</MenuItem>)}
                </Select>
              </FormControl>
              <Button variant="outlined" onClick={handleExport} disabled={!pricing || !exportFormat} sx={{ textTransform: "none" }}>Export</Button>
            </Box>
          </Box>
          {pricing ? (
            <Box sx={{ display: "grid", gridTemplateColumns: { xs: "repeat(2, minmax(0, 1fr))", sm: "repeat(3, minmax(0, 1fr))" }, gap: 1.25 }}>
              <Metric label="Symbol" value={pricing.symbol} />
              <Metric label="Option price" value={pricing.price.toFixed(4)} emphasis />
              <Metric label="Model" value={modelName(pricing.model)} />
              <Metric label="Delta" value={pricing.delta == null ? "N/A" : pricing.delta.toFixed(4)} />
              <Metric label="Gamma" value={pricing.gamma == null ? "N/A" : pricing.gamma.toFixed(5)} />
              <Metric label="Timestamp" value={new Date(pricing.timestamp).toLocaleString()} />
            </Box>
          ) : (
            <Typography color="text.secondary" sx={{ py: 2 }}>Your pricing result will appear here.</Typography>
          )}
        </Paper>

        <Paper elevation={0} sx={{ p: { xs: 2, sm: 3 }, border: "1px solid #e2e8f0", borderRadius: 3 }}>
          <Typography variant="h6" fontWeight={700}>Delta hedge</Typography>
          <Typography variant="body2" color="text.secondary" sx={{ mb: 2 }}>
            The signed stock quantity offsets the option delta exposure.
          </Typography>
          {hedge ? (
            <Box sx={{ display: "grid", gridTemplateColumns: { xs: "repeat(2, minmax(0, 1fr))", sm: "repeat(3, minmax(0, 1fr))", lg: "repeat(4, minmax(0, 1fr))" }, gap: 1.25 }}>
              <Metric label="Symbol" value={hedge.symbol} />
              <Metric label="Option delta" value={hedge.optionDelta.toFixed(4)} />
              <Metric label="Position side" value={hedge.positionSide} />
              <Metric label="Contracts" value={hedge.numberOfContracts} />
              <Metric label="Net option delta" value={hedge.netOptionDelta.toFixed(4)} />
              <Metric label="Required stock hedge" value={hedge.requiredStockHedgeQuantity.toFixed(4)} emphasis />
              <Metric label="Net delta after hedge" value={hedge.netDeltaAfterHedging.toFixed(8)} />
              <Metric label="Timestamp" value={new Date(hedge.timestamp).toLocaleString()} />
            </Box>
          ) : (
            <Typography color="text.secondary" sx={{ py: 2 }}>
              {modelName(pricing?.model) === "BinomialTree"
                ? "This model only calculates the option price. Without Delta, the app cannot calculate a stock hedge."
                : "No hedge was requested for this quote. Enable hedging before calculating if you want a hedge result."}
            </Typography>
          )}
          <Typography variant="body2" color="text.secondary" sx={{ mt: 2 }}>
            A negative hedge quantity means sell or short the underlying stock. A positive quantity means buy or long the underlying stock.
          </Typography>
        </Paper>
      </Container>
    </Box>
  );
}
