using UnityEngine;
using UnityEngine.SceneManagement;
using System;

public static class EventosJogo
{
    public static event Action Mudou;
    public static void Atualizar() => Mudou?.Invoke();
}

public class Jogo : MonoBehaviour
{
    public static Jogo Atual { get; private set; }
    public SaveData marco;
    public byte[] copiaPendente { get; private set; }

    public static Jogo Obter()
    {
        if (!Atual) new GameObject("Jogo").AddComponent<Jogo>();
        return Atual;
    }

    void Awake()
    {
        if (Atual && Atual != this) { Destroy(gameObject); return; }
        Atual = this;
        DontDestroyOnLoad(gameObject);
        if (SceneManager.GetActiveScene().name == "_Boot") Ir("MenuPrincipal");
    }

    public void Ir(string cena)
    {
        Time.timeScale = 1;
        SceneManager.LoadScene(cena, LoadSceneMode.Single);
    }

    public void Novo()
    {
        marco = new SaveData("Fase01");
        copiaPendente = null;
        Ir(marco.fase);
    }

    public bool Carregar(int slot)
    {
        var dados = SaveSystem.Ler(slot, out var bytes);
        if (dados == null) return false;
        marco = dados;
        copiaPendente = slot == 1 ? bytes : null;
        Ir(marco.fase);
        return true;
    }

    public bool FinalizarCarga()
    {
        var bytes = copiaPendente;
        copiaPendente = null;
        return bytes == null || SaveSystem.Salvar(marco, false, bytes);
    }
}
