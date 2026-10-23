import pandas as pd
from Functions import featinputstargets

# Escolha o número do sujeito (1 a N, dependendo dos arquivos que você baixou do DB1)
subject = 1  

# Gera dados de treino
inputs_train, targets_train = featinputstargets(subject, "train")
df_train = pd.DataFrame(inputs_train)
df_train["target"] = targets_train
df_train.to_csv(f"subject{subject}_train_feature_data.csv", index=False)

# Gera dados de teste
inputs_test, targets_test = featinputstargets(subject, "test")
df_test = pd.DataFrame(inputs_test)
df_test["target"] = targets_test
df_test.to_csv(f"subject{subject}_test_feature_data.csv", index=False)

print(f"Arquivos CSV para subject {subject} gerados com sucesso!")
