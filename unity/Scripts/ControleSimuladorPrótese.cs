using UnityEngine;

public class ControleSimuladorPrótese : MonoBehaviour
{
    [Header("Conexão UDP")]
    public ReceptorUDP receptorUDP; // 👈 Conexão com o receptor da rede neural

    [Header("Velocidade de Transição Suave")]
    public float velocidadeTransicao = 6f;

    [Header("Estado Atual")]
    [Range(0, 17)] public int gestoAtivo = 0;
    private int gestoAnterior = -1;

    // Tradução: número que a rede neural manda -> case do switch abaixo.
    // A rede segue a numeração do Sort.py (asign_ex2_gesture / asign_ex3_gesture), não a ordem da foto.
    private static readonly int[] CLASSE_PARA_CASE =
    {
        15, // rede 0  = Repouso                           -> case 15
         4, // rede 1  = B5  Abduction of all fingers      -> case 4
         5, // rede 2  = B6  Fist                          -> case 5
         6, // rede 3  = B7  Pointing index                -> case 6
        10, // rede 4  = B11 Supination (little finger)    -> case 10
        11, // rede 5  = B12 Pronation (little finger)     -> case 11
        12, // rede 6  = B13 Wrist flexion                 -> case 12
        13, // rede 7  = B14 Wrist extension               -> case 13
        14, // rede 8  = B15 Wrist radial deviation        -> case 14
        16, // rede 9  = B16 Wrist ulnar deviation         -> case 16
         0, // rede 10 = B1  Thumb up                      -> case 0
         1, // rede 11 = B2  Extension of index and middle -> case 1
         3, // rede 12 = B4  Thumb opposing little finger  -> case 3
        7, // rede 13 = Adduction of extended fingers      -> case 7
        17  // rede 14 = B17 Wrist extension, closed hand  -> case 17
    };

    [Header("Juntas do Indicador")]
    public Transform index_01; public Transform index_02; public Transform index_03;

    [Header("Juntas do Médio")]
    public Transform middle_01; public Transform middle_02; public Transform middle_03;

    [Header("Juntas do Anelar")]
    public Transform ring_01; public Transform ring_02; public Transform ring_03;

    [Header("Juntas do Mínimo")]
    public Transform pinky_01; public Transform pinky_02; public Transform pinky_03;

    [Header("Juntas do Polegar")]
    public Transform thumb_01; public Transform thumb_02; public Transform thumb_03;

    [Header("Nó do Punho")]
    public Transform punho_no;

    // Rotações Alvo para interpolação limpa
    private Quaternion[] rotAlvoIndicador = new Quaternion[3];
    private Quaternion[] rotAlvoMedio = new Quaternion[3];
    private Quaternion[] rotAlvoAnelar = new Quaternion[3];
    private Quaternion[] rotAlvoMinimo = new Quaternion[3];
    private Quaternion[] rotAlvoPolegar = new Quaternion[3];
    private Quaternion rotAlvoPunho;

    void Start()
    {
        gestoAtivo = 15; // Começa em repouso (case 15), e não no joinha (case 0
        ResetarEixosAlvo();
    }

    void Update()
{
    // 1. Atualização instantânea via UDP
    if (receptorUDP != null && receptorUDP.NovoDadoRecebido)
    {
        int classeRede = receptorUDP.GestoRecebidoID;
        receptorUDP.ResetarFlag();

        // Converte o número da rede no case correspondente (ignora números fora da tabela)
        if (classeRede >= 0 && classeRede < CLASSE_PARA_CASE.Length)
        {
            int novoGesto = CLASSE_PARA_CASE[classeRede];

            if (novoGesto != gestoAtivo)
            {
                gestoAtivo = novoGesto;
                ProcessarComandoGesto(gestoAtivo);
                gestoAnterior = gestoAtivo;
            }
        }
    }
    // 2. Mudança manual via Inspector no Unity
    else if (gestoAtivo != gestoAnterior)
    {
        ProcessarComandoGesto(gestoAtivo);
        gestoAnterior = gestoAtivo;
    }

    // 3. Interpolação suave Slerp contínua
    AplicarMovimentoSuave();
}

    public void ProcessarComandoGesto(int id)
    {
        ResetarEixosAlvo();

        switch (id)
        {
            case 0: // Thumb up (Calibrado com juntas 01, 02 e 03 fechadas)
                // Sinal de joinha
                rotAlvoPunho = Quaternion.Euler(-85f, 0f, 0f);

                // Dedos 01, 02 e 03 fechados em -90 no Z
                ConfigurarDedoManual(rotAlvoIndicador, new Vector3(0, 0, -100f), new Vector3(0, 0, -100f), new Vector3(0, 0, -100f));
                ConfigurarDedoManual(rotAlvoMedio,     new Vector3(0, 0, -100f), new Vector3(0, 0, -100f), new Vector3(0, 0, -100f));
                ConfigurarDedoManual(rotAlvoAnelar,    new Vector3(0, 0, -100f), new Vector3(0, 0, -100f), new Vector3(0, 0, -100f));
                ConfigurarDedoManual(rotAlvoMinimo,    new Vector3(0, 0, -100f), new Vector3(0, 0, -100f), new Vector3(0, 0, -100f));

                // Polegar com +15 no X na junta 01
                ConfigurarDedoManual(rotAlvoPolegar,   new Vector3(20f, 80f, 50f), Vector3.zero, Vector3.zero);
                break;

            case 1: // Victory / Peace
                rotAlvoPunho = Quaternion.Euler(-85f, 0f, 0f);

                // Sinal de paz com polegar fechado
                ConfigurarDedoManual(rotAlvoIndicador, new Vector3(10, 0, 0f), new Vector3(0, 0, 0f), new Vector3(0, 0, 0f));
                ConfigurarDedoManual(rotAlvoMedio,     new Vector3(-10, 0, 0f), new Vector3(0, 0, 0f), new Vector3(0, 0, 0f));
                ConfigurarDedoManual(rotAlvoAnelar,    new Vector3(0, 0, -100f), new Vector3(0, 0, -100f), new Vector3(0, 0, -100f));
                ConfigurarDedoManual(rotAlvoMinimo,    new Vector3(0, 0, -100f), new Vector3(0, 0, -100f), new Vector3(0, 0, -100f));

                // Polegar fechado
                ConfigurarDedoManual(rotAlvoPolegar,   new Vector3(120f, 0f, -100f), new Vector3(0, 0, -70f), new Vector3(0, 0, -10f));
                break;

            case 2: // Flexion of ring and little finger
                rotAlvoPunho = Quaternion.Euler(-85f, 0f, 0f);

                // Dedos anelar e minimo fechados, sinal de paz com polegar aberto
                ConfigurarDedoManual(rotAlvoIndicador, new Vector3(10, 0, 0f), new Vector3(0, 0, 0f), new Vector3(0, 0, 0f));
                ConfigurarDedoManual(rotAlvoMedio,     new Vector3(-10, 0, 0f), new Vector3(0, 0, 0f), new Vector3(0, 0, 0f));
                ConfigurarDedoManual(rotAlvoAnelar,    new Vector3(0, 0, -100f), new Vector3(0, 0, -100f), new Vector3(0, 0, -100f));
                ConfigurarDedoManual(rotAlvoMinimo,    new Vector3(0, 0, -100f), new Vector3(0, 0, -100f), new Vector3(0, 0, -100f));

                // Polegar aberto
                ConfigurarDedoManual(rotAlvoPolegar,   new Vector3(20f, 80f, 50f), Vector3.zero, Vector3.zero);
                break;

            case 3: // Thumb opposition
                rotAlvoPunho = Quaternion.Euler(-85f, 0f, 0f);

                // Dedos indicador, médio, anelar e minimo abertos
                ConfigurarDedoManual(rotAlvoIndicador, new Vector3(10, 0, 0f), new Vector3(0, 0, 0f), new Vector3(0, 0, 0f));
                ConfigurarDedoManual(rotAlvoMedio,     new Vector3(-10, 0, 0f), new Vector3(0, 0, 0f), new Vector3(0, 0, 0f));
                ConfigurarDedoManual(rotAlvoAnelar,    new Vector3(-20, 0, 0f), new Vector3(0, 0, 0f), new Vector3(0, 0, 0f));
                ConfigurarDedoManual(rotAlvoMinimo,    new Vector3(-30, 0, 0f), new Vector3(0, 0, 0f), new Vector3(0, 0, 0f));

                // Polegar fechado
                ConfigurarDedoManual(rotAlvoPolegar,   new Vector3(-20f, 80f, -55f), new Vector3(0f, 0f, -85f), new Vector3(00f, 0f, -55f));
                break;

            case 4: // Abduction of all fingers
                rotAlvoPunho = Quaternion.Euler(-85f, 0f, 0f);

                // Dedos indicador, médio, anelar e minimo abertos
                ConfigurarDedoManual(rotAlvoIndicador, new Vector3(10, 0, 0f), new Vector3(0, 0, 0f), new Vector3(0, 0, 0f));
                ConfigurarDedoManual(rotAlvoMedio,     new Vector3(-10, 0, 0f), new Vector3(0, 0, 0f), new Vector3(0, 0, 0f));
                ConfigurarDedoManual(rotAlvoAnelar,    new Vector3(-20, 0, 0f), new Vector3(0, 0, 0f), new Vector3(0, 0, 0f));
                ConfigurarDedoManual(rotAlvoMinimo,    new Vector3(-30, 0, 0f), new Vector3(0, 0, 0f), new Vector3(0, 0, 0f));

                // Polegar aberto
                ConfigurarDedoManual(rotAlvoPolegar,   new Vector3(20f, 80f, 50f), Vector3.zero, Vector3.zero);
                break;

            case 5: //\\\\
                rotAlvoPunho = Quaternion.Euler(-85f, 0f, 0f);

                // Dedos fechados
                ConfigurarDedoManual(rotAlvoIndicador, new Vector3(0, 0, -100f), new Vector3(0, 0, -100f), new Vector3(0, 0, -100f));
                ConfigurarDedoManual(rotAlvoMedio,     new Vector3(0, 0, -100f), new Vector3(0, 0, -100f), new Vector3(0, 0, -100f));
                ConfigurarDedoManual(rotAlvoAnelar,    new Vector3(0, 0, -100f), new Vector3(0, 0, -100f), new Vector3(0, 0, -100f));
                ConfigurarDedoManual(rotAlvoMinimo,    new Vector3(0, 0, -100f), new Vector3(0, 0, -100f), new Vector3(0, 0, -100f));

                // Polegar fechado
                // TESTE 1 - só rotação da base, MCP e IP zerados
                ConfigurarDedoManual(rotAlvoPolegar, new Vector3(10f, 35f, -45f), new Vector3(-15, 10, -40f), new Vector3(-25, 10, -70f));
                break;

            case 6: // Dedo apontando
                rotAlvoPunho = Quaternion.Euler(-85f, 0f, 0f);


                ConfigurarDedoManual(rotAlvoIndicador, new Vector3(10, 10, -10f), new Vector3(0, 0, 0f), new Vector3(0, 0, 0f));
                ConfigurarDedoManual(rotAlvoMedio,     new Vector3(0, 0, -100f), new Vector3(0, 0, -100f), new Vector3(0, 0, -100f));
                ConfigurarDedoManual(rotAlvoAnelar,    new Vector3(0, 0, -100f), new Vector3(0, 0, -100f), new Vector3(0, 0, -100f));
                ConfigurarDedoManual(rotAlvoMinimo,    new Vector3(0, 0, -100f), new Vector3(0, 0, -100f), new Vector3(0, 0, -100f));

                // Polegar fechado
                ConfigurarDedoManual(rotAlvoPolegar, new Vector3(10f, 35f, -45f), new Vector3(0f, 10f, 0f), new Vector3(0f, 0f, 0f));
                break;

            case 7: // Adduction of extended fingers
                rotAlvoPunho = Quaternion.Euler(-85f, 0f, 0f);

                // Dedos indicador, médio, anelar e minimo abertos
                ConfigurarDedoManual(rotAlvoIndicador, new Vector3(-10, 0, 0f), new Vector3(0, 0, 0f), new Vector3(0, 0, 0f));
                ConfigurarDedoManual(rotAlvoMedio,     new Vector3(-10, 0, 0f), new Vector3(0, 0, 0f), new Vector3(0, 0, 0f));
                ConfigurarDedoManual(rotAlvoAnelar,    new Vector3(-10, 0, 0f), new Vector3(0, 0, 0f), new Vector3(0, 0, 0f));
                ConfigurarDedoManual(rotAlvoMinimo,    new Vector3(-10, 0, 0f), new Vector3(0, 0, 0f), new Vector3(0, 0, 0f));

                // Polegar aberto
                ConfigurarDedoManual(rotAlvoPolegar, new Vector3(-10f, 0f, 0f), new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f));
                break;

            // Movimentos de Punho
            case 8:
                rotAlvoPunho = Quaternion.Euler(-45f, 0f, 0f) * Quaternion.Euler(0f, -30f, 0f);

                // Dedos indicador, médio, anelar e minimo abertos
                ConfigurarDedoManual(rotAlvoIndicador, new Vector3(10, 0, 0f), new Vector3(0, 0, 0f), new Vector3(0, 0, 0f));
                ConfigurarDedoManual(rotAlvoMedio,     new Vector3(-10, 0, 0f), new Vector3(0, 0, 0f), new Vector3(0, 0, 0f));
                ConfigurarDedoManual(rotAlvoAnelar,    new Vector3(-20, 0, 0f), new Vector3(0, 0, 0f), new Vector3(0, 0, 0f));
                ConfigurarDedoManual(rotAlvoMinimo,    new Vector3(-30, 0, 0f), new Vector3(0, 0, 0f), new Vector3(0, 0, 0f));

                // Polegar aberto
                ConfigurarDedoManual(rotAlvoPolegar,   new Vector3(20f, 80f, 50f), Vector3.zero, Vector3.zero);
                break;

            case 9:
            rotAlvoPunho = Quaternion.Euler(-45f, 0f, 0f) * Quaternion.Euler(0f, 150f, 0f);

                // Dedos indicador, médio, anelar e minimo abertos
                ConfigurarDedoManual(rotAlvoIndicador, new Vector3(10, 0, 0f), new Vector3(0, 0, 0f), new Vector3(0, 0, 0f));
                ConfigurarDedoManual(rotAlvoMedio,     new Vector3(-10, 0, 0f), new Vector3(0, 0, 0f), new Vector3(0, 0, 0f));
                ConfigurarDedoManual(rotAlvoAnelar,    new Vector3(-20, 0, 0f), new Vector3(0, 0, 0f), new Vector3(0, 0, 0f));
                ConfigurarDedoManual(rotAlvoMinimo,    new Vector3(-30, 0, 0f), new Vector3(0, 0, 0f), new Vector3(0, 0, 0f));

                // Polegar aberto
                ConfigurarDedoManual(rotAlvoPolegar,   new Vector3(20f, 80f, 50f), Vector3.zero, Vector3.zero);
                break;

            case 10:
                rotAlvoPunho = Quaternion.Euler(-85f, 0f, 0f) * Quaternion.Euler(0f, 150f, 0f);

                // Dedos indicador, médio, anelar e minimo abertos
                ConfigurarDedoManual(rotAlvoIndicador, new Vector3(-10, 0, 0f), new Vector3(0, 0, 0f), new Vector3(0, 0, 0f));
                ConfigurarDedoManual(rotAlvoMedio,     new Vector3(-10, 0, 0f), new Vector3(0, 0, 0f), new Vector3(0, 0, 0f));
                ConfigurarDedoManual(rotAlvoAnelar,    new Vector3(-10, 0, 0f), new Vector3(0, 0, 0f), new Vector3(0, 0, 0f));
                ConfigurarDedoManual(rotAlvoMinimo,    new Vector3(-10, 0, 0f), new Vector3(0, 0, 0f), new Vector3(0, 0, 0f));

                // Polegar aberto
                ConfigurarDedoManual(rotAlvoPolegar, new Vector3(10f, 10f, 0f), new Vector3(0f, 10f, 0f), new Vector3(0f, 10f, 0f));
                break;

            case 11:
            rotAlvoPunho = Quaternion.Euler(-85f, 0f, 0f) * Quaternion.Euler(0f, -30f, 0f);

                // Dedos indicador, médio, anelar e minimo abertos
                ConfigurarDedoManual(rotAlvoIndicador, new Vector3(-10, 0, 0f), new Vector3(0, 0, 0f), new Vector3(0, 0, 0f));
                ConfigurarDedoManual(rotAlvoMedio,     new Vector3(-10, 0, 0f), new Vector3(0, 0, 0f), new Vector3(0, 0, 0f));
                ConfigurarDedoManual(rotAlvoAnelar,    new Vector3(-10, 0, 0f), new Vector3(0, 0, 0f), new Vector3(0, 0, 0f));
                ConfigurarDedoManual(rotAlvoMinimo,    new Vector3(-10, 0, 0f), new Vector3(0, 0, 0f), new Vector3(0, 0, 0f));

                // Polegar aberto
                ConfigurarDedoManual(rotAlvoPolegar, new Vector3(10f, 10f, 0f), new Vector3(0f, 10f, 0f), new Vector3(0f, 10f, 0f));
                break;

            case 12:
            rotAlvoPunho = Quaternion.Euler(0f, 75f, 0f) * Quaternion.Euler(0f, 0f, 0f) * Quaternion.Euler(0f, 0f, -40f);

                ConfigurarDedoManual(rotAlvoIndicador, new Vector3(0, 0, -70f), new Vector3(0, 0, 0f), new Vector3(0, 0, 0f));
                ConfigurarDedoManual(rotAlvoMedio,     new Vector3(0, 0, -70f), new Vector3(0, 0, 0f), new Vector3(0, 0, 0f));
                ConfigurarDedoManual(rotAlvoAnelar,    new Vector3(0, 0, -70f), new Vector3(0, 0, 0f), new Vector3(0, 0, 0f));
                ConfigurarDedoManual(rotAlvoMinimo,    new Vector3(0, 0, -70f), new Vector3(0, 0, 0f), new Vector3(0, 0, 0f));

                // Polegar aberto
                ConfigurarDedoManual(rotAlvoPolegar, new Vector3(30f, 30f, -60f), new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f));
                break;

            case 13:
            rotAlvoPunho = Quaternion.Euler(0f, -75f, 0f) * Quaternion.Euler(0f, 150f, 0f) * Quaternion.Euler(0f, 0f, 40f);

                ConfigurarDedoManual(rotAlvoIndicador, new Vector3(0, 0, 10f), new Vector3(0, 0, 0f), new Vector3(0, 0, 0f));
                ConfigurarDedoManual(rotAlvoMedio,     new Vector3(0, 0, 10f), new Vector3(0, 0, 0f), new Vector3(0, 0, 0f));
                ConfigurarDedoManual(rotAlvoAnelar,    new Vector3(0, 0, 10f), new Vector3(0, 0, 0f), new Vector3(0, 0, 0f));
                ConfigurarDedoManual(rotAlvoMinimo,    new Vector3(0, 0, 10f), new Vector3(0, 0, 0f), new Vector3(0, 0, 0f));

                // Polegar aberto
                ConfigurarDedoManual(rotAlvoPolegar, new Vector3(30f, 30f, -10f), new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f));
                break;

            case 14: rotAlvoPunho = Quaternion.Euler(25, 0, 0); break;

            case 15: // Repouso (rede 0) - mão relaxada, levemente fechada
                rotAlvoPunho = Quaternion.Euler(-85f, 0f, 0f);

                // Dedos levemente fletidos, um pouco mais do indicador para o mínimo
                ConfigurarDedoManual(rotAlvoIndicador, new Vector3(2, 0, -15f), new Vector3(0, 0, -20f), new Vector3(0, 0, -10f));
                ConfigurarDedoManual(rotAlvoMedio,     new Vector3(0, 0, -20f), new Vector3(0, 0, -25f), new Vector3(0, 0, -10f));
                ConfigurarDedoManual(rotAlvoAnelar,    new Vector3(-2, 0, -25f), new Vector3(0, 0, -30f), new Vector3(0, 0, -12f));
                ConfigurarDedoManual(rotAlvoMinimo,    new Vector3(-4, 0, -30f), new Vector3(0, 0, -30f), new Vector3(0, 0, -12f));

                // Polegar relaxado
                ConfigurarDedoManual(rotAlvoPolegar,   new Vector3(35f, 47f, 7f), new Vector3(0, 0, -10f), new Vector3(0, 0, -10f));
                break;

            case 16: // Wrist ulnar deviation (B16, rede 9) - espelho do case 14: mão em pé inclinada para o lado do mínimo
                rotAlvoPunho = Quaternion.Euler(-25f, 0f, 0f) * Quaternion.Euler(0f, -20f, 0f);

                ConfigurarDedoManual(rotAlvoPolegar, new Vector3(10f, 10f, 0f), new Vector3(0f, 10f, 0f), new Vector3(0f, 10f, 0f));
                break;

            case 17: // Wrist extension with closed hand (B17, rede 14) - mão fechada como no case 5, levantada como na foto
                rotAlvoPunho = Quaternion.Euler(-85f, 0f, 0f);

                // Dedos fechados
                ConfigurarDedoManual(rotAlvoIndicador, new Vector3(0, 0, -100f), new Vector3(0, 0, -100f), new Vector3(0, 0, -100f));
                ConfigurarDedoManual(rotAlvoMedio,     new Vector3(0, 0, -100f), new Vector3(0, 0, -100f), new Vector3(0, 0, -100f));
                ConfigurarDedoManual(rotAlvoAnelar,    new Vector3(0, 0, -100f), new Vector3(0, 0, -100f), new Vector3(0, 0, -100f));
                ConfigurarDedoManual(rotAlvoMinimo,    new Vector3(0, 0, -100f), new Vector3(0, 0, -100f), new Vector3(0, 0, -100f));

                // Polegar fechado
                ConfigurarDedoManual(rotAlvoPolegar, new Vector3(51f, 89f, 50f), new Vector3(-40, 0, -50f), new Vector3(0, 0, -61f));
                break;
        }
    }

    void ConfigurarDedoManual(Quaternion[] alvo, Vector3 eulerJunta1, Vector3 eulerJunta2, Vector3 eulerJunta3)
    {
        alvo[0] = Quaternion.Euler(eulerJunta1);
        alvo[1] = Quaternion.Euler(eulerJunta2);
        alvo[2] = Quaternion.Euler(eulerJunta3);
    }

    void ConfigurarDedo(Quaternion[] alvo, float x, float y, float zTotal)
    {
        float z1 = zTotal * 0.5f;
        float z2 = zTotal * 0.35f;
        float z3 = zTotal * 0.15f;

        alvo[0] = Quaternion.Euler(x, y, z1);
        alvo[1] = Quaternion.Euler(0, 0, z2);
        alvo[2] = Quaternion.Euler(0, 0, z3);
    }

    void ResetarEixosAlvo()
    {
        for (int i = 0; i < 3; i++)
        {
            rotAlvoIndicador[i] = Quaternion.identity;
            rotAlvoMedio[i]     = Quaternion.identity;
            rotAlvoAnelar[i]    = Quaternion.identity;
            rotAlvoMinimo[i]    = Quaternion.identity;
            rotAlvoPolegar[i]   = Quaternion.identity;
        }
        rotAlvoPunho = Quaternion.identity;
    }

    void AplicarMovimentoSuave()
    {
        float paso = Time.deltaTime * velocidadeTransicao;

        if (index_01) index_01.localRotation = Quaternion.Slerp(index_01.localRotation, rotAlvoIndicador[0], paso);
        if (index_02) index_02.localRotation = Quaternion.Slerp(index_02.localRotation, rotAlvoIndicador[1], paso);
        if (index_03) index_03.localRotation = Quaternion.Slerp(index_03.localRotation, rotAlvoIndicador[2], paso);

        if (middle_01) middle_01.localRotation = Quaternion.Slerp(middle_01.localRotation, rotAlvoMedio[0], paso);
        if (middle_02) middle_02.localRotation = Quaternion.Slerp(middle_02.localRotation, rotAlvoMedio[1], paso);
        if (middle_03) middle_03.localRotation = Quaternion.Slerp(middle_03.localRotation, rotAlvoMedio[2], paso);

        if (ring_01) ring_01.localRotation = Quaternion.Slerp(ring_01.localRotation, rotAlvoAnelar[0], paso);
        if (ring_02) ring_02.localRotation = Quaternion.Slerp(ring_02.localRotation, rotAlvoAnelar[1], paso);
        if (ring_03) ring_03.localRotation = Quaternion.Slerp(ring_03.localRotation, rotAlvoAnelar[2], paso);

        if (pinky_01) pinky_01.localRotation = Quaternion.Slerp(pinky_01.localRotation, rotAlvoMinimo[0], paso);
        if (pinky_02) pinky_02.localRotation = Quaternion.Slerp(pinky_02.localRotation, rotAlvoMinimo[1], paso);
        if (pinky_03) pinky_03.localRotation = Quaternion.Slerp(pinky_03.localRotation, rotAlvoMinimo[2], paso);

        if (thumb_01) thumb_01.localRotation = Quaternion.Slerp(thumb_01.localRotation, rotAlvoPolegar[0], paso);
        if (thumb_02) thumb_02.localRotation = Quaternion.Slerp(thumb_02.localRotation, rotAlvoPolegar[1], paso);
        if (thumb_03) thumb_03.localRotation = Quaternion.Slerp(thumb_03.localRotation, rotAlvoPolegar[2], paso);

        if (punho_no) punho_no.localRotation = Quaternion.Slerp(punho_no.localRotation, rotAlvoPunho, paso);
    }
}
