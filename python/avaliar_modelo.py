import sys
import numpy as np
import tensorflow as tf
import Functions as fn

# Avalia o cérebro nos arquivos de TESTE (repetição 7, que não entra no treino).
# Subjects 1-10: foram usados no treino (outras repetições) | Subjects 11-27: nunca vistos pela rede
ARQUIVO_MODELO = sys.argv[1] if len(sys.argv) > 1 else 'cerebro_geral_protese.h5'
SUBJECTS_TREINO = list(range(1, 11))
SUBJECTS_NOVOS = list(range(11, 28))

model = tf.keras.models.load_model(ARQUIVO_MODELO)
print(f"=== AVALIANDO '{ARQUIVO_MODELO}' ===")


def avaliar(subjects):
    acertos, total = 0, 0
    confusao = np.zeros((15, 15), dtype=int)  # linha = gesto real, coluna = gesto previsto
    for sub in subjects:
        X, y = fn.inputstargets(sub, "test")
        if len(X) == 0:
            continue
        X = np.expand_dims(np.array(X).transpose(0, 2, 1), axis=-1)  # mesmo formato do treino
        y = np.array(y).flatten()
        previsto = np.argmax(model(X, training=False).numpy(), axis=1)
        for r, p in zip(y, previsto):
            confusao[r, p] += 1
        acertos += int((previsto == y).sum())
        total += len(y)
    return acertos, total, confusao


for nome, subjects in [("Subjects 1-10 (vistos no treino)", SUBJECTS_TREINO),
                    ("Subjects 11-27 (nunca vistos)", SUBJECTS_NOVOS)]:
    acertos, total, confusao = avaliar(subjects)
    print(f"\n{nome}: {acertos}/{total} amostras = {100 * acertos / total:.1f}% de acurácia")
    acc_gesto = [100 * confusao[g, g] / max(confusao[g].sum(), 1) for g in range(15)]
    print("Acurácia por gesto: " + " | ".join(f"{g}: {a:.0f}%" for g, a in enumerate(acc_gesto)))
