import socket
import numpy as np
import tensorflow as tf
import Functions as fn  # O seu arquivo de leitura corrigido!

# Configurações de Rede UDP (Devem bater com o script do Unity)
UDP_IP = "127.0.0.1"
UDP_PORT = 5005

# Limiar de confiança para segurança (80%)
LIMIAR_CONFIANCA = 0.80

# Embaralhar a ordem das amostras de teste (True = ordem diferente a cada execução,
# False = ordem do arquivo, agrupada por gesto: 0 0 0 1 2 2 ...)
EMBARALHAR = True

# Guardar o último gesto enviado para evitar movimentos bruscos caso a IA hesite
ultimo_gesto_seguro = 0

# 1. CARREGAR O NOVO "CÉREBRO" TREINADO COM CLASS WEIGHT
print("=== CARREGANDO MODELO DE IA ===")
try:
    model = tf.keras.models.load_model('cerebro_geral_protese.h5')
    print("[OK] Modelo 'cerebro_geral_protese.h5' carregado com sucesso!")
except Exception as e:
    print(f"[ERRO] Falha ao carregar o modelo: {e}")
    exit()

# 2. CARREGAR OS DADOS DE TESTE (Para simulação do sinal do sensor)
print("\n=== CARREGANDO DADOS DE EMG (TESTE) ===")
try:
    X_test_raw, y_test_raw = fn.inputstargets(1, "test")
    X_test = np.array(X_test_raw)
    y_test = np.array(y_test_raw)

    # Transpõe para o formato (Amostras, 40, 10) igual ao treinamento
    X_test = X_test.transpose(0, 2, 1)
    if len(X_test.shape) == 3:
        X_test = np.expand_dims(X_test, axis=-1)

    # Embaralha amostras e rótulos juntos (a mesma ordem para os dois, para o "Rótulo Real" continuar certo)
    if EMBARALHAR:
        ordem = np.random.permutation(len(X_test))
        X_test, y_test = X_test[ordem], y_test[ordem]

    print(f"[OK] {len(X_test)} amostras de teste carregadas com sucesso!" + (" (ordem embaralhada)" if EMBARALHAR else ""))
except Exception as e:
    print(f"[ERRO] Falha ao carregar dados de teste: {e}")
    exit()

# Aquece o modelo: a primeira chamada do predict é bem mais lenta que as outras
model(np.expand_dims(X_test[0], axis=0), training=False)

# 3. INICIALIZAR CONEXÃO UDP
print("\n=== INICIANDO TRANSMISSÃO UDP ===")
sock = socket.socket(socket.AF_INET, socket.SOCK_DGRAM)
print(f"Conectado ao Unity em {UDP_IP}:{UDP_PORT}")

try:
    print("\n" + "="*60)
    print("MODO PASSO A PASSO ATIVADO (COM FILTRO DE SEGURANÇA 80%)")
    print("-> Pressione ENTER sem digitar nada para a IA classificar e enviar.")
    print("-> Digite um número de 0 a 14 para forçar manualmente.")
    print("="*60 + "\n")

    for i in range(len(X_test)):
        # =====================================================================
        # ⌨️ DECISÃO (IA COM FILTRO OU MANUAL) - agora ANTES da predição.
        # Antes a predição era mostrada e só enviada no ENTER seguinte, então o
        # terminal ficava sempre um gesto à frente do Unity.
        # =====================================================================
        print(f"Passo {i+1} de {len(X_test)} | Opções: [ENTER] IA classifica e envia | [0-14] Força um Gesto Manual")
        comando = input("👉 Escolha: ").strip()

        janela_sensor = np.expand_dims(X_test[i], axis=0)

        # 1. IA faz a predição
        # model(...) dá o mesmo resultado que model.predict, mas ~10x mais rápido para uma amostra só
        predicao = model(janela_sensor, training=False).numpy()[0] # Pega o vetor de probabilidades
        gesto_previsto = int(np.argmax(predicao))
        certeza_ia = predicao[gesto_previsto] # Qual a probabilidade do maior elemento

        # Obter rótulo real
        try:
            if len(y_test[i].shape) > 0 and y_test[i].shape[0] > 1:
                rotulo_real = int(np.argmax(y_test[i]))
            else:
                rotulo_real = int(y_test[i].flatten()[0])
        except Exception:
            rotulo_real = "Não disponível"

        amplitude_media = np.mean(np.abs(X_test[i]))

        # =====================================================================
        # 🔍 EXIBIÇÃO NO TERMINAL (COM MÉTRICA DE CONFIANÇA)
        # =====================================================================
        print("\n" + "─"*60)
        print(f"📍 PASSO {i+1} de {len(X_test)}")
        print(f"MAV do Sinal (Atividade Elétrica): {amplitude_media:.6f}")
        print(f"Rótulo Real no Dataset (Verdade):   {rotulo_real}")
        print(f"Sugestão da IA:                    Gesto {gesto_previsto}")
        print(f"Confiança da IA nesse gesto:       {certeza_ia * 100:.2f}%")

        # Aplica a regra de segurança do limiar de 80%
        if certeza_ia >= LIMIAR_CONFIANCA:
            gesto_decidido = gesto_previsto
            print(f"✅ CONFIANÇA ALTA ({certeza_ia*100:.1f}% >= 80%). Gesto liberado!")
        else:
            # Se for menor que 80%, mantém o último gesto estável (ou repouso 0 se for o primeiro frame)
            gesto_decidido = ultimo_gesto_seguro
            print(f"⚠️ CONFIANÇA BAIXA ({certeza_ia*100:.1f}% < 80%).")
            print(f"   [SEGURANÇA] Bloqueando alteração brusca. Mantendo Gesto {gesto_decidido} anterior.")

        if comando.isdigit() and 0 <= int(comando) <= 14:
            gesto_enviar = int(comando)
            print(f"\n🎮 [MODO MANUAL] Sobrescrevendo... Forçando GESTO {gesto_enviar} no Unity!")
        else:
            gesto_enviar = gesto_decidido
            print(f"\n🤖 [MODO IA AUTÔNOMO] Enviando: GESTO {gesto_enviar}")

        # Atualiza o histórico para o próximo passo
        ultimo_gesto_seguro = gesto_enviar

        # Envia ao Unity
        sock.sendto(str(gesto_enviar).encode(), (UDP_IP, UDP_PORT))
        print(f"📡 UDP: Sinal '{gesto_enviar}' enviado com sucesso!")
        print("─"*60 + "\n")

except KeyboardInterrupt:
    print("\n=== TRANSMISSÃO TERMINADA ===")
finally:
    sock.close()

