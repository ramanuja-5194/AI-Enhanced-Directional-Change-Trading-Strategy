import pandas as pd
import joblib
from sklearn.metrics import classification_report, confusion_matrix

import config
import feature_engineering as fe

def run_backtest_with_classification_report():
    print("--- Starting Backtest for Classification Report ---")

    # 1. Load Model, Scaler, and the SEPARATE Test Data
    try:
        test_data = pd.read_csv(config.TEST_DATA_FILE, parse_dates=['timestamp'], index_col='timestamp')
        model = joblib.load(config.MODEL_FILE)
        scaler = joblib.load(config.SCALER_FILE)
        print(f"Loaded {config.TEST_DATA_FILE} for testing successfully.")
    except FileNotFoundError as e:
        print(f"Error loading files: {e}. Please run train_model.py first and ensure test.csv exists.")
        return

    # 2. Generate all potential signals from the test data
    print("Generating all DC signals from test data...")
    all_signals = fe.generate_dc_signals_with_os(test_data['price'], config.THETA)
    
    # 3. Add technical indicator features to these signals
    df_1min = fe.add_technical_indicators(test_data)
    all_signals['time_1min'] = all_signals['time'].dt.round('min')
    signals_with_features = pd.merge(
        all_signals, df_1min[['atr', 'rsi', 'sma_slope']],
        left_on='time_1min', right_index=True, how='left'
    ).dropna()

    if signals_with_features.empty:
        print("No signals generated in the test period. Cannot create a report.")
        return

    # 4. Get the model's predictions for every signal
    print("Getting model predictions for all signals...")
    X_test = signals_with_features[config.FEATURE_COLS]
    X_test_scaled = scaler.transform(X_test)
    y_pred = model.predict(X_test_scaled)

    # 5. Generate the "true" labels for the test data using the look-ahead method
    print("Generating true labels for comparison...")
    y_true = fe.get_profitability_labels(
        signals_with_features, test_data['price'],
        config.ATR_MULTIPLIER_PT, config.ATR_MULTIPLIER_SL
    )

    # 6. Print the classification report and confusion matrix
    print("\n--- Model Performance on Test Data ---")
    print("\nClassification Report:")
    print(classification_report(y_true, y_pred, target_names=['Not Profitable', 'Profitable']))

    print("\nConfusion Matrix:")
    print(confusion_matrix(y_true, y_pred))
    print("--------------------------------------")


if __name__ == '__main__':
    run_backtest_with_classification_report()