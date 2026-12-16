using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem.UI;

public class InterfaceJogo : MonoBehaviour
{
    public Button continuar, novo, carregar, sair, salvar, menu;
    public GameObject painelPausa, painelVitoria;
    public Text placar, resultado, aviso;

    private Jogo jogo;
    private Fase fase;
    private SaveSlotsMenu menuSlots;

    void Start()
    {
        foreach (var texto in FindObjectsByType<Text>(
            FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (!texto.font)
                texto.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        jogo = Jogo.Obter();

        // O menu de slots já existe na cena, mesmo começando desativado.
        menuSlots = FindFirstObjectByType<SaveSlotsMenu>(FindObjectsInactive.Include);

        if (!GetComponent<InputSystemUIInputModule>())
            gameObject.AddComponent<InputSystemUIInputModule>();

        if (novo)
        {
            // Menu principal: Continuar usa o autosave separado dos três slots manuais.
            if (continuar)
            {
                continuar.gameObject.SetActive(SaveSystem.LerAutosave(out _) != null);
                continuar.onClick.AddListener(Continuar);
            }

            novo.onClick.AddListener(jogo.Novo);
            if (sair) sair.onClick.AddListener(Sair);
            if (carregar) carregar.onClick.AddListener(() => AbrirMenuSlots(false));
        }
        else
        {
            // Interface da fase: salvar e carregar abrem o menu presente na Hierarchy.
            fase = Fase.Atual;
            if (!fase) return;

            if (salvar) salvar.onClick.AddListener(() => AbrirMenuSlots(true));
            if (carregar) carregar.onClick.AddListener(() => AbrirMenuSlots(false));
            if (menu) menu.onClick.AddListener(() => jogo.Ir("MenuPrincipal"));

            EventosJogo.Mudou += Atualizar;
            Atualizar();
        }
    }

    private void Continuar()
    {
        if (!jogo.ContinuarAutosave() && aviso)
            aviso.text = "Não existe um autosave válido.";
    }

    private void AbrirMenuSlots(bool modoSalvar)
    {
        if (menuSlots)
        {
            menuSlots.Abrir(modoSalvar, jogo, fase);
            return;
        }

        if (aviso)
            aviso.text = "O menu de slots não foi encontrado nesta cena.";
    }

    private void Atualizar()
    {
        if (!fase)
            return;

        if (painelPausa)
            painelPausa.SetActive(fase.pausa);

        if (painelVitoria)
            painelVitoria.SetActive(fase.venceu);

        string conta =
            $"Moedas {fase.coletadas.Count}/{fase.moedas.Length}     Pontos {fase.pontos}/{fase.maximo}";

        if (placar)
            placar.text = fase.gameObject.scene.name + "     " + conta;

        if (aviso)
            aviso.text = fase.mensagem;

        if (fase.venceu && resultado)
        {
            resultado.text =
                (string.IsNullOrEmpty(fase.proximaFase) ? "Jogo concluído!" : "Fase concluída!")
                + "\n\n" + conta + "\n\nEnter para "
                + (string.IsNullOrEmpty(fase.proximaFase) ? "voltar ao menu" : "avançar");
        }
    }

    void OnDestroy()
    {
        EventosJogo.Mudou -= Atualizar;
    }

    private void Sair()
    {
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}
