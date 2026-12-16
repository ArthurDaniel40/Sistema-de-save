using System;
using System.IO;
using System.Text;
using System.Security.Cryptography;
using System.Globalization;
using UnityEngine;

[Serializable]
public class SaveData
{
    public string fase;
    public bool checkpoint, final;
    public int pontos;
    public string[] coletadas = Array.Empty<string>();
    public string salvoEm;

    public SaveData(string nome) { fase = nome; }
}

// O autosave continua em save0.dat. Os três slots manuais usam save1.dat,
// save2.dat e save3.dat. O save manual existente continua no Slot 1.
public static class SaveSystem
{
    private const int QuantidadeSlots = 3;

    static string Arquivo(int slot) => Path.Combine(Application.persistentDataPath, $"save{slot}.dat");
    static bool SlotValido(int slot) => slot >= 1 && slot <= QuantidadeSlots;

    static byte[] Chave(string uso)
    {
        using var hash = SHA256.Create();
        return hash.ComputeHash(Encoding.UTF8.GetBytes("Corrida-48cb95ab17254141b99e-v1-" + uso));
    }

    public static byte[] Cifrar(string texto)
    {
        using var aes = Aes.Create();
        aes.Key = Chave("aes");
        aes.GenerateIV();
        using var cifra = aes.CreateEncryptor();
        byte[] dados = Encoding.UTF8.GetBytes(texto);
        byte[] bloco = cifra.TransformFinalBlock(dados, 0, dados.Length);
        using var fluxo = new MemoryStream();
        fluxo.Write(aes.IV, 0, 16);
        fluxo.Write(bloco, 0, bloco.Length);
        using var mac = new HMACSHA256(Chave("mac"));
        fluxo.Write(mac.ComputeHash(fluxo.ToArray()), 0, 32);
        return fluxo.ToArray();
    }

    public static string Decifrar(byte[] dados)
    {
        if (dados == null || dados.Length < 64) throw new InvalidDataException();
        using var mac = new HMACSHA256(Chave("mac"));
        int fim = dados.Length - 32;
        var tag = mac.ComputeHash(dados, 0, fim);
        int erro = 0;
        for (int i = 0; i < 32; i++) erro |= tag[i] ^ dados[fim + i];
        if (erro != 0) throw new InvalidDataException();
        using var aes = Aes.Create();
        byte[] iv = new byte[16];
        Array.Copy(dados, iv, 16);
        using var cifra = aes.CreateDecryptor(Chave("aes"), iv);
        return Encoding.UTF8.GetString(cifra.TransformFinalBlock(dados, 16, fim - 16));
    }

    static void Gravar(int slot, byte[] dados)
    {
        string destino = Arquivo(slot), temp = destino + ".tmp";
        File.WriteAllBytes(temp, dados);
        if (File.Exists(destino)) File.Replace(temp, destino, null);
        else File.Move(temp, destino);
    }

    // Usado pela fase para checkpoints e autosave. O parâmetro manual é mantido
    // para compatibilidade com chamadas antigas do projeto.
    public static bool Salvar(SaveData dados, bool manual = false, byte[] copia = null)
    {
        if (dados == null) return false;
        try
        {
            var bytes = copia ?? Cifrar(JsonUtility.ToJson(dados));
            if (manual) Gravar(1, bytes);
            Gravar(0, bytes);
            return true;
        }
        catch (Exception e) { Debug.LogWarning(e.Message); return false; }
    }

    public static SaveData LerAutosave(out byte[] bytes) => Ler(0, out bytes);

    public static SaveData LerSlot(int slot, out byte[] bytes)
    {
        if (!SlotValido(slot))
        {
            bytes = null;
            return null;
        }
        return Ler(slot, out bytes);
    }

    public static bool SalvarSlot(int slot, SaveData dados)
    {
        if (!SlotValido(slot) || dados == null) return false;
        try
        {
            dados.salvoEm = DateTime.Now.ToString("o", CultureInfo.InvariantCulture);
            Gravar(slot, Cifrar(JsonUtility.ToJson(dados)));
            return true;
        }
        catch (Exception e)
        {
            Debug.LogWarning($"Falha ao gravar Slot {slot}: {e.Message}");
            return false;
        }
    }

    public static bool SlotTemArquivo(int slot)
    {
        return SlotValido(slot) && File.Exists(Arquivo(slot));
    }

    public static DateTime DataModificacaoSlot(int slot)
    {
        if (!SlotTemArquivo(slot)) return DateTime.MinValue;
        try { return File.GetLastWriteTime(Arquivo(slot)); }
        catch { return DateTime.MinValue; }
    }

    public static bool ExcluirSlot(int slot)
    {
        if (!SlotValido(slot)) return false;
        try
        {
            string caminho = Arquivo(slot);
            if (File.Exists(caminho)) File.Delete(caminho);
            return true;
        }
        catch (Exception e)
        {
            Debug.LogWarning($"Falha ao excluir Slot {slot}: {e.Message}");
            return false;
        }
    }

    public static SaveData Ler(int slot, out byte[] bytes)
    {
        bytes = null;
        try
        {
            if (slot < 0 || slot > QuantidadeSlots || !File.Exists(Arquivo(slot))) return null;
            bytes = File.ReadAllBytes(Arquivo(slot));
            var d = JsonUtility.FromJson<SaveData>(Decifrar(bytes));
            if (d == null || d.coletadas == null || (d.fase != "Fase01" && d.fase != "Fase02"))
            {
                bytes = null;
                return null;
            }
            return d;
        }
        catch (Exception e) { Debug.LogWarning(e.Message); bytes = null; return null; }
    }
}
