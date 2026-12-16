using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Controla o menu de três slots. Toda a aparência fica montada na cena,
/// permitindo editar os objetos, textos, cores e dimensões pelo Inspector.
/// </summary>
public class SaveSlotsMenu : MonoBehaviour
{
    [Serializable]
    public class SlotView
    {
        public Text titulo;
        public Text detalhes;
        public Button acao;
        public Text textoAcao;
        public Button apagar;
    }

    [Header("Cabeçalho")]
    public Text tituloMenu;
    public Text subtituloMenu;
    public Text status;

    [Header("Cartões dos três slots")]
    public SlotView[] slots = new SlotView[3];

    [Header("Navegação")]
    public Button voltar;

    [Header("Janela de confirmação")]
    public GameObject confirmacao;
    public Text confirmacaoTitulo;
    public Text confirmacaoMensagem;
    public Button confirmar;
    public Button cancelar;

    private Jogo jogo;
    private Fase fase;
    private bool modoSalvar;
    private Action acaoPendente;

    /// <summary>Abre o painel em modo de salvamento ou carregamento.</summary>
    public void Abrir(bool salvar, Jogo jogoAtual, Fase faseAtual)
    {
        jogo = jogoAtual;
        fase = faseAtual;
        modoSalvar = salvar;

        gameObject.SetActive(true);

        if (confirmacao)
            confirmacao.SetActive(false);

        acaoPendente = null;

        if (tituloMenu)
            tituloMenu.text = modoSalvar ? "SALVAR JOGO" : "CARREGAR JOGO";

        if (subtituloMenu)
            subtituloMenu.text = modoSalvar
                ? "Escolha um dos três espaços para guardar seu progresso."
                : "Selecione um salvamento para continuar sua partida.";

        if (voltar)
        {
            voltar.onClick.RemoveAllListeners();
            voltar.onClick.AddListener(Fechar);
        }

        if (confirmar)
        {
            confirmar.onClick.RemoveAllListeners();
            confirmar.onClick.AddListener(ConfirmarAcao);
        }

        if (cancelar)
        {
            cancelar.onClick.RemoveAllListeners();
            cancelar.onClick.AddListener(CancelarAcao);
        }

        AtualizarSlots();
        DefinirStatus(string.Empty);
    }

    public void Fechar()
    {
        acaoPendente = null;

        if (confirmacao)
            confirmacao.SetActive(false);

        gameObject.SetActive(false);
    }

    private void AtualizarSlots()
    {
        if (slots == null)
            return;

        for (int i = 0; i < slots.Length; i++)
        {
            var slotView = slots[i];
            if (slotView == null)
                continue;

            int numero = i + 1;
            bool temArquivo = SaveSystem.SlotTemArquivo(numero);
            SaveData dados = SaveSystem.LerSlot(numero, out _);
            bool valido = dados != null;

            if (slotView.titulo)
            {
                string estado = valido ? "OCUPADO" : (temArquivo ? "ARQUIVO INVÁLIDO" : "VAZIO");
                slotView.titulo.text = $"SLOT {numero:00}   •   {estado}";
            }

            if (slotView.detalhes)
            {
                if (valido)
                {
                    string data = ObterDataFormatada(numero, dados);
                    int moedas = dados.coletadas != null ? dados.coletadas.Length : 0;
                    string marco = dados.final
                        ? "Fase concluída"
                        : (dados.checkpoint ? "Checkpoint" : "Início da fase");

                    slotView.detalhes.text =
                        $"{dados.fase}  •  {marco}\n{moedas} moedas  •  {dados.pontos} pontos  •  {data}";
                }
                else
                {
                    slotView.detalhes.text = temArquivo
                        ? "O arquivo existe, mas não pôde ser lido. Você pode substituí-lo ou apagá-lo."
                        : "Nenhum salvamento neste espaço.";
                }
            }

            if (slotView.textoAcao)
                slotView.textoAcao.text = modoSalvar
                    ? (temArquivo ? "SUBSTITUIR" : "SALVAR")
                    : "CARREGAR";

            if (slotView.acao)
            {
                slotView.acao.interactable = modoSalvar || valido;
                slotView.acao.onClick.RemoveAllListeners();
                slotView.acao.onClick.AddListener(() => ExecutarAcao(numero));
            }

            if (slotView.apagar)
            {
                slotView.apagar.interactable = temArquivo;
                slotView.apagar.onClick.RemoveAllListeners();
                slotView.apagar.onClick.AddListener(() => ConfirmarExclusao(numero));
            }
        }
    }

    private string ObterDataFormatada(int slot, SaveData dados)
    {
        DateTime data;

        if (!string.IsNullOrWhiteSpace(dados.salvoEm)
            && DateTime.TryParse(dados.salvoEm, CultureInfo.InvariantCulture,
                DateTimeStyles.RoundtripKind, out data))
            return data.ToLocalTime().ToString("dd/MM/yyyy HH:mm");

        data = SaveSystem.DataModificacaoSlot(slot);
        return data == DateTime.MinValue
            ? "Data desconhecida"
            : data.ToString("dd/MM/yyyy HH:mm");
    }

    private void ExecutarAcao(int slot)
    {
        bool temArquivo = SaveSystem.SlotTemArquivo(slot);

        if (!modoSalvar)
        {
            if (jogo != null && jogo.Carregar(slot))
                return;

            DefinirStatus("Não foi possível carregar esse slot. O arquivo pode estar inválido.");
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
        bool sucesso = jogo != null && SaveSystem.SalvarSlot(slot, jogo.marco);

        if (!sucesso)
        {
            DefinirStatus("Não foi possível salvar o jogo.");
            return;
        }

        Fechar();

        if (fase)
            fase.Aviso($"Jogo salvo no Slot {slot:00}.");
    }

    private void ConfirmarExclusao(int slot)
    {
        MostrarConfirmacao(
            $"APAGAR SLOT {slot:00}?",
            "O progresso desse espaço será excluído permanentemente.",
            () =>
            {
                bool sucesso = SaveSystem.ExcluirSlot(slot);
                AtualizarSlots();
                DefinirStatus(sucesso
                    ? $"Slot {slot:00} apagado."
                    : "Não foi possível apagar esse slot.");
            });
    }

    private void MostrarConfirmacao(string titulo, string mensagem, Action acao)
    {
        acaoPendente = acao;

        if (confirmacaoTitulo)
            confirmacaoTitulo.text = titulo;

        if (confirmacaoMensagem)
            confirmacaoMensagem.text = mensagem;

        if (confirmacao)
            confirmacao.SetActive(true);
    }

    private void ConfirmarAcao()
    {
        Action acao = acaoPendente;
        acaoPendente = null;

        if (confirmacao)
            confirmacao.SetActive(false);

        acao?.Invoke();
    }

    private void CancelarAcao()
    {
        acaoPendente = null;

        if (confirmacao)
            confirmacao.SetActive(false);
    }

    private void DefinirStatus(string mensagem)
    {
        if (status)
            status.text = mensagem;
    }
}
