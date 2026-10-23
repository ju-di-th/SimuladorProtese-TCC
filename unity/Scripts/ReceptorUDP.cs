using System;
using System.Text;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using UnityEngine;

public class ReceptorUDP : MonoBehaviour
{
    private Thread receiveThread;
    private UdpClient client;
    private volatile bool rodando = false; // avisa a thread que é hora de parar

    [Header("Configuração de Rede")]
    public int port = 5005;

    // Trava: a thread de rede escreve e o Update do controle lê ao mesmo tempo
    private readonly object trava = new object();
    private int gestoRecebido = 0;
    private int pacotesRecebidos = 0; // conta cada pacote válido que chega
    private int pacotesLidos = 0;     // até qual pacote o controle já leu
    private int pacoteDaUltimaLeitura = 0;

    // Propriedades acessíveis pelo ControleSimulacao
    public int GestoRecebidoID
    {
        get
        {
            lock (trava)
            {
                pacoteDaUltimaLeitura = pacotesRecebidos; // lembra qual pacote foi lido
                return gestoRecebido;
            }
        }
    }

    public bool NovoDadoRecebido
    {
        get { lock (trava) return pacotesRecebidos != pacotesLidos; }
    }

    void Start()
    {
        // Sem isso o Unity pode pausar enquanto o foco está no terminal do Python
        Application.runInBackground = true;

        rodando = true;
        receiveThread = new Thread(new ThreadStart(ReceiveData));
        receiveThread.IsBackground = true;
        receiveThread.Start();

        Debug.Log("Receptor UDP iniciado na porta " + port + ". Aguardando sinal...");
    }

    private void ReceiveData()
{
    try
    {
        client = new UdpClient(port);
    }
    catch (Exception e)
    {
        // Ex.: porta ainda ocupada por outro programa ou por um Play anterior
        Debug.LogError("Não foi possível abrir a porta UDP " + port + ": " + e.Message);
        return;
    }

    while (rodando)
    {
        try
        {
            IPEndPoint anyIP = new IPEndPoint(IPAddress.Any, 0);
            byte[] data = client.Receive(ref anyIP);

            // Esvazia o buffer do socket para garantir que pegamos a mensagem mais RECENTE
            while (client.Available > 0)
            {
                data = client.Receive(ref anyIP);
            }

            string text = Encoding.UTF8.GetString(data).Trim();

            if (int.TryParse(text, out int gesto))
            {
                lock (trava)
                {
                    gestoRecebido = gesto;
                    pacotesRecebidos++;
                }
            }
        }
        catch (Exception e)
        {
            // Fechar o socket no EncerrarConexao destrava o Receive com uma exceção: aí é só sair
            if (!rodando) break;
            Debug.LogWarning("Erro no UDP: " + e.Message);
        }
    }
}

    // Função para o ControleSimulacao avisar que já leu o dado.
    // Só marca como lido o pacote que o controle realmente leu: se outro chegou
    // nesse meio-tempo, NovoDadoRecebido continua true e ele é lido no próximo frame.
    public void ResetarFlag()
    {
        lock (trava)
        {
            pacotesLidos = pacoteDaUltimaLeitura;
        }
    }

    void OnDisable()
    {
        EncerrarConexao();
    }

    void OnDestroy()
    {
        EncerrarConexao();
    }

    void OnApplicationQuit()
    {
        EncerrarConexao();
    }

    private void EncerrarConexao()
    {
        rodando = false;

        if (client != null)
        {
            client.Close(); // destrava o Receive() e a thread termina sozinha
            client = null;
        }

        if (receiveThread != null)
        {
            receiveThread.Join(200); // espera a thread sair (no lugar do Abort, que falha no Unity)
            receiveThread = null;
        }
    }

}
