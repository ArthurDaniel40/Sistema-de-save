using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Pool;

[RequireComponent(typeof(CharacterController))]
public class Robo : MonoBehaviour
{
    public InputActionAsset controles;
    public RuntimeAnimatorController animacoes;
    public Projetil projetil;
    public Transform saida;
    public Vector3 cameraOffset = new Vector3(0, 7, -8);
    public float velocidade = 5, corrida = 7, alturaPulo = 2, gravidade = 20;
    [Min(.05f)] public float intervalo = .17f;
    CharacterController motor;
    Animator anim;
    InputActionMap mapa;
    InputAction mover, pular, correr, disparar;
    ObjectPool<Projetil> pool;
    float vertical, proximo;
    Transform cameraJogo;

    void Awake()
    {
        motor = GetComponent<CharacterController>();
        var modelo = transform.Find("TimmyRobot");
        anim = modelo ? modelo.GetComponentInChildren<Animator>() : null;
        if (anim) GetComponent<Animator>().enabled = false;
        else anim = GetComponent<Animator>();
        if (anim)
        {
            anim.runtimeAnimatorController = animacoes;
            anim.applyRootMotion = false;
            anim.fireEvents = false;
        }
        mapa = controles.FindActionMap("Player", true).Clone();
        mover = mapa.FindAction("Move", true);
        pular = mapa.FindAction("Jump", true);
        correr = mapa.FindAction("Sprint", true);
        disparar = mapa.FindAction("Attack", true);
        disparar.AddBinding("<Keyboard>/f");
        mapa.Enable();
        pool = new ObjectPool<Projetil>(() => Instantiate(projetil), null,
            tiro => tiro.gameObject.SetActive(false), tiro => { if (tiro) Destroy(tiro.gameObject); }, true, 16, 128);
        var reserva = new Projetil[16];
        for (int i = 0; i < reserva.Length; i++) reserva[i] = pool.Get();
        foreach (var tiro in reserva) pool.Release(tiro);
    }

    public void Posicionar(Vector3 pos)
    {
        motor.enabled = false;
        transform.position = pos;
        motor.enabled = true;
    }

    void Start() => cameraJogo = Camera.main.transform;
    void LateUpdate()
    {
        cameraJogo.position = transform.position + cameraOffset;
        cameraJogo.LookAt(transform.position + Vector3.forward * 2);
    }

    void Update()
    {
        if (Time.timeScale == 0) return;
        Vector2 eixo = mover.ReadValue<Vector2>();
        Vector3 direcao = Vector3.ClampMagnitude(new Vector3(eixo.x, 0, eixo.y), 1);
        if (direcao.sqrMagnitude > .01f) transform.forward = direcao;
        float ritmo = correr.IsPressed() ? corrida : velocidade;
        if (motor.isGrounded && vertical <= 0)
            vertical = pular.WasPressedThisFrame() ? Mathf.Sqrt(2 * gravidade * alturaPulo) : -2;
        vertical -= gravidade * Time.deltaTime;
        motor.Move((direcao * ritmo + Vector3.up * vertical) * Time.deltaTime);
        if (anim)
        {
            anim.SetFloat("Speed", direcao.magnitude * (correr.IsPressed() ? 5.3f : 2), .1f, Time.deltaTime);
            anim.SetFloat("MotionSpeed", 1);
            anim.SetBool("Jump", vertical > 0);
            anim.SetBool("Grounded", motor.isGrounded);
            anim.SetBool("FreeFall", !motor.isGrounded && vertical < 0);
        }
        if ((disparar.IsPressed() || disparar.WasPressedThisFrame()) && Time.time >= proximo)
        {
            var alvo = Fase.Atual.MaisProxima();
            if (!alvo) return;
            pool.Get().Lancar(saida.position, alvo, pool);
            proximo = Time.time + intervalo;
        }
    }

    void OnDestroy()
    {
        mapa?.Disable();
        mapa?.Dispose();
        pool?.Dispose();
    }

}
