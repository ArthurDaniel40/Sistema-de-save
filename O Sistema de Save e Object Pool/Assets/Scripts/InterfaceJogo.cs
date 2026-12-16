using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem.UI;

public class InterfaceJogo : MonoBehaviour
{
    public Button continuar, novo, carregar, sair, salvar, menu;
    public GameObject painelPausa, painelVitoria;
    public Text placar, resultado, aviso;
    Jogo jogo;
    Fase fase;

    void Start()
    {
        foreach (var texto in FindObjectsByType<Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (!texto.font) texto.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        jogo = Jogo.Obter();
        if (!GetComponent<InputSystemUIInputModule>()) gameObject.AddComponent<InputSystemUIInputModule>();
        if (novo)
        {
            continuar.gameObject.SetActive(SaveSystem.Ler(0, out _) != null);
            continuar.onClick.AddListener(() => Ler(0));
            novo.onClick.AddListener(jogo.Novo);
            sair.onClick.AddListener(Sair);
        }
        else
        {
            fase = Fase.Atual;
            if (!fase) return;
            salvar.onClick.AddListener(() => fase.Aviso(SaveSystem.Salvar(jogo.marco, true)
                ? "Jogo salvo" : "Falha ao salvar"));
            menu.onClick.AddListener(() => jogo.Ir("MenuPrincipal"));
            EventosJogo.Mudou += Atualizar;
            Atualizar();
        }
        carregar.onClick.AddListener(() => Ler(1));
    }

    void Ler(int slot)
    {
        if (jogo.Carregar(slot)) return;
        const string erro = "Save inexistente ou inválido.";
        if (fase) fase.Aviso(erro); else aviso.text = erro;
    }

    void Atualizar()
    {
        painelPausa.SetActive(fase.pausa);
        painelVitoria.SetActive(fase.venceu);
        string conta = $"Moedas {fase.coletadas.Count}/{fase.moedas.Length}     Pontos {fase.pontos}/{fase.maximo}";
        placar.text = fase.gameObject.scene.name + "     " + conta;
        aviso.text = fase.mensagem;
        if (fase.venceu)
            resultado.text = (string.IsNullOrEmpty(fase.proximaFase) ? "Jogo concluído!" : "Fase concluída!")
                + "\n\n" + conta + "\n\nEnter para " + (string.IsNullOrEmpty(fase.proximaFase) ? "voltar ao menu" : "avançar");
    }

    void OnDestroy() => EventosJogo.Mudou -= Atualizar;
    void Sair()
    {
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}
