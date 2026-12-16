using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem.UI;

public class InterfaceJogo : MonoBehaviour
{
    public Button continuar, novo, carregar, sair, salvar, menu;
    public GameObject painelPausa, painelVitoria;
    public Text placar, resultado, aviso;

    private enum ModoSlots { Salvar, Carregar }

    private Jogo jogo;
    private Fase fase;
    private GameObject canvasSlots;
    private GameObject dialogoSlots;
    private Text statusSlots;
    private ModoSlots modoSlots;

    private Font fonte;

    void Start()
    {
        foreach (var texto in FindObjectsByType<Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (!texto.font) texto.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        fonte = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        jogo = Jogo.Obter();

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
            if (carregar) carregar.onClick.AddListener(() => AbrirMenuSlots(ModoSlots.Carregar));
        }
        else
        {
            // Interface da fase: salvar e carregar abrem o seletor de três slots.
            fase = Fase.Atual;
            if (!fase) return;

            if (salvar) salvar.onClick.AddListener(() => AbrirMenuSlots(ModoSlots.Salvar));
            if (carregar) carregar.onClick.AddListener(() => AbrirMenuSlots(ModoSlots.Carregar));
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

    private void AbrirMenuSlots(ModoSlots modo)
    {
        FecharMenuSlots();
        modoSlots = modo;

        var raiz = new GameObject("Menu de Slots", typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(GraphicRaycaster));
        raiz.layer = 5;
        // Canvas em nível de cena para garantir dimensões de tela cheia.
        canvasSlots = raiz;

        var canvas = raiz.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.overrideSorting = true;
        canvas.sortingOrder = 100;

        var escala = raiz.GetComponent<CanvasScaler>();
        escala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escala.referenceResolution = new Vector2(1280, 720);
        escala.matchWidthOrHeight = 0.5f;

        var raizRect = raiz.GetComponent<RectTransform>();
        raizRect.anchorMin = Vector2.zero;
        raizRect.anchorMax = Vector2.one;
        raizRect.offsetMin = Vector2.zero;
        raizRect.offsetMax = Vector2.zero;

        CriarImagem(raiz.transform, "Fundo", new Vector2(0, 0), Vector2.zero,
            new Color(0.015f, 0.025f, 0.04f, 0.88f), true);

        var painel = CriarImagem(raiz.transform, "Painel principal", Vector2.zero,
            new Vector2(790, 620), new Color(0.045f, 0.075f, 0.11f, 0.99f), false);

        CriarTexto(painel, modo == ModoSlots.Salvar ? "SALVAR JOGO" : "CARREGAR JOGO",
            new Vector2(0, 260), new Vector2(700, 58), 38, TextAnchor.MiddleCenter,
            Color.white, FontStyle.Bold);

        CriarTexto(painel,
            modo == ModoSlots.Salvar
                ? "Escolha um dos três espaços para guardar seu progresso."
                : "Selecione um salvamento para continuar sua partida.",
            new Vector2(0, 215), new Vector2(700, 38), 18, TextAnchor.MiddleCenter,
            new Color(0.72f, 0.80f, 0.88f), FontStyle.Normal);

        for (int slot = 1; slot <= 3; slot++)
            CriarCartaoSlot(painel, slot, 105 - ((slot - 1) * 125));

        statusSlots = CriarTexto(painel, "", new Vector2(0, -224), new Vector2(690, 36),
            16, TextAnchor.MiddleCenter, new Color(1f, 0.75f, 0.45f), FontStyle.Normal);

        CriarBotao(painel, "Voltar", "VOLTAR", new Vector2(0, -274),
            new Vector2(210, 48), FecharMenuSlots, new Color(0.20f, 0.28f, 0.37f));
    }

    private void CriarCartaoSlot(Transform pai, int slot, float y)
    {
        bool temArquivo = SaveSystem.SlotTemArquivo(slot);
        SaveData dados = SaveSystem.LerSlot(slot, out _);
        bool valido = dados != null;

        var cartao = CriarImagem(pai, $"Cartao Slot {slot}", new Vector2(0, y),
            new Vector2(700, 104), new Color(0.085f, 0.13f, 0.18f, 1f), false);

        string titulo = $"SLOT {slot:00}";
        if (valido) titulo += "   •   OCUPADO";
        else titulo += temArquivo ? "   •   ARQUIVO INVÁLIDO" : "   •   VAZIO";

        CriarTexto(cartao, titulo, new Vector2(-145, 25), new Vector2(380, 32),
            21, TextAnchor.MiddleLeft,
            valido ? new Color(0.55f, 0.88f, 0.72f) : Color.white, FontStyle.Bold);

        string detalhe;
        if (valido)
        {
            string data = ObterDataFormatada(slot, dados);
            string progresso = $"{dados.coletadas.Length} moedas  •  {dados.pontos} pontos";
            string marco = dados.final ? "Fase concluída" : (dados.checkpoint ? "Checkpoint" : "Início da fase");
            detalhe = $"{dados.fase}  •  {marco}\n{progresso}  •  {data}";
        }
        else
        {
            detalhe = temArquivo
                ? "O arquivo existe, mas não pôde ser lido. Você pode substituí-lo ou apagá-lo."
                : "Nenhum salvamento neste espaço.";
        }

        CriarTexto(cartao, detalhe, new Vector2(-145, -19), new Vector2(380, 48),
            14, TextAnchor.MiddleLeft, new Color(0.72f, 0.78f, 0.84f), FontStyle.Normal);

        string textoAcao = modoSlots == ModoSlots.Salvar
            ? (temArquivo ? "SUBSTITUIR" : "SALVAR")
            : "CARREGAR";

        var acao = CriarBotao(cartao, "Ação", textoAcao, new Vector2(170, 0),
            new Vector2(125, 44),
            () => AcaoSlot(slot, temArquivo),
            modoSlots == ModoSlots.Carregar && !valido
                ? new Color(0.22f, 0.27f, 0.31f)
                : new Color(0.12f, 0.37f, 0.55f));

        if (modoSlots == ModoSlots.Carregar && !valido)
            acao.interactable = false;

        var apagar = CriarBotao(cartao, "Apagar", "APAGAR", new Vector2(280, 0),
            new Vector2(90, 44), () => ConfirmarExclusao(slot),
            new Color(0.48f, 0.19f, 0.18f));

        apagar.interactable = temArquivo;
        if (!temArquivo)
            apagar.GetComponent<Image>().color = new Color(0.20f, 0.23f, 0.26f);
    }

    private string ObterDataFormatada(int slot, SaveData dados)
    {
        DateTime data;

        if (!string.IsNullOrWhiteSpace(dados.salvoEm)
            && DateTime.TryParse(dados.salvoEm, CultureInfo.InvariantCulture,
                DateTimeStyles.RoundtripKind, out data))
            return data.ToLocalTime().ToString("dd/MM/yyyy HH:mm");

        data = SaveSystem.DataModificacaoSlot(slot);
        return data == DateTime.MinValue ? "Data desconhecida" : data.ToString("dd/MM/yyyy HH:mm");
    }

    private void AcaoSlot(int slot, bool temArquivo)
    {
        if (modoSlots == ModoSlots.Carregar)
        {
            if (jogo.Carregar(slot))
                return;

            if (statusSlots)
                statusSlots.text = "Não foi possível carregar esse slot. O arquivo pode estar inválido.";
            return;
        }

        if (temArquivo)
        {
            MostrarConfirmacao(
                $"SUBSTITUIR SLOT {slot:00}?",
                "O salvamento atual desse espaço será substituído. Essa ação não pode ser desfeita.",
                () => SalvarNoSlot(slot));
        }
        else
        {
            SalvarNoSlot(slot);
        }
    }

    private void SalvarNoSlot(int slot)
    {
        bool sucesso = SaveSystem.SalvarSlot(slot, jogo.marco);
        FecharMenuSlots();

        if (fase)
            fase.Aviso(sucesso ? $"Jogo salvo no Slot {slot:00}." : "Não foi possível salvar o jogo.");
    }

    private void ConfirmarExclusao(int slot)
    {
        MostrarConfirmacao(
            $"APAGAR SLOT {slot:00}?",
            "O progresso desse espaço será excluído permanentemente.",
            () =>
            {
                bool sucesso = SaveSystem.ExcluirSlot(slot);
                FecharMenuSlots();
                AbrirMenuSlots(modoSlots);

                if (statusSlots)
                    statusSlots.text = sucesso
                        ? $"Slot {slot:00} apagado."
                        : "Não foi possível apagar esse slot.";
            });
    }

    private void MostrarConfirmacao(string titulo, string mensagem, Action confirmar)
    {
        if (dialogoSlots)
            Destroy(dialogoSlots);

        // A camada de confirmação ocupa todo o Canvas, não apenas um RectTransform 100x100.
        var fundo = CriarImagem(canvasSlots.transform, "Confirmação - Escurecimento",
            Vector2.zero, Vector2.zero, new Color(0, 0, 0, 0.68f), true);
        dialogoSlots = fundo.gameObject;

        var popup = CriarImagem(fundo, "Caixa de confirmação", Vector2.zero,
            new Vector2(520, 245), new Color(0.055f, 0.085f, 0.12f, 1f), false);

        CriarTexto(popup, titulo, new Vector2(0, 74), new Vector2(460, 48),
            26, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);

        CriarTexto(popup, mensagem, new Vector2(0, 12), new Vector2(450, 72),
            17, TextAnchor.MiddleCenter, new Color(0.78f, 0.83f, 0.88f), FontStyle.Normal);

        CriarBotao(popup, "Confirmar", "CONFIRMAR", new Vector2(-115, -82),
            new Vector2(190, 48), () =>
            {
                confirmar?.Invoke();
            }, new Color(0.12f, 0.40f, 0.56f));

        CriarBotao(popup, "Cancelar", "CANCELAR", new Vector2(115, -82),
            new Vector2(190, 48), () =>
            {
                Destroy(dialogoSlots);
                dialogoSlots = null;
            }, new Color(0.25f, 0.30f, 0.36f));
    }

    private void FecharMenuSlots()
    {
        if (canvasSlots)
            Destroy(canvasSlots);

        canvasSlots = null;
        dialogoSlots = null;
        statusSlots = null;
    }

    private RectTransform CriarImagem(Transform pai, string nome, Vector2 posicao,
        Vector2 tamanho, Color cor, bool preencher)
    {
        var objeto = new GameObject(nome, typeof(RectTransform), typeof(Image));
        objeto.layer = 5;
        var rect = objeto.GetComponent<RectTransform>();
        rect.SetParent(pai, false);

        if (preencher)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
        else
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = tamanho;
            rect.anchoredPosition = posicao;
        }

        objeto.GetComponent<Image>().color = cor;
        return rect;
    }

    private Text CriarTexto(Transform pai, string conteudo, Vector2 posicao,
        Vector2 tamanho, int tamanhoFonte, TextAnchor alinhamento, Color cor, FontStyle estilo)
    {
        var objeto = new GameObject("Texto", typeof(RectTransform), typeof(Text));
        objeto.layer = 5;
        var rect = objeto.GetComponent<RectTransform>();
        rect.SetParent(pai, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = tamanho;
        rect.anchoredPosition = posicao;

        var texto = objeto.GetComponent<Text>();
        texto.font = fonte;
        texto.text = conteudo;
        texto.fontSize = tamanhoFonte;
        texto.alignment = alinhamento;
        texto.color = cor;
        texto.fontStyle = estilo;
        texto.horizontalOverflow = HorizontalWrapMode.Wrap;
        texto.verticalOverflow = VerticalWrapMode.Overflow;
        texto.raycastTarget = false;
        return texto;
    }

    private Button CriarBotao(Transform pai, string nome, string legenda,
        Vector2 posicao, Vector2 tamanho, Action acao, Color cor)
    {
        var objeto = new GameObject(nome, typeof(RectTransform), typeof(Image), typeof(Button));
        objeto.layer = 5;
        var rect = objeto.GetComponent<RectTransform>();
        rect.SetParent(pai, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = tamanho;
        rect.anchoredPosition = posicao;

        var imagem = objeto.GetComponent<Image>();
        imagem.color = cor;

        var botao = objeto.GetComponent<Button>();
        botao.targetGraphic = imagem;
        botao.transition = Selectable.Transition.ColorTint;

        ColorBlock cores = botao.colors;
        cores.normalColor = cor;
        cores.highlightedColor = Color.Lerp(cor, Color.white, 0.18f);
        cores.pressedColor = Color.Lerp(cor, Color.black, 0.18f);
        cores.selectedColor = cores.highlightedColor;
        cores.disabledColor = new Color(cor.r, cor.g, cor.b, 0.45f);
        botao.colors = cores;

        botao.onClick.AddListener(() => acao?.Invoke());

        CriarTexto(rect, legenda, Vector2.zero, tamanho - new Vector2(12, 8),
            15, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);

        return botao;
    }

    private void Atualizar()
    {
        if (!fase)
            return;

        painelPausa.SetActive(fase.pausa);
        painelVitoria.SetActive(fase.venceu);

        string conta = $"Moedas {fase.coletadas.Count}/{fase.moedas.Length}     Pontos {fase.pontos}/{fase.maximo}";
        placar.text = fase.gameObject.scene.name + "     " + conta;
        aviso.text = fase.mensagem;

        if (fase.venceu)
        {
            resultado.text = (string.IsNullOrEmpty(fase.proximaFase) ? "Jogo concluído!" : "Fase concluída!")
                + "\n\n" + conta + "\n\nEnter para "
                + (string.IsNullOrEmpty(fase.proximaFase) ? "voltar ao menu" : "avançar");
        }
    }

    void OnDestroy()
    {
        EventosJogo.Mudou -= Atualizar;
        FecharMenuSlots();
    }

    private void Sair()
    {
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}
