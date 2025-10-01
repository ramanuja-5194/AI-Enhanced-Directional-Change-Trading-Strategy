# AI-Enhanced Directional Change Trading Strategy

This project implements and evaluates an AI-enhanced Directional Change (DC) trading strategy. It includes scripts for data extraction, model training, backtesting, and live paper trading via cTrader cBots.

## Project Structure

The project is organized into two main tasks and several key files:

* **Task A: AI-Enhanced DC Strategy (`MetaLabelDCBot.cs`)**
    * A core Directional Change strategy where the entry signals are filtered by a Logistic Regression model (meta-labeling).
* **Task B: Intraday MA Crossover Strategy (`TickMACrossoverBot.cs`)**
    * A simple momentum strategy based on an EMA crossover on a tick-based chart.

### Key Files

* `config.py`: Central configuration for file paths, strategy parameters, and model features.
* `feature_engineering.py`: Python functions to generate DC signals and technical indicators from tick data.
* `train_model.py`: Script to train the Logistic Regression model and save it.
* `backtest.py`: Script to test the AI model's classification performance on unseen data.
* `dna.py`: Extracts the trained model's parameters for use in the C# cBot.
* `extract.cs`: A cTrader cBot used to export historical tick data.
* `MetaLabelDCBot.cs`: The cBot for the Task A strategy.
* `TickMACrossoverBot.cs`: The cBot for the Task B strategy.
* `requirements.txt`: Required Python libraries.

---

## Step 1: Environment Setup

Before you begin, set up your Python environment.

1.  Create a project folder and place all the provided files inside it.
2.  Open your terminal or command prompt, navigate to the project folder, and create a virtual environment:
    ```bash
    python -m venv venv
    ```
3.  Activate the environment:
    * **Windows:** `venv\Scripts\activate`
    * **macOS/Linux:** `source venv/bin/activate`
4.  Install the required libraries from `requirements.txt`:
    ```bash
    pip install -r requirements.txt
    ```

---

## Step 2: Data Extraction

You need to create two separate CSV files: one for training (`eurusd_ticks.csv`) and one for testing (`test.csv`).

1.  **Open cTrader Automate.**
2.  Create a new cBot, name it `HistoricalTickExporter`, and paste the code from `extract.cs`. Click **Build**.
3.  Go to the **"Backtesting"** tab.

### Create the Training File (`eurusd_ticks.csv`)

4.  Select the `HistoricalTickExporter` bot.
5.  Set the **StartDate** and **EndDate** parameters for your desired training period (e.g., `2025.01.01` to `2025.08.31`).
6.  In the "Data" dropdown, select **"Tick data from server (accurate)."**
7.  Click **Play**. The bot will create a file named `eurusd_ticks.csv` in your `My Documents/cAlgoExports` folder.
8.  Move this file into your Python project folder.

### Create the Test File (`test.csv`)

9.  Repeat the process, but set the **StartDate** and **EndDate** parameters to a new, non-overlapping period (e.g., `2025.09.01` to `2025.09.24`).
10. The exporter will overwrite the old file. **Rename** this new file to **`test.csv`** and move it into your Python project folder.

---

## Step 3: Train the AI Model

Now that you have the training data, you can train the Logistic Regression model.

1.  **Important:** Open the `config.py` file in a text editor.
2.  Find the `TRAIN_END_DATE` variable and **change its value to match the end date of your training data.** For example, if your `eurusd_ticks.csv` file contains data up to August 31, 2025, the line should be:
    ```python
    TRAIN_END_DATE = '2025-08-31'
    ```
3.  Save the `config.py` file.
4.  Run the training script from your terminal:
    ```bash
    python train_model.py
    ```
* This script reads `eurusd_ticks.csv`, engineers features, trains the model on data up to the `TRAIN_END_DATE`, and saves two important files: `logreg_model.pkl` (the AI model) and `scaler.pkl` (for data normalization).

---

## Step 4: Extract Model Parameters (DNA)

To use the trained AI model in cTrader, you must extract its parameters.

* Run the `dna.py` script:
    ```bash
    python dna.py
    ```
* This will print a block of C# code in your terminal. **Copy this entire block of code.** You will paste it into the `MetaLabelDCBot.cs` file in a later step.



---

## Step 5: Backtest the AI Model (Optional)

To verify the AI model's performance on the test data before live trading, you can run the Python backtest.

* Run the backtest script:
    ```bash
    python backtest.py
    ```
* This script loads `test.csv`, uses the trained model to make predictions, and outputs a **Classification Report** and **Confusion Matrix** showing the model's predictive accuracy.

---

## Step 6: Deploy and Run the cBots for Paper Trading

Finally, deploy both strategies in cTrader to gather live evidence.

### Task A: AI-Enhanced DC Strategy

1.  In cTrader Automate, create a new cBot named `MetaLabelDCBot`.
2.  Paste the code from `MetaLabelDCBot.cs` into the editor.
3.  **Crucially**, find the section labeled `// --- MODEL PARAMETERS (PASTED FROM PYTHON) ---` and **paste the C# code you copied from Step 4** here, replacing the placeholder values.
4.  Click **Build**.
5.  Add an instance of the bot by clicking the **"+"** icon. Configure it:
    * **Symbol:** EURUSD
    * **Timeframe:** **Standard `m1` (1 Minute)**
    * **Volume:** 0.01 Lots

### Task B: Intraday MA Crossover Strategy

1.  In cTrader Automate, create a new cBot named `TickMACrossoverBot`.
2.  Paste the code from `TickMACrossoverBot.cs` and click **Build**.
3.  Add an instance of this bot. Configure it:
    * **Symbol:** EURUSD (use the same symbol for comparison)
    * **Timeframe:** **Tick `T55` (55 Ticks)**
    * **Volume:** 0.01 Lots (use the same volume for comparison)

### Running and Gathering Evidence

* Click the **Play button** on both bot instances. They will now run simultaneously.
* Monitor the **"Log"** tab in Automate to see live messages from both bots.
* Check the **"History"** tab in the main cTrader "Trade" window to see the closed trades from each bot, identified by their labels.