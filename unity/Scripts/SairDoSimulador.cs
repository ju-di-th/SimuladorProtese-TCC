using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// ESC fecha o simulador e F11 alterna entre janela e tela cheia.
// Não precisa colocar em nenhum objeto: ele se cria sozinho quando a cena carrega.
public class SairDoSimulador : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Criar()
    {
        var go = new GameObject("SairDoSimulador");
        go.AddComponent<SairDoSimulador>();
        DontDestroyOnLoad(go);

        // Abre em janela (com a barra do Windows: minimizar, maximizar e fechar).
        // O Unity guarda o último modo usado no registro, então forçamos aqui.
        if (!Application.isEditor)
            Screen.SetResolution(1280, 720, FullScreenMode.Windowed);
    }

    void Update()
    {
        if (TeclaApertada(true))
        {
            Debug.Log("[SairDoSimulador] ESC pressionado, fechando.");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        if (TeclaApertada(false))
        {
            bool janela = Screen.fullScreenMode == FullScreenMode.Windowed;
            if (janela)
                Screen.SetResolution(Display.main.systemWidth, Display.main.systemHeight, FullScreenMode.FullScreenWindow);
            else
                Screen.SetResolution(1280, 720, FullScreenMode.Windowed);
        }
    }

    // O projeto usa o Input System novo (Active Input Handling = Input System Package):
    // nele o Input.GetKeyDown antigo lança erro, por isso o ESC não funcionava.
    static bool TeclaApertada(bool esc)
    {
#if ENABLE_INPUT_SYSTEM
        var teclado = Keyboard.current;
        if (teclado == null) return false;
        return esc ? teclado.escapeKey.wasPressedThisFrame : teclado.f11Key.wasPressedThisFrame;
#else
        return Input.GetKeyDown(esc ? KeyCode.Escape : KeyCode.F11);
#endif
    }
}
