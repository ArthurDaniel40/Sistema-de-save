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

    public SaveData(string nome) { fase = nome; }
}

// Criptografia local para desencorajar edições casuais. A chave faz parte do jogo.
public static class SaveSystem
{
    static string Arquivo(int slot) => Path.Combine(Application.persistentDataPath, $"save{slot}.dat");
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
        if (dados.Length < 64) throw new InvalidDataException();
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

    public static bool Salvar(SaveData dados, bool manual = false, byte[] copia = null)
    {
        try
        {
            var bytes = copia ?? Cifrar(JsonUtility.ToJson(dados));
            if (manual) Gravar(1, bytes);
            Gravar(0, bytes);
            return true;
        }
        catch (Exception e) { Debug.LogWarning(e.Message); return false; }
    }

    public static SaveData Ler(int slot, out byte[] bytes)
    {
        bytes = null;
        try
        {
            if (!File.Exists(Arquivo(slot))) return null;
            bytes = File.ReadAllBytes(Arquivo(slot));
            var d = JsonUtility.FromJson<SaveData>(Decifrar(bytes));
            if (d == null || d.coletadas == null || (d.fase != "Fase01" && d.fase != "Fase02")) return null;
            return d;
        }
        catch (Exception e) { Debug.LogWarning(e.Message); return null; }
    }
}
