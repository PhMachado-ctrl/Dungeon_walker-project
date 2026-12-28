using System.Collections.Generic;
using UnityEngine;

public class Inimigo : MonoBehaviour
{
    Jogo jogo; Jogador alvo;
    public float vida, vidaMax, dano, velocidade = 4.2f;
    public bool mortoVivo, atirador, chefe;
    public TipoInimigo tipo = TipoInimigo.Comum;
    public int estagioSlime = 1;
    public TipoDano ultimoTipoDano = TipoDano.Normal;

    public bool ignoraParedes;
    public bool ehMortoVivoCripta;
    public float chanceDesvioProjetil;

    public float sangrandoAte, envenenadoAte, paralisadoAte, staggerAte;
    float sangramentoDps, venenoDps, proximoTickSangue, proximoTickVeneno, proximoAtaque, proximoEspinhos;
    float proximoPadraoCripta, proximoOrbe, proximoDesvio;

    public bool NoLago => jogo != null && jogo.EstaNoLago(transform.position);
    public bool EstaParalisado => Time.time < paralisadoAte;
    public bool EmStagger => Time.time < staggerAte;

    Vector3 velocidadeKnockback;
    float knockbackAte;

    public class ProjetilInimigo : MonoBehaviour
    {
        public static readonly List<ProjetilInimigo> Ativos = new List<ProjetilInimigo>();
        Jogo jogo; Jogador alvo; Vector3 dir;
        float dano, vel, alcanceRestante, distanciaPercorrida;

        public void Criar(Jogo j, Jogador a, Vector3 direcao, float d, float velocidade, float alcance)
        {
            jogo = j; alvo = a;
            dir = new Vector3(direcao.x, 0f, direcao.z).normalized;
            if (dir.sqrMagnitude < 0.001f) dir = Vector3.forward;
            dano = d; vel = velocidade; alcanceRestante = Mathf.Max(1f, alcance);
            var col = GetComponent<Collider>(); if (col) Destroy(col);
        }

        void OnEnable() { if (!Ativos.Contains(this)) Ativos.Add(this); }
        void OnDisable() { Ativos.Remove(this); }

        void Update()
        {
            if (!jogo || !jogo.Ativo || !alvo) { Destroy(gameObject); return; }
            Vector3 posAnterior = transform.position;
            float passo = vel * Time.deltaTime;
            Vector3 posNova = posAnterior + dir * passo;
            transform.position = posNova;
            alcanceRestante -= passo; distanciaPercorrida += passo;

            if (Projetil.DistPontoSegmentoXZ(alvo.transform.position, posAnterior, posNova) <= 1.25f)
            { alvo.Ferir(dano, false); Destroy(gameObject); return; }

            if (alcanceRestante <= 0f || (distanciaPercorrida > 0.9f && !jogo.Livre(posNova))) Destroy(gameObject);
        }
    }

    public class OrbePerseguidorCripta : MonoBehaviour
    {
        Jogo jogo; Jogador alvo; float fim, vel = 4.2f, proximoDreno;
        public void Criar(Jogo j, Jogador a, float duracao = 5f)
        {
            jogo = j; alvo = a; fim = Time.time + duracao;
            var col = GetComponent<Collider>(); if (col) Destroy(col);
        }

        void Update()
        {
            if (!jogo || !jogo.Ativo || !alvo || Time.time >= fim) { Destroy(gameObject); return; }
            Vector3 dir = alvo.transform.position - transform.position; dir.y = 0f;
            float dist = dir.magnitude;
            if (dist > 0.05f) transform.position += dir.normalized * vel * Time.deltaTime;

            if (dist <= 1.45f && Time.time >= proximoDreno)
            {
                proximoDreno = Time.time + 0.6f;
                alvo.DrenarEnergia(60f, 100f);
                alvo.AplicarLentidao(0.55f, 0.3f);
            }
        }
    }

    public void Criar(Jogo j, Jogador a, float vidaInicial, float danoBase, bool ehMortoVivo = false, bool ehAtirador = false, TipoInimigo tipoInimigo = TipoInimigo.Comum)
    {
        jogo = j; alvo = a; vidaMax = vida = Mathf.Max(1f, vidaInicial); dano = danoBase;
        mortoVivo = ehMortoVivo; atirador = ehAtirador; tipo = tipoInimigo;
        if (tipo == TipoInimigo.Lobo) velocidade = 6.2f;
        else if (tipo == TipoInimigo.Slime) velocidade = 3.2f;
        else if (tipo == TipoInimigo.Ourico) velocidade = 3.8f;
        else if (tipo == TipoInimigo.Morcego) velocidade = 8.4f;
    }

    public void Paralisar(float duracao) => paralisadoAte = Mathf.Max(paralisadoAte, Time.time + duracao);
    public void AplicarStagger(float duracao) { staggerAte = Mathf.Max(staggerAte, Time.time + duracao); Paralisar(duracao * 0.65f); }
    public void AplicarEmpurrao(Vector3 direcao, float forca)
    {
        if (forca <= 0f) return;
        Vector3 d = new Vector3(direcao.x, 0f, direcao.z);
        if (d.sqrMagnitude < 0.0001f) return;
        d.Normalize();

        float intensidade = Mathf.Clamp(forca * 3.4f, 2.5f, 17f);
        velocidadeKnockback = d * intensidade;
        knockbackAte = Time.time + 0.16f;
    }

    public void AplicarSangramento(float dps, float duracao) { sangramentoDps = Mathf.Max(sangramentoDps, dps); sangrandoAte = Mathf.Max(sangrandoAte, Time.time + duracao); }
    public void AplicarVeneno(float dps, float duracao) { venenoDps = Mathf.Max(venenoDps, dps); envenenadoAte = Mathf.Max(envenenadoAte, Time.time + duracao); }

    public void Ferir(float valor, bool critico = false, bool perfurante = false, TipoDano tipoDano = TipoDano.Normal)
    {
        if (!this || vida <= 0f) return;
        ultimoTipoDano = tipoDano;
        float mult = 1f;
        if (tipoDano == TipoDano.Fogo && NoLago) mult *= .65f;
        if (tipoDano == TipoDano.Fogo && ehMortoVivoCripta) mult *= 1.30f;
        if (tipoDano == TipoDano.Eletrico && NoLago) mult *= 1.35f;
        if (tipoDano == TipoDano.Deifico && mortoVivo) mult *= 1.35f;

        float danoFinal = Mathf.Max(1f, valor * mult);
        vida -= danoFinal;
        NumeroDano.Criar(transform.position, danoFinal, critico, perfurante);
        (GetComponent<FlashDano>() ?? gameObject.AddComponent<FlashDano>()).Piscar(critico ? Color.yellow : Color.white, .09f);
        if (vida <= 0f && jogo != null) jogo.Matou(this);
    }

    void Update()
    {
        if (!jogo || !jogo.Ativo || !alvo || vida <= 0f) return;
        if (Time.time < knockbackAte && velocidadeKnockback.sqrMagnitude > 0.001f)
        {
            Vector3 proxKb = transform.position + velocidadeKnockback * Time.deltaTime;
            if (ignoraParedes || jogo.Livre(proxKb))
                transform.position = proxKb;
            else
                velocidadeKnockback = Vector3.zero;

            velocidadeKnockback = Vector3.Lerp(velocidadeKnockback, Vector3.zero, 14f * Time.deltaTime);
        }
        if (Time.time < sangrandoAte && Time.time >= proximoTickSangue) { proximoTickSangue = Time.time + .5f; Ferir(sangramentoDps * .5f); }
        if (Time.time < envenenadoAte && Time.time >= proximoTickVeneno) { proximoTickVeneno = Time.time + .5f; Ferir(venenoDps * .5f); }
        if (EstaParalisado) return;

        Vector3 diff = alvo.transform.position - transform.position; diff.y = 0f;
        float dist = diff.magnitude;
        Vector3 dir = dist > .01f ? diff / dist : transform.forward;
        if (dist > .01f) transform.forward = dir;

        bool cegoPorFumaca = alvo.bombaFumacaAtiva && Vector3.Distance(transform.position, alvo.centroBombaFumaca) <= 4.5f;
        if (cegoPorFumaca || Time.time < alvo.invisivelAte) return;

        if (tipo == TipoInimigo.Morcego && chanceDesvioProjetil > 0f && Time.time >= proximoDesvio)
        {
            foreach (var p in FindObjectsByType<Projetil>(FindObjectsSortMode.None))
            {
                if (!p) continue;
                Vector3 toBat = transform.position - p.transform.position; toBat.y = 0f;
                if (toBat.magnitude < 3.4f && Random.value < chanceDesvioProjetil)
                {
                    Vector3 lateral = Vector3.Cross(Vector3.up, (p.transform.position - transform.position).normalized);
                    if (Random.value < 0.5f) lateral = -lateral;
                    Vector3 desvio = transform.position + lateral * 2.2f;
                    if (ignoraParedes || jogo.Livre(desvio)) transform.position = desvio;
                    proximoDesvio = Time.time + 0.55f;
                    break;
                }
            }
        }

        Vector3 dirMov = dir;
        if (tipo != TipoInimigo.Fantasma && tipo != TipoInimigo.Morcego && jogo.EstaSobreBuraco(transform.position + dir * 1.6f))
        {
            Vector3 esq = Quaternion.Euler(0, 75, 0) * dir;
            Vector3 dirAlt = Quaternion.Euler(0, -75, 0) * dir;
            if (!jogo.EstaSobreBuraco(transform.position + esq * 2.0f) && jogo.Livre(transform.position + esq * 2.0f)) dirMov = esq.normalized;
            else if (!jogo.EstaSobreBuraco(transform.position + dirAlt * 2.0f) && jogo.Livre(transform.position + dirAlt * 2.0f)) dirMov = dirAlt.normalized;
        }

        float alcanceAtaque = atirador ? 11f : (chefe ? 3.2f : 1.8f);
        if (dist > alcanceAtaque)
        {
            float velAtual = velocidade * (NoLago ? .75f : 1f);
            Vector3 prox = transform.position + dirMov * velAtual * Time.deltaTime;
            if (ignoraParedes || jogo.Livre(prox)) transform.position = prox;
        }
        else if (Time.time >= proximoAtaque)
        {
            proximoAtaque = Time.time + (chefe ? 1.1f : 1.35f);
            if (atirador)
            {
                var g = Jogo.Forma(PrimitiveType.Sphere, transform.position + dir * .9f, Vector3.one * .45f, new Color(1f, .35f, .6f), null);
                g.AddComponent<ProjetilInimigo>().Criar(jogo, alvo, dir, dano, 14f, 16f);
            }
            else alvo.Ferir(dano, mortoVivo);
        }

        if (ehMortoVivoCripta && dist <= 15f && Time.time >= proximoPadraoCripta)
        {
            proximoPadraoCripta = Time.time + 3.4f;
            float[] angulosX = { -135f, -45f, 45f, 135f, 0f };
            for (int k = 0; k < angulosX.Length; k++)
            {
                Vector3 dX = Quaternion.Euler(0, angulosX[k], 0) * Vector3.forward;
                var gX = Jogo.Forma(PrimitiveType.Sphere, transform.position + dX * 0.9f, Vector3.one * 0.45f, new Color(0.55f, 0.1f, 0.85f), null);
                gX.AddComponent<ProjetilInimigo>().Criar(jogo, alvo, dX, dano * 0.85f, 11f, 16f);
            }

            if (Time.time >= proximoOrbe)
            {
                proximoOrbe = Time.time + 9f;
                var gOrbe = Jogo.Forma(PrimitiveType.Sphere, transform.position + Vector3.up * 0.4f, Vector3.one * 1.15f, new Color(0.35f, 0.05f, 0.65f), null);
                gOrbe.AddComponent<OrbePerseguidorCripta>().Criar(jogo, alvo, 5f);
            }
        }

        if (tipo == TipoInimigo.PlantaEspinhos && dist <= 3.5f && Time.time >= proximoEspinhos)
        {
            proximoEspinhos = Time.time + 2.2f;
            var g = Jogo.Forma(PrimitiveType.Cube, transform.position + dir * .8f, new Vector3(.2f, .2f, .7f), new Color(.25f, .85f, .25f), null);
            g.transform.forward = dir;
            g.AddComponent<ProjetilEspinhoVenenoso>().Criar(jogo, alvo, dir, 10f, dano * .6f, 3f);
        }
    }
}

public class Projetil : MonoBehaviour
{
    public const float RaioAcerto = 2.1f;
    public const float RaioAcertoChefe = 3.0f;

    Jogo jogo;
    Jogador dono;
    Vector3 dir;
    float alcanceRestante, distanciaPercorrida, vel = 24f;
    readonly HashSet<int> idsAtingidos = new HashSet<int>();

    public void Criar(Jogo j, Jogador d, Vector3 direcao, float alcance)
    {
        jogo = j;
        dono = d;
        dir = new Vector3(direcao.x, 0f, direcao.z);
        if (dir.sqrMagnitude < 0.0001f) dir = d != null ? new Vector3(d.transform.forward.x, 0f, d.transform.forward.z) : Vector3.forward;
        dir.Normalize();
        alcanceRestante = Mathf.Max(8f, alcance);
        var col = GetComponent<Collider>();
        if (col) Destroy(col);
    }

    public static float DistPontoSegmentoXZ(Vector3 p, Vector3 a, Vector3 b)
    {
        p.y = 0f; a.y = 0f; b.y = 0f;
        Vector3 ab = b - a;
        float lenSq = ab.sqrMagnitude;
        if (lenSq < 0.0001f) return Vector3.Distance(p, a);
        float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / lenSq);
        return Vector3.Distance(p, a + ab * t);
    }

    void Update()
    {
        if (jogo == null || dono == null) { Destroy(gameObject); return; }

        Vector3 posAnterior = transform.position;
        float passo = vel * Time.deltaTime;
        Vector3 posNova = posAnterior + dir * passo;
        transform.position = posNova;

        alcanceRestante -= passo;
        distanciaPercorrida += passo;

        var lista = jogo.inimigos.ToArray();
        for (int idx = 0; idx < lista.Length; idx++)
        {
            var ini = lista[idx];
            if (ini == null || ini.vida <= 0f) continue;

            int id = ini.GetInstanceID();
            if (idsAtingidos.Contains(id)) continue;

            float raio = ini.chefe ? RaioAcertoChefe : RaioAcerto;
            float distSeg = DistPontoSegmentoXZ(ini.transform.position, posAnterior, posNova);
            float distAtual = Vector3.Distance(
                new Vector3(ini.transform.position.x, 0f, ini.transform.position.z),
                new Vector3(posNova.x, 0f, posNova.z)
            );

            if (distSeg <= raio || distAtual <= raio * 0.85f)
            {
                idsAtingidos.Add(id);
                dono.Acertar(ini);
                if (!dono.perfura) { Destroy(gameObject); return; }
            }
        }

        if (alcanceRestante <= 0f || (distanciaPercorrida > 1.4f && !jogo.Livre(posNova)))
            Destroy(gameObject);
    }
}