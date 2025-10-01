using System;
using cAlgo.API;
using cAlgo.API.Indicators;

namespace cAlgo.Robots
{
    [Robot(TimeZone = TimeZones.UTC, AccessRights = AccessRights.None)]
    public class TickMACrossoverBot : Robot
    {
        [Parameter("Fast EMA Period", DefaultValue = 8, MinValue = 1)]
        public int FastEmaPeriod { get; set; }

        [Parameter("Slow EMA Period", DefaultValue = 21, MinValue = 1)]
        public int SlowEmaPeriod { get; set; }
        
        [Parameter("Volume (Lots)", DefaultValue = 0.01, MinValue = 0.01, Step = 0.01)]
        public double VolumeInLots { get; set; }

        [Parameter("Stop Loss (Pips)", DefaultValue = 10)]
        public int StopLossInPips { get; set; }

        [Parameter("Take Profit (Pips)", DefaultValue = 20)]
        public int TakeProfitInPips { get; set; }
        
        private ExponentialMovingAverage _fastEma;
        private ExponentialMovingAverage _slowEma;
        private const string BotLabel = "TickMACrossoverBot";

        protected override void OnStart()
        {
            // The Bars object will automatically refer to the tick chart this bot is running on.
            _fastEma = Indicators.ExponentialMovingAverage(Bars.ClosePrices, FastEmaPeriod);
            _slowEma = Indicators.ExponentialMovingAverage(Bars.ClosePrices, SlowEmaPeriod);
        }

        protected override void OnBar()
        {
            // Check if there is already a position open by this bot
            var position = Positions.Find(BotLabel, SymbolName);

            // Entry Condition: Fast EMA crosses above Slow EMA
            // We use the 'Last(1)' to check the previous bar's value
            bool isCrossAbove = _fastEma.Result.HasCrossedAbove(_slowEma.Result, 1);
            
            if (isCrossAbove && position == null)
            {
                // No position is open, so execute a new Buy order
                double volumeInUnits = Symbol.QuantityToVolumeInUnits(VolumeInLots);
                ExecuteMarketOrder(TradeType.Buy, SymbolName, volumeInUnits, BotLabel, StopLossInPips, TakeProfitInPips);
                Print("BUY Order executed at {0}", Symbol.Ask);
            }

            // Exit Condition: Fast EMA crosses below Slow EMA
            bool isCrossBelow = _fastEma.Result.HasCrossedBelow(_slowEma.Result, 1);
            
            if (isCrossBelow && position != null)
            {
                // A position is open, so close it
                ClosePosition(position);
                Print("CLOSE Order executed at {0}", Symbol.Bid);
            }
        }
    }
}