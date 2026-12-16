using UnityEngine;

public class Moeda : MonoBehaviour
{
    public MoedaData dados;
    public string identificador;
    public int recebidos { get; private set; }
    public string Id => string.IsNullOrWhiteSpace(identificador) ? name : identificador;
    float brilho;
    Vector3 tamanho;

    void Awake() => tamanho = transform.localScale;
    void Update()
    {
        transform.Rotate(Vector3.up, 85 * Time.deltaTime, Space.World);
        brilho = Mathf.Max(0, brilho - Time.deltaTime * 2);
        transform.localScale = tamanho * (1 + brilho);
    }

    public void Acertar()
    {
        if (!isActiveAndEnabled) return;
        brilho = .2f;
        if (++recebidos >= dados.acertos)
        {
            gameObject.SetActive(false);
            Fase.Atual.Coletar(this);
        }
        EventosJogo.Atualizar();
    }
}
