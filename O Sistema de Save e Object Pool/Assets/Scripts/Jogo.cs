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

        if (SceneManager.GetActiveScene().name == "_Boot")
            Ir("MenuPrincipal");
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

    public bool ContinuarAutosave()
    {
        var dados = SaveSystem.LerAutosave(out _);
        if (dados == null)
            return false;

        marco = dados;
        copiaPendente = null;
        Ir(marco.fase);
        return true;
    }

    // Slots manuais: somente de 1 a 3.
    public bool Carregar(int slot)
    {
        var dados = SaveSystem.LerSlot(slot, out var bytes);
        if (dados == null)
            return false;

        marco = dados;
        copiaPendente = bytes;
        Ir(marco.fase);
        return true;
    }

    public bool FinalizarCarga()
    {
        var bytes = copiaPendente;
        copiaPendente = null;

        // Ao carregar um slot manual, atualiza o autosave sem alterar o slot original.
        return bytes == null || SaveSystem.SalvarAutosave(marco, bytes);
    }
}
