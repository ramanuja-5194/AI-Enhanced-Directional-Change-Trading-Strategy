# --- Data and Model Paths ---
TRAIN_DATA_FILE = 'eurusd_ticks.csv' # Used for training/validation
TEST_DATA_FILE = 'test.csv'          # Used ONLY for the final backtest
MODEL_FILE = 'logreg_model.pkl'
SCALER_FILE = 'scaler.pkl'

# --- DC Strategy Parameters ---
THETA = 0.001  # 0.1% threshold for DC events
Y_FACTOR = 0.5   # Scaling factor for exit threshold

# --- Feature & Model Config ---
FEATURE_COLS = ['atr', 'rsi', 'sma_slope', 'last_os_1', 'last_os_2', 'last_os_3']
TARGET_COL = 'is_profitable'

# --- Prediction Threshold ---
PREDICTION_THRESHOLD = 0.5

# --- Data Splitting for Training Data (Chronological) ---
# These dates apply ONLY to the TRAIN_DATA_FILE
TRAIN_END_DATE = '2024-12-31'

# --- Labeling for Training ---
ATR_MULTIPLIER_PT = 3.0 # Profit Target multiplier
ATR_MULTIPLIER_SL = 1.5 # Stop Loss multiplier