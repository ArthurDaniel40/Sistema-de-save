using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

public class InterfaceJogo : MonoBehaviour
{
    public Button continuar, novo, carregar, sair, salvar, menu;
    public GameObject painelPausa, painelVitoria;
    public Text placar, resultado, aviso;
    Jogo jogo;
    Fase fase;
    SaveSlotsMenu menuSlots;

    void Start()
    {
        foreach (var texto in FindObjectsByType<Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (!texto.font) texto.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        // Mantém apenas o módulo compatível com o Input System ativo no projeto.
        var entradaAntiga = GetComponent<StandaloneInputModule>();
        if (entradaAntiga)
        {
            entradaAntiga.enabled = false;
            Destroy(entradaAntiga);
        }

        var entradaUI = GetComponent<InputSystemUIInputModule>();
        if (!entradaUI) entradaUI = gameObject.AddComponent<InputSystemUIInputModule>();
        else if (entradaUI.actionsAsset == null) entradaUI.AssignDefaultActions();

        jogo = Jogo.Obter();
        menuSlots = FindFirstObjectByType<SaveSlotsMenu>(FindObjectsInactive.Include);

        if (novo)
        {
            if (continuar)
                continuar.gameObject.SetActive(SaveSystem.LerAutosave(out _) != null);

            // O seletor pode ser aberto mesmo quando os três espaços estão vazios.
            if (carregar) carregar.interactable = true;
        }
        else
        {
            fase = Fase.Atual;
            if (!fase) return;

            if (carregar) carregar.interactable = true;
            EventosJogo.Mudou += Atualizar;
            Atualizar();
        }
    }

    // Estes métodos estão ligados aos botões nas cenas.
    public void ContinuarJogo() => Ler(0);
    public void IniciarNovoJogo() => jogo.Novo();
    public void CarregarJogo() => AbrirMenuSlots(false);
    public void SairDoJogo() => Sair();
    public void SalvarJogo() => AbrirMenuSlots(true);

    public void VoltarAoMenu()
    {
        if (jogo) jogo.Ir("MenuPrincipal");
    }

    void AbrirMenuSlots(bool modoSalvar)
    {
        if (menuSlots)
        {
            menuSlots.Abrir(modoSalvar, jogo, fase);
            return;
        }

        const string erro = "O menu de slots não foi encontrado nesta cena.";
        if (fase) fase.Aviso(erro);
        else if (aviso) aviso.text = erro;
        else Debug.LogWarning(erro);
    }

    void Ler(int slot)
    {
        if (jogo.Carregar(slot)) return;

        const string erro = "Save inexistente ou inválido.";
        if (fase) fase.Aviso(erro);
        else if (aviso) aviso.text = erro;
        else Debug.LogWarning(erro);
    }

    void Atualizar()
    {
        if (!fase) return;
        if (painelPausa) painelPausa.SetActive(fase.pausa);
        if (painelVitoria) painelVitoria.SetActive(fase.venceu);

        string conta = $"Moedas {fase.coletadas.Count}/{fase.moedas.Length}     Pontos {fase.pontos}/{fase.maximo}";
        if (placar) placar.text = fase.gameObject.scene.name + "     " + conta;
        if (aviso) aviso.text = fase.mensagem;

        if (fase.venceu && resultado)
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
