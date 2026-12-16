using UnityEngine;

[CreateAssetMenu(menuName = "Corrida/Moeda")]
public class MoedaData : ScriptableObject
{
    [Min(1)] public int acertos = 5;
    [Min(1)] public int pontos = 1;
}
