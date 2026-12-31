using System;
using System.Collections.Generic;
using UnityEngine;

public class Habilidade
{
    public string nome;
    public float recarga, custoEnergia;
    public Action<Jogador, Jogo> usar;

    public Habilidade(string n, float r, Action<Jogador, Jogo> u, float custo = 0f)
    {
        nome = n; recarga = r; usar = u; custoEnergia = custo;
    }

    public static Habilidade Inicial(string classe)
    {
        switch (classe)
        {
            case "Mago": return new Habilidade("Escudo Arcano", 8f, (j, g) => j.AtivarEscudoArcano(4f), 14f);
            case "Clérigo": return new Habilidade("Cura Divina", 7f, (j, g) => j.Curar(30f), 15f);
            case "Shaman": return new Habilidade("Aura de Urso", 10f, (j, g) => j.AtivarAuraUrso(5f), 16f);
            case "Missionário": return new Habilidade("Área de Adoração", 12f, (j, g) => j.AtivarAdoracao(4f), 18f);
            case "Pistoleiro": return new Habilidade("Disparada Rápida", 6f, (j, g) => j.DispararLeque(3), 12f);
            case "Guerreiro": return new Habilidade("Corte Amplo", 5f, (j, g) => j.CorteAmplo(), 12f);
            case "Ladino": return new Habilidade("Passo Sombrio", 5f, (j, g) => j.AtivarInvisivel(2f), 12f);
            case "Bruto": return new Habilidade("Pancada", 6f, (j, g) => j.Pancada360(), 14f);
            default: return new Habilidade("Tiro Duplo", 4f, (j, g) => j.DispararLeque(2), 10f);
        }
    }
}

public class ArmadilhaPregoCacador : MonoBehaviour
{
    Jogo jogo;
    float raio = 1.8f, dano = 10f, chanceSang = 0.50f;
    bool usada;

    public void Criar(Jogo j, float r = 1.8f, float d = 10f, float chanceSangramento = 0.50f)
    {
        jogo = j; raio = r; dano = d; chanceSang = chanceSangramento;
        var col = GetComponent<Collider>(); if (col) Destroy(col);
    }

    void Update()
    {
        if (usada || !jogo || !jogo.Ativo) return;
        foreach (var ini in jogo.inimigos.ToArray())
        {
            if (!ini || ini.vida <= 0f) continue;
            var diff = ini.transform.position - transform.position; diff.y = 0f;
            if (diff.magnitude <= raio)
            {
                usada = true;
                OndaChao.Criar(transform.position, raio, new Color(0.85f, 0.2f, 0.15f, 0.5f), 0.25f);
                foreach (var alvo in jogo.inimigos.ToArray())
                {
                    if (!alvo || alvo.vida <= 0f) continue;
                    var d2 = alvo.transform.position - transform.position; d2.y = 0f;
                    if (d2.magnitude <= raio)
                    {
                        alvo.Ferir(dano, false, true, TipoDano.Normal);
                        if (UnityEngine.Random.value < chanceSang)
                            alvo.AplicarSangramento(4f, 3f);
                    }
                }
                Destroy(gameObject);
                return;
            }
        }
    }
}

public class ArameFarpadoCacador : MonoBehaviour
{
    Jogo jogo;
    float raio = 2.0f;
    int nivel = 1;
    bool usada;

    public void Criar(Jogo j, float r = 2.0f, int nv = 1)
    {
        jogo = j; raio = r; nivel = Mathf.Max(1, nv);
        var col = GetComponent<Collider>(); if (col) Destroy(col);
    }

    void Update()
    {
        if (usada || !jogo || !jogo.Ativo) return;
        foreach (var ini in jogo.inimigos.ToArray())
        {
            if (!ini || ini.vida <= 0f) continue;
            var diff = ini.transform.position - transform.position; diff.y = 0f;
            if (diff.magnitude <= raio)
            {
                usada = true;
                OndaChao.Criar(transform.position, raio, new Color(0.75f, 0.75f, 0.8f, 0.55f), 0.25f);
                foreach (var alvo in jogo.inimigos.ToArray())
                {
                    if (!alvo || alvo.vida <= 0f) continue;
                    var d2 = alvo.transform.position - transform.position; d2.y = 0f;
                    if (d2.magnitude <= raio)
                    {
                        float danoPerf = UnityEngine.Random.Range(8f + (nivel - 1) * 3f, 12f + (nivel - 1) * 4f);
                        alvo.Ferir(danoPerf, false, true, TipoDano.Normal);
                        alvo.Paralisar(2.0f + (nivel - 1) * 0.5f);
                        if (UnityEngine.Random.value < Mathf.Min(1f, 0.60f + (nivel - 1) * 0.15f))
                            alvo.AplicarSangramento(4.5f, 3.5f);
                    }
                }
                Destroy(gameObject);
                return;
            }
        }
    }
}

public class PombaDaVida : MonoBehaviour
{
    Jogador dono;
    float fim, angulo;
    int nivel = 1;

    public void Criar(Jogador d, float duracao = 10f, int nv = 1)
    {
        dono = d; fim = Time.time + duracao; nivel = Mathf.Max(1, nv);
        var col = GetComponent<Collider>(); if (col) Destroy(col);
    }

    public void DisparaCura()
    {
        if (!dono) return;
        float maxPct = 0.10f + (nivel - 1) * 0.03f;
        float pct = UnityEngine.Random.Range(0.01f, maxPct);
        var proj = Jogo.Forma(PrimitiveType.Sphere, transform.position, Vector3.one * 0.35f, new Color(0.45f, 1f, 0.55f), null);
        proj.AddComponent<ProjetilVidaPomba>().Criar(dono, dono.vidaMax * pct);
    }

    void Update()
    {
        if (!dono || Time.time >= fim)
        {
            if (dono && dono.pombaAtiva == this) dono.pombaAtiva = null;
            Destroy(gameObject);
            return;
        }
        angulo += 2.6f * Time.deltaTime;
        transform.position = dono.transform.position + new Vector3(Mathf.Cos(angulo) * 1.8f, 1.9f, Mathf.Sin(angulo) * 1.8f);
    }
}

public class ProjetilVidaPomba : MonoBehaviour
{
    Jogador alvo; float cura;
    public void Criar(Jogador a, float valorCura) { alvo = a; cura = valorCura; var col = GetComponent<Collider>(); if (col) Destroy(col); }
    void Update()
    {
        if (!alvo) { Destroy(gameObject); return; }
        Vector3 dir = alvo.transform.position - transform.position;
        if (dir.magnitude <= 0.7f)
        {
            alvo.Curar(cura);
            OndaChao.Criar(alvo.transform.position, 1.1f, new Color(0.4f, 1f, 0.5f, 0.35f), 0.2f, alvo.transform);
            Destroy(gameObject);
            return;
        }
        transform.position += dir.normalized * 12f * Time.deltaTime;
    }
}

public class LoboEspiritual : MonoBehaviour
{
    Jogo jogo; Jogador dono; public float vida = 30f; float proximoAtaque, vel = 6.8f; int nivel = 1;
    public void Criar(Jogo j, Jogador d, float vidaInicial = 30f, int nv = 1)
    { jogo = j; dono = d; vida = vidaInicial; nivel = Mathf.Max(1, nv); var col = GetComponent<Collider>(); if (col) Destroy(col); }
    public void Ferir(float d)
    {
        vida -= d;
        (GetComponent<FlashDano>() ?? gameObject.AddComponent<FlashDano>()).Piscar(Color.white, 0.08f);
        if (vida <= 0f) Destroy(gameObject);
    }
    void Update()
    {
        if (!jogo || !jogo.Ativo || !dono || vida <= 0f) return;
        Inimigo alvo = null; float melhorDist = 14f;
        foreach (var ini in jogo.inimigos)
        {
            if (!ini || ini.vida <= 0f) continue;
            float dist = Vector3.Distance(transform.position, ini.transform.position);
            if (dist < melhorDist) { melhorDist = dist; alvo = ini; }
        }
        if (!alvo) return;
        Vector3 diff = alvo.transform.position - transform.position; diff.y = 0f;
        if (diff.magnitude > 1.5f) { transform.forward = diff.normalized; transform.position += diff.normalized * vel * Time.deltaTime; }
        else if (Time.time >= proximoAtaque)
        {
            proximoAtaque = Time.time + 0.9f;
            float bonusSabC = RegrasAtributos.CalcularBonusEscalaArma(dono, 4, 'C');
            float dano = UnityEngine.Random.Range(5f + (nivel - 1) * 3f, 10f + (nivel - 1) * 4f) + bonusSabC;
            alvo.alvoLobo = this;
            alvo.Ferir(dano, false, true, TipoDano.Normal);
        }
    }
}

public class PocaVenenosaCrepusculo : MonoBehaviour
{
    Jogo jogo; float fim, proximoTick, raio = 2.6f;
    public void Criar(Jogo j, float duracao = 2f) { jogo = j; fim = Time.time + duracao; var col = GetComponent<Collider>(); if (col) Destroy(col); }
    void Update()
    {
        if (!jogo || !jogo.Ativo || Time.time >= fim) { Destroy(gameObject); return; }
        if (Time.time < proximoTick) return;
        proximoTick = Time.time + 0.4f;
        foreach (var ini in jogo.inimigos.ToArray())
        {
            if (!ini || ini.vida <= 0f) continue;
            if (Vector3.Distance(ini.transform.position, transform.position) <= raio)
            { ini.Ferir(8f, false, false, TipoDano.Necrotico); ini.AplicarVeneno(6f, 2.5f); }
        }
    }
}

public class AreaAmplificadoraEletricoGelo : MonoBehaviour
{
    public static readonly List<AreaAmplificadoraEletricoGelo> Ativas = new List<AreaAmplificadoraEletricoGelo>();
    public float raio = 4.2f; float fim;
    public void Criar(float duracao = 4f, float r = 4.2f) { raio = r; fim = Time.time + duracao; Ativas.Add(this); var col = GetComponent<Collider>(); if (col) Destroy(col); }
    void OnDestroy() => Ativas.Remove(this);
    void Update() { if (Time.time >= fim) Destroy(gameObject); }
    public static bool EstaEmArea(Vector3 pos)
    {
        for (int i = Ativas.Count - 1; i >= 0; i--)
        {
            if (!Ativas[i]) { Ativas.RemoveAt(i); continue; }
            if (Vector3.Distance(Ativas[i].transform.position, pos) <= Ativas[i].raio) return true;
        }
        return false;
    }
}

public class GatoNekonomicoin : MonoBehaviour
{
    Jogo jogo; Jogador dono; public float vida = 10f; float proximoAtaque, vel = 7.8f; bool sangra40;
    public void Criar(Jogo j, Jogador d, bool sangramentoS) { jogo = j; dono = d; vida = 10f; sangra40 = sangramentoS; var col = GetComponent<Collider>(); if (col) Destroy(col); }
    public void Ferir(float d)
    {
        vida -= d;
        (GetComponent<FlashDano>() ?? gameObject.AddComponent<FlashDano>()).Piscar(Color.white, 0.08f);
        if (vida <= 0f)
        {
            if (dono && Nota.Nivel(dono.pontos[4]) >= 5) dono.Curar(UnityEngine.Random.Range(1f, 31f));
            Destroy(gameObject);
        }
    }
    void Update()
    {
        if (!jogo || !jogo.Ativo || !dono || vida <= 0f) return;
        Inimigo alvo = null; float melhor = 14f;
        foreach (var ini in jogo.inimigos)
        {
            if (!ini || ini.vida <= 0f) continue;
            float dist = Vector3.Distance(transform.position, ini.transform.position);
            if (dist < melhor) { melhor = dist; alvo = ini; }
        }
        if (!alvo) return;
        Vector3 diff = alvo.transform.position - transform.position; diff.y = 0f;
        if (diff.magnitude > 1.4f) { transform.forward = diff.normalized; transform.position += diff.normalized * vel * Time.deltaTime; }
        else if (Time.time >= proximoAtaque)
        {
            proximoAtaque = Time.time + 0.75f;
            float bonusSabB = RegrasAtributos.CalcularBonusEscalaArma(dono, 4, 'B');
            float danoGato = 18f + 7f + bonusSabB;
            alvo.alvoGato = this;
            if (sangra40 && UnityEngine.Random.value < 0.40f) alvo.AplicarSangramento(4f, 3f);
            float vidaAntes = alvo.vida;
            alvo.Ferir(danoGato, false, false, TipoDano.Normal);
            if (vidaAntes > 0f && (!alvo || alvo.vida <= 0f)) jogo.Ganhar(1);
        }
    }
}

public class ProjetilTiroFulmegante : MonoBehaviour
{
    Jogo jogo; Jogador dono; Vector3 dir; float dano, vel = 38f, resta = 22f, chanceSang, durSang; bool faminto, critico;
    public void Criar(Jogo j, Jogador d, Vector3 direcao, float danoTotal, bool ehCritico, float chanceSangramento, float duracaoSangramento, bool ehFaminto)
    {
        jogo = j; dono = d; dir = new Vector3(direcao.x, 0f, direcao.z).normalized;
        if (dir.sqrMagnitude < 0.001f) dir = Vector3.forward;
        dano = danoTotal; critico = ehCritico; chanceSang = chanceSangramento; durSang = duracaoSangramento; faminto = ehFaminto;
        var col = GetComponent<Collider>(); if (col) Destroy(col);
    }
    void Update()
    {
        if (!jogo || !dono || !jogo.Ativo) { Destroy(gameObject); return; }
        Vector3 ant = transform.position; float passo = vel * Time.deltaTime; Vector3 nova = ant + dir * passo;
        transform.position = nova; resta -= passo;
        foreach (var ini in jogo.inimigos.ToArray())
        {
            if (!ini || ini.vida <= 0f) continue;
            float raio = ini.chefe ? Projetil.RaioAcertoChefe : Projetil.RaioAcerto;
            if (Projetil.DistPontoSegmentoXZ(ini.transform.position, ant, nova) <= raio)
            {
                float vidaAntes = ini.vida;
                ini.Ferir(dano, critico, true, TipoDano.Normal);
                if (critico && UnityEngine.Random.value < chanceSang) ini.AplicarSangramento(4f + dono.pontos[1] * 0.25f, durSang);
                if (faminto && vidaAntes > 0f && (!ini || ini.vida <= 0f)) dono.Curar(dano);
                Destroy(gameObject); return;
            }
        }
        if (resta <= 0f || !jogo.Livre(nova)) Destroy(gameObject);
    }
}

public class BalaRicochetePistoleiro : MonoBehaviour
{
    Jogo jogo; Jogador dono; Vector3 dir; float vel = 24f, dano, fim, distPercorrida;
    readonly HashSet<int> atingidos = new HashSet<int>();
    public void Criar(Jogo j, Jogador d, Vector3 direcao, float danoTotal, float duracao)
    {
        jogo = j; dono = d; dir = new Vector3(direcao.x, 0f, direcao.z).normalized;
        if (dir.sqrMagnitude < 0.001f) dir = Vector3.forward;
        dano = danoTotal; fim = Time.time + duracao;
        var col = GetComponent<Collider>(); if (col) Destroy(col);
    }
    void Update()
    {
        if (!jogo || !dono || !jogo.Ativo || Time.time >= fim) { Destroy(gameObject); return; }
        Vector3 ant = transform.position; float passo = vel * Time.deltaTime; distPercorrida += passo; Vector3 prox = ant + dir * passo;
        if (distPercorrida > 0.7f && !jogo.Livre(prox))
        {
            if (!jogo.Livre(new Vector3(prox.x, ant.y, ant.z))) dir.x = -dir.x; else dir.z = -dir.z;
            atingidos.Clear(); prox = ant + dir * passo;
        }
        transform.position = prox;
        foreach (var ini in jogo.inimigos.ToArray())
        {
            if (!ini || ini.vida <= 0f || atingidos.Contains(ini.GetInstanceID())) continue;
            float raio = ini.chefe ? Projetil.RaioAcertoChefe : Projetil.RaioAcerto;
            if (Projetil.DistPontoSegmentoXZ(ini.transform.position, ant, prox) <= raio)
            { atingidos.Add(ini.GetInstanceID()); ini.Ferir(dano, false, true, TipoDano.Normal); }
        }
    }
}

public class ProjetilExplosivoPistoleiro : MonoBehaviour
{
    Jogo jogo; Jogador dono; Vector3 dir; float vel = 20f, resta = 16f, dano, raioExp, durArea; bool atraiAbstrato;
    public void Criar(Jogo j, Jogador d, Vector3 direcao, float danoTotal, float raioExplosao, float duracaoArea, bool atrai)
    { jogo = j; dono = d; dir = new Vector3(direcao.x, 0f, direcao.z).normalized; dano = danoTotal; raioExp = raioExplosao; durArea = duracaoArea; atraiAbstrato = atrai; var col = GetComponent<Collider>(); if (col) Destroy(col); }
    void Explodir(Vector3 centro)
    {
        var onda = OndaChao.Criar(centro, raioExp, new Color(1f, 0.35f, 0.05f, 0.6f), Mathf.Max(0.35f, durArea));
        if (atraiAbstrato) onda.AddComponent<ZonaAtracaoAbstrato>().Criar(jogo, centro, raioExp, durArea);
        foreach (var ini in jogo.inimigos.ToArray())
        {
            if (!ini || ini.vida <= 0f) continue;
            if (Vector3.Distance(ini.transform.position, centro) <= raioExp)
            { ini.Ferir(dano, false, false, TipoDano.Fogo); if (UnityEngine.Random.value < 0.30f) ini.AplicarStagger(1.2f); }
        }
        Destroy(gameObject);
    }
    void Update()
    {
        if (!jogo || !dono || !jogo.Ativo) { Destroy(gameObject); return; }
        Vector3 ant = transform.position; float passo = vel * Time.deltaTime; Vector3 nova = ant + dir * passo;
        transform.position = nova; resta -= passo;
        foreach (var ini in jogo.inimigos.ToArray())
        {
            if (!ini || ini.vida <= 0f) continue;
            float raio = ini.chefe ? Projetil.RaioAcertoChefe : Projetil.RaioAcerto;
            if (Projetil.DistPontoSegmentoXZ(ini.transform.position, ant, nova) <= raio) { Explodir(nova); return; }
        }
        if (resta <= 0f || !jogo.Livre(nova)) Explodir(nova);
    }
}

public class ZonaAtracaoAbstrato : MonoBehaviour
{
    Jogo jogo; Vector3 centro; float raio, fim;
    public void Criar(Jogo j, Vector3 pos, float r, float dur) { jogo = j; centro = pos; raio = r; fim = Time.time + dur; }
    void Update()
    {
        if (!jogo || !jogo.Ativo || Time.time >= fim) { Destroy(gameObject); return; }
        foreach (var ini in jogo.inimigos.ToArray())
        {
            if (!ini || ini.vida <= 0f) continue;
            Vector3 dir = centro - ini.transform.position; dir.y = 0f;
            if (dir.magnitude <= raio * 1.6f && dir.magnitude > 0.25f) ini.transform.position += dir.normalized * 6.5f * Time.deltaTime;
        }
    }
}