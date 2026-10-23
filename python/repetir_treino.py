import os
import re
import subprocess
import sys
import numpy as np

# Treina a rede várias vezes com sementes diferentes e reporta MÉDIA ± DESVIO da acurácia.
# Não altera o cerebro_geral_protese.h5: cada modelo é salvo na pasta modelos_sementes/.
# Uso: python repetir_treino.py            (sementes 1 a 5)
#      python repetir_treino.py 1 2 3 4 5 6 7 8 9 10
SEMENTES = [int(s) for s in sys.argv[1:]] or [1, 2, 3, 4, 5]
PASTA = "modelos_sementes"
os.makedirs(PASTA, exist_ok=True)

resultados = []  # (semente, acurácia subjects 1-10, acurácia subjects 11-27)
for semente in SEMENTES:
    arquivo = os.path.join(PASTA, f"cerebro_semente_{semente}.h5")
    print(f"\n=== SEMENTE {semente}: treinando... ===", flush=True)
    subprocess.run([sys.executable, "train_and_save.py", str(semente), arquivo],
                   check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)

    saida = subprocess.run([sys.executable, "avaliar_modelo.py", arquivo],
                           check=True, capture_output=True, text=True, encoding="utf-8", errors="replace").stdout
    vistos, novos = [float(x) for x in re.findall(r"= ([\d.]+)% de acur", saida)]
    resultados.append((semente, vistos, novos))
    print(f"    subjects 1-10: {vistos:.1f}% | subjects 11-27: {novos:.1f}%", flush=True)

r = np.array([[v, n] for _, v, n in resultados])
print("\n" + "=" * 60)
print(f"RESULTADO DE {len(SEMENTES)} TREINOS (sementes {SEMENTES}):")
print(f"  Subjects 1-10 (vistos no treino): {r[:, 0].mean():.1f} ± {r[:, 0].std(ddof=1):.1f}%")
print(f"  Subjects 11-27 (nunca vistos):    {r[:, 1].mean():.1f} ± {r[:, 1].std(ddof=1):.1f}%")
print("=" * 60)
