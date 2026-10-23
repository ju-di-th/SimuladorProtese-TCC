import csv
import os
import sys
import numpy as np

# Confere os CSVs novos gerados pelo Sort.py comparando com os do backup.
# Uso: python verificar_csvs.py backup_antes_retreino
# Esperado: a classe 13 (agora B8) não tem nenhuma janela igual à classe 7 (B14),
# e as outras 14 classes continuam idênticas ao backup.
PASTA_BACKUP = sys.argv[1] if len(sys.argv) > 1 else "backup_antes_retreino"


def ler(caminho):
    janelas = {}
    for linha in csv.reader(open(caminho)):
        if len(linha) < 2 or not linha[1].strip():
            continue
        valores = tuple(np.round([float(a) for a in linha[1].replace('[', '').replace(']', '').split()], 5))
        janelas.setdefault(int(float(linha[0])), []).append(valores)
    return janelas


problemas = 0
for sub in range(1, 28):
    for tipo in ("train", "validation", "test"):
        nome = f"subject{sub}_{tipo}_feature_data.csv"
        novo, velho = ler(nome), ler(os.path.join(PASTA_BACKUP, nome))
        copia_da_7 = len(set(novo.get(7, [])) & set(novo.get(13, [])))
        outras_iguais = all(novo.get(c) == velho.get(c) for c in range(15) if c != 13)
        if copia_da_7 > 0 or not outras_iguais or not novo.get(13):
            problemas += 1
            print(f"[ATENÇÃO] {nome}: janelas da classe 13 iguais à 7 = {copia_da_7} | outras classes iguais ao backup = {outras_iguais}")

if problemas == 0:
    print("[OK] Os 81 CSVs estão certos: a classe 13 agora é o B8 e as outras 14 classes não mudaram.")
else:
    print(f"[ATENÇÃO] {problemas} arquivo(s) com problema. Confira o Sort.py e o asign_ex3_gesture.")
