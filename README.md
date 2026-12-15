# Gêmeo Digital para Simulação e Controle de Próteses Mioelétricas em Tempo Real

Trabalho de Conclusão de Curso apresentado à **Universidade Paulista (UNIP)**, campus Araraquara,
como requisito parcial para a obtenção do título de **Bacharel em Ciência da Computação** (2026).

**Autoras**
- Juliana Cristina Teixeira
- Kundherlly Thifunny Xavier
- Luana Martins Schwartz

**Orientador:** Prof. Dr. André Luiz Ferraz Lourenço<br>
**Coorientador:** Prof. Dr. Noel Araujo Moreira

Uma rede neural convolucional bidimensional (2D CNN) classifica 15 gestos da mão a partir de
sinais de eletromiografia de superfície (sEMG) da base Ninapro DB1, e o gesto identificado é
enviado por UDP a uma mão virtual 3D no Unity, que reproduz o movimento em tempo real.

```
realtime_predictor.py  ──(UDP, porta 5005)──►  SimuladorProtese.exe
  (rede neural, Python)                          (mão 3D, Unity)
```

## Requisitos
- **Windows 10 ou 11 (64 bits)**: o simulador é um `.exe` para Windows
- **Python 3.12 (64 bits)**: https://www.python.org/downloads/
  (na instalação, marque **"Add Python to PATH"**)
- Cerca de 3 GB livres (o TensorFlow é grande)

## Como rodar

### 1. Baixe o simulador
Na página do repositório, vá em **Releases**, baixe o `SimuladorProtese.zip` e
extraia em qualquer pasta. **Mantenha todos os arquivos juntos**: o `.exe` precisa
da pasta `SimuladorProtese_Data` ao lado dele.

### 2. Prepare o Python (só na primeira vez)
Abra o terminal na pasta `python` do repositório e rode:
```
python -m venv venv
venv\Scripts\activate
pip install -r requirements.txt
```
A instalação pode levar alguns minutos.

### 3. Rode
1. Abra o `SimuladorProtese.exe`. A mão aparece em repouso.
2. No terminal, na pasta `python` e com o `venv` ativado (aparece `(venv)` no início da linha):
   ```
   python realtime_predictor.py
   ```
   Na primeira vez, o TensorFlow pode levar de 1 a 3 minutos para carregar.
3. Quando aparecer `MODO PASSO A PASSO ATIVADO`:
   - **ENTER**: a rede classifica a próxima amostra de EMG e a mão faz o gesto;
   - **um número de 0 a 14 + ENTER**: força um gesto manualmente.

As amostras vêm do conjunto de teste do subject 1, em ordem aleatória. Para usar a
ordem do arquivo, mude `EMBARALHAR = False` no topo do `realtime_predictor.py`.

### Atalhos do simulador
| Tecla | Ação |
|---|---|
| **ESC** | Fecha o simulador |
| **F11** | Alterna entre janela e tela cheia |

## Gestos reconhecidos
Todos são do *Exercise B* do Ninapro DB1, mais o repouso:

| Classe | Gesto |
|---|---|
| 0 | Repouso |
| 1 | B5: Abdução de todos os dedos |
| 2 | B6: Mão fechada (punho) |
| 3 | B7: Indicador apontando |
| 4 | B11: Supinação do punho (eixo: dedo mínimo) |
| 5 | B12: Pronação do punho (eixo: dedo mínimo) |
| 6 | B13: Flexão do punho |
| 7 | B14: Extensão do punho |
| 8 | B15: Desvio radial do punho |
| 9 | B16: Desvio ulnar do punho |
| 10 | B1: Polegar para cima |
| 11 | B2: Extensão do indicador e do médio |
| 12 | B4: Polegar na base do dedo mínimo |
| 13 | B8: Adução dos dedos estendidos |
| 14 | B17: Extensão do punho com a mão fechada |

## Resultados
2D-CNN treinada com os subjects 1–10 (repetições 1, 3, 5, 6, 8, 9 e 10), com as
repetições 2 e 4 como validação (*early stopping*, paciência de 15 épocas) e a
repetição 7 como teste. Média de 5 treinos com sementes diferentes:
- Subjects 1–10 (presentes no treino): **82,8 ± 1,1%**
- Subjects 11–27 (nunca vistos pela rede): **33,6 ± 1,4%**

## Treinar e avaliar a rede
Os CSVs com as features de todos os 27 subjects já estão na pasta `python`.
- `python train_and_save.py`: treina a 2D-CNN e salva `cerebro_geral_protese.h5`
  (~2 min; semente fixa 42, então o resultado é sempre o mesmo)
- `python avaliar_modelo.py`: mostra a acurácia geral e por gesto
- `python repetir_treino.py`: treina 5 vezes e mostra média ± desvio
  (não altera o `cerebro_geral_protese.h5`)

Para gerar os CSVs do zero (opcional, ~1h30): baixe a base **Ninapro DB1** no site
oficial (https://ninapro.hevs.ch), respeitando os termos de uso, coloque os arquivos
`S*_A1_E2.mat` em `python/data/DB1/`, rode `python Sort.py` e confira com
`python verificar_csvs.py <pasta_com_os_CSVs_antigos>`.

## Outros modelos (do projeto original)
Além da 2D-CNN usada no simulador (`train_and_save.py`), há os modelos do trabalho
original. **Atenção:** eles treinam e testam **um modelo por subject**, para os 27
subjects, então demoram bastante.

| Script | Modelo | Status |
|---|---|---|
| `1DCNN.py` | CNN 1D | funciona |
| `2DCNN.py` | CNN 2D (versão original, por subject) | funciona |
| `CNN_LSTM.py` | CNN 1D + LSTM | funciona |
| `LSTM.py` | LSTM | funciona |
| `LDA.py` | Análise Discriminante Linear | **não funciona** (ver abaixo) |
| `SVM.py` | Máquina de Vetores de Suporte | **não funciona** (ver abaixo) |

Os scripts de redes abrem janelas com gráficos de treino; **feche cada janela**
para o script continuar.

## Problemas conhecidos
- **`LDA.py` e `SVM.py` dão `IndexError`**: a função `featinputstargets` em
  `Functions.py` não pula as linhas em branco do CSV e lê o rótulo da última coluna
  (`data[-1]`), mas nos CSVs gerados pelo `Sort.py` o rótulo está na primeira (`data[0]`).
- **Não rode `extract_features.py` nem `generate_csv.py`**: eles sobrescrevem os
  arquivos `subject1_*_feature_data.csv` em outro formato, e o `realtime_predictor.py`
  deixa de funcionar. Se isso acontecer, baixe os CSVs de novo do repositório.
- Todos os gestos vêm do arquivo **E2** (Exercise B) do Ninapro: no `Sort.py`, o
  bloco chamado `ex3` também lê o E2 de propósito.

## Problemas ao rodar
- **Aviso do Windows ("O Windows protegeu o computador")**: o `.exe` não tem
  assinatura digital. Clique em **Mais informações → Executar assim mesmo**.
- **O Firewall pergunta se o simulador pode acessar a rede**: permita. O programa
  só recebe mensagens do próprio computador (127.0.0.1, porta 5005).
- **A mão não se mexe**: confira se o `.exe` foi aberto **antes** de apertar
  ENTER no Python e se só há um simulador aberto.
- **`ModuleNotFoundError`**: o `venv` não está ativado. Rode `venv\Scripts\activate`.

## Estrutura
- `python/`: rede neural, treino, avaliação e envio dos gestos por UDP
- `unity/Scripts/`: scripts do simulador, só para consulta (como os gestos chegam
  por UDP e viram poses da mão). O projeto Unity completo não está incluído porque usa
  assets de terceiros; para testar, use o `.exe` da página **Releases**.

### Como a rede conversa com o Unity
O Python envia por UDP o **número da classe da rede** (0 a 14). No Unity, a tabela
`CLASSE_PARA_CASE` em `ControleSimuladorPrótese.cs` traduz esse número para o `case`
da pose correspondente: os cases seguem a ordem da foto do Ninapro (case 0 = B1,
case 1 = B2, …) e os cases 15, 16 e 17 são, respectivamente, Repouso, B16 e B17.
**Se a ordem das classes mudar no `Sort.py`, essa tabela precisa ser atualizada.**

## Como citar
TEIXEIRA, J. C.; XAVIER, K. T.; SCHWARTZ, L. M. **Gêmeo digital para simulação e controle de
próteses mioelétricas em tempo real**. 2026. Trabalho de Conclusão de Curso (Bacharelado em
Ciência da Computação) – Universidade Paulista, Araraquara, 2026.

## Créditos
- **Base de dados:** Ninapro DB1 (Atzori et al.). Os arquivos da base não estão incluídos;
  baixe-os no site oficial: https://ninapro.hevs.ch/
- **Código base de classificação:** Louis Chapo-Saunders,
  *Machine-Learning-Technologies-on-EMG-for-Hand-Gesture-Recognition*
  (repositório original: https://github.com/louisc-s/Machine-Learning-Technologies-on-EMG-for-Hand-Gesture-Recognition; ver `python/README_original.md`).
  Os arquivos `Functions.py` e `Sort.py` vêm desse código, com alterações das autoras;
  os demais scripts foram desenvolvidos pelas autoras.
- **Modelo da mão:** Handy Hands, da Switchboard Studios (Unity Asset Store). O pacote não está
  incluído no código-fonte; o executável em *Releases* já contém o modelo compilado.
