using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using System.Collections.Generic;
using System.Linq;

public class Fase : MonoBehaviour
{
    public static Fase Atual { get; private set; }
    public Transform inicio;
    public BoxCollider checkpoint, vitoria;
    public Robo jogador;
    public float limiteQueda = -5;
    public string proximaFase;
    public int pontos { get; private set; }
    public int maximo { get; private set; }
    public bool pausa { get; private set; }
    public bool venceu { get; private set; }
    public string mensagem { get; private set; }
    public Moeda[] moedas { get; private set; }
    public readonly List<string> coletadas = new List<string>();
    Jogo jogo;
    CharacterController motor;
    InputActionMap atalhos;
    InputAction pausar, avancar;
    bool saindo;
    float avisoAte;

    void Awake()
    {
        Atual = this;
        jogo = Jogo.Obter();
        atalhos = new InputActionMap("Partida");
        pausar = atalhos.AddAction("Pausa", InputActionType.Button, "<Keyboard>/p");
        avancar = atalhos.AddAction("Avancar", InputActionType.Button, "<Keyboard>/enter");
        avancar.AddBinding("<Keyboard>/numpadEnter");
        atalhos.Enable();
    }

    void Start()
    {
        string nome = gameObject.scene.name;
        if (jogo.marco == null || jogo.marco.fase != nome) jogo.marco = new SaveData(nome);
        var salvo = jogo.marco;
        motor = jogador.GetComponent<CharacterController>();
        moedas = FindObjectsByType<Moeda>(FindObjectsSortMode.None);
        if (moedas.Select(m => m.Id).Distinct().Count() != moedas.Length)
            Debug.LogError("Existem moedas com o mesmo identificador. Dê nomes diferentes às moedas.");
        maximo = moedas.Sum(m => m.dados.pontos);
        coletadas.AddRange(salvo.coletadas);
        pontos = salvo.pontos;
        foreach (var moeda in moedas) if (coletadas.Contains(moeda.Id)) moeda.gameObject.SetActive(false);
        Vector3 pos = inicio.position;
        if (salvo.checkpoint)
        {
            pos = checkpoint.bounds.center;
            pos.y = checkpoint.bounds.min.y + .05f;
        }
        jogador.Posicionar(pos);
        venceu = salvo.final;
        Time.timeScale = venceu ? 0 : 1;
        if (!jogo.FinalizarCarga()) Aviso("Não foi possível atualizar o autosave.");
        SceneManager.LoadScene("GUI", LoadSceneMode.Additive);
    }

    public Moeda MaisProxima()
    {
        Moeda alvo = null;
        float menor = float.MaxValue;
        foreach (var m in moedas)
        {
            if (!m.isActiveAndEnabled) continue;
            float d = (m.transform.position - jogador.transform.position).sqrMagnitude;
            if (d >= menor) continue;
            menor = d;
            alvo = m;
        }
        return alvo;
    }

    public void Coletar(Moeda moeda)
    {
        coletadas.Add(moeda.Id);
        pontos += moeda.dados.pontos;
    }

    SaveData Capturar(bool fim) => new SaveData(gameObject.scene.name)
    {
        checkpoint = jogo.marco.checkpoint || !fim, pontos = pontos,
        coletadas = coletadas.ToArray(), final = fim
    };

    public void Aviso(string texto)
    {
        mensagem = texto;
        avisoAte = Time.unscaledTime + 3;
        EventosJogo.Atualizar();
    }

    void Update()
    {
        if (saindo) return;
        if (!string.IsNullOrEmpty(mensagem) && Time.unscaledTime > avisoAte) Aviso("");
        if (venceu)
        {
            if (avancar.WasPressedThisFrame())
            {
                saindo = true;
                jogo.Ir(string.IsNullOrEmpty(proximaFase) ? "MenuPrincipal" : proximaFase);
            }
            return;
        }
        if (pausar.WasPressedThisFrame())
        {
            pausa = !pausa;
            Time.timeScale = pausa ? 0 : 1;
            Aviso("");
            return;
        }
        if (pausa) return;
        if (jogador.transform.position.y < limiteQueda)
        {
            saindo = true;
            jogo.Ir(gameObject.scene.name);
            return;
        }
        if (!jogo.marco.checkpoint && checkpoint.bounds.Intersects(motor.bounds))
        {
            jogo.marco = Capturar(false);
            Aviso(SaveSystem.SalvarAutosave(jogo.marco) ? "Checkpoint salvo" : "Falha ao gravar checkpoint");
        }
        if (vitoria.bounds.Intersects(motor.bounds))
        {
            venceu = true;
            Time.timeScale = 0;
            jogo.marco = string.IsNullOrEmpty(proximaFase) ? Capturar(true) : new SaveData(proximaFase);
            Aviso(SaveSystem.SalvarAutosave(jogo.marco) ? "" : "Falha ao gravar autosave");
        }
    }

    void OnDestroy() { atalhos?.Dispose(); }
}
