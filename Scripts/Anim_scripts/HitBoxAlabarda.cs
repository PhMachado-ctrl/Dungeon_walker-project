using System.Collections.Generic;
using UnityEngine;

public class HitboxAlabarda : MonoBehaviour
{
    Jogador dono;
    Jogo jogo;
    float alcance = 3.5f;
    float janelaGolpe = 0.25f;
    float ativoAte;
    readonly HashSet<Inimigo> atingidos = new HashSet<Inimigo>();

    public void Criar(Jogador jogador, Jogo jogoRef = null, float raioAlcance = 3.5f)
    {
        dono = jogador;
        jogo = jogoRef != null ? jogoRef : (jogador != null ? jogador.jogo : null);
        alcance = raioAlcance;
    }

    public void Golpear(float duracao = 0.25f)
    {
        janelaGolpe = Mathf.Max(0.05f, duracao);
        ativoAte = Time.time + janelaGolpe;
        atingidos.Clear();
    }

    public void Configurar(Jogador jogador)
    {
        Criar(jogador);
    }

    public void AtivarGolpe()
    {
        Golpear(janelaGolpe);
    }

    public void DesativarGolpe()
    {
        ativoAte = 0f;
        atingidos.Clear();
    }

    void Update()
    {
        if (dono == null || Time.time > ativoAte) return;

        // Garante acerto por área frontal mesmo se o Collider/Trigger do FBX não estiver configurado
        if (jogo != null && jogo.inimigos != null)
        {
            Vector3 origem = dono.transform.position;
            Vector3 frente = dono.transform.forward;
            frente.y = 0f;
            if (frente.sqrMagnitude < 0.001f) frente = Vector3.forward;
            frente.Normalize();

            foreach (var ini in jogo.inimigos.ToArray())
            {
                if (!ini || ini.vida <= 0f || atingidos.Contains(ini)) continue;
                Vector3 delta = ini.transform.position - origem;
                delta.y = 0f;
                if (delta.magnitude <= alcance && Vector3.Angle(frente, delta.normalized) <= 85f)
                {
                    atingidos.Add(ini);
                    dono.Acertar(ini);
                }
            }
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (dono == null || Time.time > ativoAte) return;

        var inimigo = other.GetComponentInParent<Inimigo>();
        if (inimigo == null || inimigo.vida <= 0f || atingidos.Contains(inimigo)) return;

        atingidos.Add(inimigo);
        dono.Acertar(inimigo);
    }
}