import pandas as pd
import numpy as np

def generate_dc_signals_with_os(prices, theta):
    events = []
    trend = 'down'
    extreme_price = prices.iloc[0]
    reference_price = prices.iloc[0]
    overshoot_history = [0.0, 0.0, 0.0]

    for i in range(1, len(prices)):
        price = prices.iloc[i]
        if trend == 'down':
            if price < extreme_price:
                extreme_price = price
            elif price >= extreme_price * (1 + theta):
                completed_overshoot = (reference_price - extreme_price) / extreme_price
                overshoot_history.pop(0)
                overshoot_history.append(completed_overshoot)
                
                events.append({
                    'time': prices.index[i], 'type': 'OPEN_LONG_SIGNAL', 'price': price,
                    'last_os_1': overshoot_history[-1], 'last_os_2': overshoot_history[-2],
                    'last_os_3': overshoot_history[-3]
                })
                trend = 'up'
                reference_price, extreme_price = extreme_price, price
        elif trend == 'up':
            if price > extreme_price:
                extreme_price = price
            elif price <= extreme_price * (1 - theta): # Simplified exit for signal generation
                trend = 'down'
                reference_price, extreme_price = extreme_price, price
    return pd.DataFrame(events)

def add_technical_indicators(df):
    df_1min = df['price'].resample('1min').ohlc().dropna()
    high_low = df_1min['high'] - df_1min['low']
    high_close = np.abs(df_1min['high'] - df_1min['close'].shift())
    low_close = np.abs(df_1min['low'] - df_1min['close'].shift())
    tr = pd.concat([high_low, high_close, low_close], axis=1).max(axis=1)
    df_1min['atr'] = tr.rolling(window=14).mean()
    delta = df_1min['close'].diff()
    gain = (delta.where(delta > 0, 0)).rolling(window=14).mean()
    loss = (-delta.where(delta < 0, 0)).rolling(window=14).mean()
    rs = gain / loss
    df_1min['rsi'] = 100 - (100 / (1 + rs))
    sma = df_1min['close'].rolling(window=50).mean()
    df_1min['sma_slope'] = sma.diff()
    return df_1min.dropna()

def get_profitability_labels(signals, prices, pt_mult, sl_mult):
    labels = []
    for _, signal in signals.iterrows():
        entry_price = signal['price']
        atr = signal['atr']
        profit_target = entry_price + (atr * pt_mult)
        stop_loss = entry_price - (atr * sl_mult)
        future_prices = prices[prices.index > signal['time']]
        is_profitable = 0
        for _, future_price in future_prices.items():
            if future_price >= profit_target:
                is_profitable = 1; break
            if future_price <= stop_loss:
                is_profitable = 0; break
        labels.append(is_profitable)
    return pd.Series(labels, index=signals.index)