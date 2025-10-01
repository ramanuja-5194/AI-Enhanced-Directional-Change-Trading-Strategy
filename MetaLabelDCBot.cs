using System;
using System.Linq;
using cAlgo.API;
using cAlgo.API.Indicators;

namespace cAlgo.Robots
{
    [Robot(TimeZone = TimeZones.UTC, AccessRights = AccessRights.None)]
    public class MetaLabelBot : Robot
    {
        // --- STRATEGY & MODEL PARAMETERS ---
        [Parameter("Theta (e.g., 0.001 for 0.1%)", DefaultValue = 0.001)]
        public double Theta { get; set; }

        [Parameter("Y Factor", DefaultValue = 0.5)]
        public double YFactor { get; set; }
        
        [Parameter("Volume (Lots)", DefaultValue = 0.01, MinValue = 0.01, Step = 0.01)]
        public double VolumeInLots { get; set; }

        private const double PredictionThreshold = 0.5;
        private const string BotLabel = "MetaLabelDCBot";

        // --- MODEL PARAMETERS (PASTED FROM PYTHON) ---
        private readonly double[] scaler_means = { 0.00025409907972821956, 65.35759201170954, 1.0458759783220283e-06, 0.0020655422564867802, 0.0020675390614056546, 0.00206622436191367 };
        private readonly double[] scaler_scales = { 0.00018171454741997117, 16.426417337472838, 3.287449932317882e-05, 0.0010592526238513158, 0.001063699222890382, 0.001064369456213944 };
        private readonly double[] model_coeffs = { 0.33524806025848064, 0.5125274863243284, 0.028368941288884033, -0.0017323084006827993, 0.01093014501587898, -0.04797181792127027 };
        private readonly double model_intercept = -0.02971006636128079;
        
        // --- DC STATE VARIABLES ---
        private string _trend;
        private double _extremePrice;
        private double _referencePrice;
        private double _maxOvershootValue;
        private readonly double[] _overshootHistory = { 0.0, 0.0, 0.0 };
        
        // --- INDICATORS ON M1 TIMEFRAME ---
        private Bars _m1Bars;
        private AverageTrueRange _atr;
        private RelativeStrengthIndex _rsi;
        private SimpleMovingAverage _sma;

        protected override void OnStart()
        {
            // Set initial state for DC logic
            _trend = "down";
            _extremePrice = Symbol.Bid;
            _referencePrice = Symbol.Bid;

            // Get the M1 series to calculate indicators on
            _m1Bars = MarketData.GetBars(TimeFrame.Minute, Symbol.Name);
            _atr = Indicators.AverageTrueRange(_m1Bars, 14, MovingAverageType.Simple);
            _rsi = Indicators.RelativeStrengthIndex(_m1Bars.ClosePrices, 14);
            _sma = Indicators.SimpleMovingAverage(_m1Bars.ClosePrices, 50);
        }

        protected override void OnTick()
        {
            double currentPrice = Symbol.Bid; // Using Bid for simplicity
            var position = Positions.Find(BotLabel, SymbolName);

            if (_trend == "down")
            {
                if (currentPrice < _extremePrice)
                {
                    _extremePrice = currentPrice;
                }
                else if (currentPrice >= _extremePrice * (1 + Theta))
                {
                    // --- DC UP EVENT (POTENTIAL ENTRY) ---
                    double completedOvershoot = (_referencePrice - _extremePrice) / _extremePrice;
                    _overshootHistory[0] = _overshootHistory[1];
                    _overshootHistory[1] = _overshootHistory[2];
                    _overshootHistory[2] = completedOvershoot;

                    // Get latest indicator values from the M1 bars
                    double currentAtr = _atr.Result.LastValue;
                    double currentRsi = _rsi.Result.LastValue;
                    double smaSlope = _sma.Result.LastValue - _sma.Result.Last(1);

                    double[] features = { currentAtr, currentRsi, smaSlope, _overshootHistory[2], _overshootHistory[1], _overshootHistory[0] };

                    if (ShouldTakeTrade(features) && position == null)
                    {
                        double volumeInUnits = Symbol.QuantityToVolumeInUnits(VolumeInLots);
                        ExecuteMarketOrder(TradeType.Buy, SymbolName, volumeInUnits, BotLabel);
                        Print("AI approved trade. Executing BUY order.");
                    } else if (position == null) {
                        Print("DC Up Signal detected, but AI rejected it.");
                    }
                    
                    // Update state regardless of trade execution
                    _trend = "up";
                    _maxOvershootValue = (currentPrice - _extremePrice) / _extremePrice;
                    _referencePrice = _extremePrice;
                    _extremePrice = currentPrice;
                }
            }
            else if (_trend == "up")
            {
                if (currentPrice > _extremePrice)
                {
                    _extremePrice = currentPrice;
                }
                else
                {
                    // --- CHECK FOR DC DOWN EVENT (EXIT) ---
                    double currentOvershoot = (_extremePrice - _referencePrice) / _referencePrice;
                    _maxOvershootValue = Math.Max(_maxOvershootValue, currentOvershoot);
                    double thetaPrime = Theta * YFactor * Math.Exp(-_maxOvershootValue);

                    if (currentPrice <= _extremePrice * (1 - thetaPrime))
                    {
                        if (position != null)
                        {
                            ClosePosition(position);
                            Print("DC Down Signal detected. Closing position.");
                        }

                        // Update state
                        _trend = "down";
                        _referencePrice = _extremePrice;
                        _extremePrice = currentPrice;
                    }
                }
            }
        }
        
        private bool ShouldTakeTrade(double[] features)
        {
            double[] scaledFeatures = new double[features.Length];
            for (int i = 0; i < features.Length; i++)
            {
                scaledFeatures[i] = (features[i] - scaler_means[i]) / scaler_scales[i];
            }
            double z = model_intercept;
            for (int i = 0; i < scaledFeatures.Length; i++)
            {
                z += model_coeffs[i] * scaledFeatures[i];
            }
            double probability = 1.0 / (1.0 + Math.Exp(-z));
            return probability > PredictionThreshold;
        }

        protected override void OnStop()
        {
        }
    }
}