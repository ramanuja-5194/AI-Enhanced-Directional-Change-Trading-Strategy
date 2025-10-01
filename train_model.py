import pandas as pd
import joblib
from sklearn.preprocessing import StandardScaler
from sklearn.linear_model import LogisticRegression

import config
import feature_engineering as fe

def main():
    print("--- Starting Model Training ---")
    
    # 1. Load Data
    try:
        # MODIFIED: Uses the specific training data file
        df = pd.read_csv(config.TRAIN_DATA_FILE, parse_dates=['timestamp'], index_col='timestamp')
        print(f"Loaded {config.TRAIN_DATA_FILE} for training successfully.")
    except FileNotFoundError:
        print(f"Error: {config.TRAIN_DATA_FILE} not found.")
        return

    # 2. Generate Signals and Features
    print("Generating DC signals and features...")
    signals = fe.generate_dc_signals_with_os(df['price'], config.THETA)
    df_1min = fe.add_technical_indicators(df)
    
    signals['time_1min'] = signals['time'].dt.round('min')
    signals_with_features = pd.merge(
        signals, df_1min[['atr', 'rsi', 'sma_slope']],
        left_on='time_1min', right_index=True, how='left'
    ).dropna()

    # 3. Label the data for training
    print("Generating profitability labels...")
    labels = fe.get_profitability_labels(
        signals_with_features, df['price'], 
        config.ATR_MULTIPLIER_PT, config.ATR_MULTIPLIER_SL
    )
    labeled_signals = signals_with_features.assign(is_profitable=labels)
    
    # 4. Split and Train Model
    print("Splitting data and training model...")
    train_data = labeled_signals[labeled_signals['time'] <= config.TRAIN_END_DATE]
    X_train = train_data[config.FEATURE_COLS]
    y_train = train_data[config.TARGET_COL]

    scaler = StandardScaler()
    X_train_scaled = scaler.fit_transform(X_train)
    
    model = LogisticRegression(
        random_state=42, class_weight='balanced', C=100, penalty='l2', solver='liblinear'
    )
    model.fit(X_train_scaled, y_train)

    # 5. Save Model and Scaler
    joblib.dump(model, config.MODEL_FILE)
    joblib.dump(scaler, config.SCALER_FILE)
    print(f"Model saved to {config.MODEL_FILE}")
    print(f"Scaler saved to {config.SCALER_FILE}")
    print("--- Training Complete ---")

if __name__ == '__main__':
    main()