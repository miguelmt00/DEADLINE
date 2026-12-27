using UnityEngine;

// Fica no modelo do infectado (filho do inimigo).
// A velocidade é medida pelo deslocamento; Atacar() e Morrer() são chamados pelo jogo.
[RequireComponent(typeof(Animator))]
public class InfectadoAnimacao : MonoBehaviour
{
    Animator animator;
    Vector3 posicaoAnterior;
    bool morto;

    void Awake()
    {
        animator = GetComponent<Animator>();
        animator.applyRootMotion = false; // quem move o inimigo é o jogo
    }

    void OnEnable() => posicaoAnterior = transform.position;

    void Update()
    {
        if (morto || Time.deltaTime <= 0f) return;

        Vector3 passo = transform.position - posicaoAnterior;
        passo.y = 0f;
        posicaoAnterior = transform.position;
        animator.SetFloat("Velocidade", passo.magnitude / Time.deltaTime, 0.1f, Time.deltaTime);
    }

    public void Atacar()
    {
        if (!morto) animator.SetTrigger("Atacar");
    }

    public void Morrer()
    {
        if (morto) return;
        morto = true;
        animator.ResetTrigger("Atacar");
        animator.SetBool("Morto", true);
    }
}
