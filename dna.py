import joblib

# Load your trained model and scaler
model = joblib.load('logreg_model.pkl')
scaler = joblib.load('scaler.pkl')

# Extract the scaler parameters
scaler_means = scaler.mean_
scaler_scales = scaler.scale_

# Extract the logistic regression parameters
model_coeffs = model.coef_[0] # The [0] is because it's a 2D array
model_intercept = model.intercept_[0]

print("--- COPY THESE VALUES INTO YOUR CTRADER CBOT ---")
# Print in C# double array format
print("private readonly double[] scaler_means = { " + ", ".join(map(str, scaler_means)) + " };")
print("private readonly double[] scaler_scales = { " + ", ".join(map(str, scaler_scales)) + " };")
print("private readonly double[] model_coeffs = { " + ", ".join(map(str, model_coeffs)) + " };")
print(f"private readonly double model_intercept = {model_intercept};")
print("------------------------------------------------")