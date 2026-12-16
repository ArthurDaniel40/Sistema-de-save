using UnityEngine;
using UnityEngine.Pool;

public class Projetil : MonoBehaviour
{
    [Min(1)] public float velocidade = 28;
    Moeda alvo;
    IObjectPool<Projetil> pool;
    float tempo;

    public void Lancar(Vector3 inicio, Moeda destino, IObjectPool<Projetil> origem)
    {
        transform.position = inicio;
        alvo = destino;
        pool = origem;
        tempo = 6;
        gameObject.SetActive(true);
    }

    void Update()
    {
        if (Time.timeScale == 0) return;
        if (!alvo || !alvo.isActiveAndEnabled || (tempo -= Time.deltaTime) <= 0)
        {
            pool.Release(this);
            return;
        }
        transform.position = Vector3.MoveTowards(transform.position, alvo.transform.position, velocidade * Time.deltaTime);
        if (Vector3.Distance(transform.position, alvo.transform.position) < .3f)
        {
            alvo.Acertar();
            pool.Release(this);
        }
    }
}
