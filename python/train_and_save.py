import numpy as np
import os
import sys
import tensorflow as tf
from tensorflow.keras.models import Sequential
from tensorflow.keras.layers import Conv2D, MaxPooling2D, Flatten, Dense, Dropout
from sklearn.utils import class_weight  # <--- NOVA IMPORTAÇÃO IMPORTANTE!
import Functions as fn  # O seu arquivo de leitura corrigido!

# SEMENTE FIXA: com a mesma semente, o treino dá sempre o mesmo resultado.
# Uso: python train_and_save.py [semente] [arquivo_de_saida]  (padrão: 42 e cerebro_geral_protese.h5)
SEMENTE = int(sys.argv[1]) if len(sys.argv) > 1 else 42
ARQUIVO_SAIDA = sys.argv[2] if len(sys.argv) > 2 else 'cerebro_geral_protese.h5'
tf.keras.utils.set_random_seed(SEMENTE)          # fixa o aleatório do Python, NumPy e TensorFlow
tf.config.experimental.enable_op_determinism()   # garante que as contas do TensorFlow se repitam iguais

print(f"=== INICIANDO O TREINAMENTO DO CÉREBRO GERAL (semente {SEMENTE}) ===")

# 1. CARREGAR E UNIFICAR OS DADOS (Vamos usar um bloco de subjects para criar a base unificada)
X_train_list, y_train_list = [], []
X_val_list, y_val_list = [], []  # validação: repetições 2 e 4, que não entram no treino
subjects_para_treino = list(range(1, 11))  # Usa os 10 primeiros subjects para criar o padrão geral

# Pega a pasta exata onde o train_and_save.py está salvo
diretorio_atual = os.path.dirname(os.path.abspath(__file__))

print("Carregando e misturando as contrações musculares dos subjects...")
for sub in subjects_para_treino:
    try:
        # Passamos apenas o número do subject (ou o nome padrão) e o tipo "train"
        X_sub, y_sub = fn.inputstargets(sub, "train")
        X_train_list.append(X_sub)
        y_train_list.append(y_sub)
        X_val_sub, y_val_sub = fn.inputstargets(sub, "validation")
        X_val_list.append(X_val_sub)
        y_val_list.append(y_val_sub)
        print(f"[OK] Subject {sub} carregado com sucesso.")
    except Exception as e:
        print(f"Aviso: Erro ao carregar o subject {sub}: {e}. Pulando...")

# Junta tudo em matrizes gigantescas
X_train = np.concatenate(X_train_list, axis=0)
y_train = np.concatenate(y_train_list, axis=0)

# Adequa o formato para a entrada da 2D CNN (4, 10, 1) devido ao .transpose
# Garante que o shape final de X_train seja exatamente (Número_Total_Amostras, 4, 10, 1)
X_train = X_train.transpose(0, 2, 1)
if len(X_train.shape) == 3:
    X_train = np.expand_dims(X_train, axis=-1)

# Mesmo formato para a validação
X_val = np.expand_dims(np.concatenate(X_val_list, axis=0).transpose(0, 2, 1), axis=-1)
y_val = np.concatenate(y_val_list, axis=0)
print(f"Amostras: {len(X_train)} de treino | {len(X_val)} de validação")

# =====================================================================
# CALCULAR PESOS DE CLASSE PARA EVITAR O VIÉS DO GESTO 6 E 11
print("\nCalculando pesos de classe para balancear os 15 gestos...")
# Achata o y_train para um vetor de 1D antes de passar para a função
y_train_flat = y_train.flatten()

pesos_calculados = class_weight.compute_class_weight(
    class_weight='balanced',
    classes=np.unique(y_train_flat),
    y=y_train_flat
)
# Transforma os pesos em um dicionário estruturado: {0: peso_0, 1: peso_1, ..., 14: peso_14}
dicionario_pesos = dict(enumerate(pesos_calculados))
print("Pesos calculados com sucesso!")
# =====================================================================

# 2. CONSTRUIR A ARQUITETURA DA 2D CNN AJUSTADA PARA O FORMATO REAL DOS SEUS DADOS
model = Sequential()
# Ajustamos o input_shape para (40, 10, 1) para casar perfeitamente com o sinal extraído dos CSVs
model.add(Conv2D(16, kernel_size=3, strides=(1,1), padding='same', use_bias=False, input_shape=(40, 10, 1)))
model.add(MaxPooling2D(pool_size=(2,2), strides=(2,2), padding='same'))

model.add(Conv2D(32, kernel_size=3, strides=(1,1), padding='same', use_bias=False))
model.add(MaxPooling2D(pool_size=(2,2), strides=(2,2), padding='same'))

model.add(Flatten())

# Camadas densas para aprender o padrão unificado dos subjects
model.add(Dense(128, activation='relu'))
model.add(Dropout(0.3))
model.add(Dense(15, activation='softmax')) # 15 classes de gestos completas

model.compile(optimizer='adam', loss='sparse_categorical_crossentropy', metrics=['accuracy'])

# 3. TREINAR O MODELO UNIFICADO APLICANDO OS PESOS
print("\nTreinando o modelo geral unificado com correção de pesos...")

# EARLY STOPPING: a cada época mede o erro na validação. Se ele não melhorar por 15 épocas
# seguidas, a rede começou a decorar o treino: para e volta para a melhor época.
parada_antecipada = tf.keras.callbacks.EarlyStopping(
    monitor='val_loss', patience=15, restore_best_weights=True, verbose=1
)

historico = model.fit(
    X_train,
    y_train,
    epochs=150,  # agora é o MÁXIMO de épocas; o early stopping costuma parar antes
    batch_size=32,
    class_weight=dicionario_pesos,  # <--- FORÇA A REDE A APRENDER TODOS OS GESTOS IGUALMENTE!
    validation_data=(X_val, y_val),
    callbacks=[parada_antecipada]
)

melhor_epoca = int(np.argmin(historico.history['val_loss'])) + 1
print(f"\nMelhor época: {melhor_epoca} de {len(historico.history['val_loss'])} rodadas | "
      f"acurácia na validação: {100 * historico.history['val_accuracy'][melhor_epoca - 1]:.1f}%")

# 4. A LINHA MÁGICA: SALVAR O CÉREBRO
print("\n[OK] Treinamento concluído!")
model.save(ARQUIVO_SAIDA)
print(f"=== CÉREBRO SALVO COM SUCESSO EM: '{ARQUIVO_SAIDA}' ===")