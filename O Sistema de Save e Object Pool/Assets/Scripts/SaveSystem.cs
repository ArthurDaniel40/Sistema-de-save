using System;
using System.IO;
using System.Text;
using System.Security.Cryptography;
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

// Mantém um autosave separado dos três slots manuais.
// save0.dat é migrado automaticamente para autosave.dat na primeira leitura.
public static class SaveSystem
{
    private const int QuantidadeSlots = 3;

    private static string Diretorio => Application.persistentDataPath;
    private static string ArquivoAutosave => Path.Combine(Diretorio, "autosave.dat");
    private static string ArquivoAutosaveAntigo => Path.Combine(Diretorio, "save0.dat");

    private static bool SlotValido(int slot) => slot >= 1 && slot <= QuantidadeSlots;
    private static string ArquivoSlot(int slot) => Path.Combine(Diretorio, $"save{slot}.dat");

    private static byte[] Chave(string uso)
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
        if (dados == null || dados.Length < 64)
            throw new InvalidDataException("Arquivo de salvamento inválido.");

        using var mac = new HMACSHA256(Chave("mac"));
        int fim = dados.Length - 32;
        var tag = mac.ComputeHash(dados, 0, fim);

        int erro = 0;
        for (int i = 0; i < 32; i++)
            erro |= tag[i] ^ dados[fim + i];

        if (erro != 0)
            throw new InvalidDataException("A verificação de integridade do salvamento falhou.");

        using var aes = Aes.Create();
        byte[] iv = new byte[16];
        Array.Copy(dados, iv, 16);

        using var cifra = aes.CreateDecryptor(Chave("aes"), iv);
        return Encoding.UTF8.GetString(cifra.TransformFinalBlock(dados, 16, fim - 16));
    }

    private static void Gravar(string destino, byte[] dados)
    {
        string temporario = destino + ".tmp";

        File.WriteAllBytes(temporario, dados);

        if (File.Exists(destino))
            File.Replace(temporario, destino, null);
        else
            File.Move(temporario, destino);
    }

    private static void MigrarAutosaveAntigo()
    {
        if (File.Exists(ArquivoAutosave) || !File.Exists(ArquivoAutosaveAntigo))
            return;

        try
        {
            // Copiar, em vez de mover, preserva o arquivo antigo como cópia de segurança.
            File.Copy(ArquivoAutosaveAntigo, ArquivoAutosave);
            Debug.Log("Autosave antigo migrado para autosave.dat.");
        }
        catch (Exception e)
        {
            Debug.LogWarning("Não foi possível migrar o autosave antigo: " + e.Message);
        }
    }

    private static bool DadosValidos(SaveData dados)
    {
        return dados != null
            && dados.coletadas != null
            && (dados.fase == "Fase01" || dados.fase == "Fase02");
    }

    private static SaveData LerArquivo(string caminho, out byte[] bytes)
    {
        bytes = null;

        try
        {
            if (!File.Exists(caminho))
                return null;

            bytes = File.ReadAllBytes(caminho);
            var dados = JsonUtility.FromJson<SaveData>(Decifrar(bytes));

            if (!DadosValidos(dados))
            {
                bytes = null;
                return null;
            }

            return dados;
        }
        catch (Exception e)
        {
            Debug.LogWarning("Falha ao ler salvamento: " + e.Message);
            bytes = null;
            return null;
        }
    }

    public static bool SalvarAutosave(SaveData dados, byte[] copia = null)
    {
        if (dados == null)
            return false;

        try
        {
            byte[] bytes = copia ?? Cifrar(JsonUtility.ToJson(dados));
            Gravar(ArquivoAutosave, bytes);
            return true;
        }
        catch (Exception e)
        {
            Debug.LogWarning("Falha ao gravar autosave: " + e.Message);
            return false;
        }
    }

    public static SaveData LerAutosave(out byte[] bytes)
    {
        MigrarAutosaveAntigo();
        return LerArquivo(ArquivoAutosave, out bytes);
    }

    public static SaveData LerSlot(int slot, out byte[] bytes)
    {
        bytes = null;

        if (!SlotValido(slot))
            return null;

        return LerArquivo(ArquivoSlot(slot), out bytes);
    }

    public static bool SalvarSlot(int slot, SaveData dados)
    {
        if (!SlotValido(slot) || dados == null)
            return false;

        try
        {
            dados.salvoEm = DateTime.Now.ToString("o");
            byte[] bytes = Cifrar(JsonUtility.ToJson(dados));
            Gravar(ArquivoSlot(slot), bytes);
            return true;
        }
        catch (Exception e)
        {
            Debug.LogWarning($"Falha ao gravar Slot {slot}: " + e.Message);
            return false;
        }
    }

    public static bool SlotTemArquivo(int slot)
    {
        return SlotValido(slot) && File.Exists(ArquivoSlot(slot));
    }

    public static DateTime DataModificacaoSlot(int slot)
    {
        if (!SlotTemArquivo(slot))
            return DateTime.MinValue;

        try { return File.GetLastWriteTime(ArquivoSlot(slot)); }
        catch { return DateTime.MinValue; }
    }

    public static bool ExcluirSlot(int slot)
    {
        if (!SlotValido(slot))
            return false;

        try
        {
            string caminho = ArquivoSlot(slot);
            if (File.Exists(caminho))
                File.Delete(caminho);

            return true;
        }
        catch (Exception e)
        {
            Debug.LogWarning($"Falha ao excluir Slot {slot}: " + e.Message);
            return false;
        }
    }
}
