
import scipy.io
import pandas as pd

# Carrega o arquivo .mat do sujeito 1
mat = scipy.io.loadmat("data/DB1/S1_A1_E1.mat")

# Exemplo: supondo que os sinais EMG estejam na chave 'emg'
emg_data = mat['emg']   # ajuste se o nome for diferente
stimulus = mat['stimulus']  # rótulos dos gestos

# Cria um DataFrame com os sinais e os rótulos
df = pd.DataFrame(emg_data)
df["target"] = stimulus.flatten()

# --- Divisão em treino, teste e validação ---
# Aqui eu faço uma divisão simples: 70% treino, 15% teste, 15% validação
train_split = int(0.7 * len(df))
test_split = int(0.85 * len(df))

df_train = df.iloc[:train_split]
df_test = df.iloc[train_split:test_split]
df_val = df.iloc[test_split:]

# Salva os três CSVs
df_train.to_csv("subject1_train_feature_data.csv", index=False)
df_test.to_csv("subject1_test_feature_data.csv", index=False)
df_val.to_csv("subject1_validation_feature_data.csv", index=False)

print("CSVs de treino, teste e validação gerados com sucesso!")
