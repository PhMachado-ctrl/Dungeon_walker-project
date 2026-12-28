using System;
using System.Collections.Generic;
using UnityEngine;

public enum TipoDano { Normal, Fogo, Gelo, Eletrico, Deifico, Necrotico }
public enum RaridadeBau { Comum, Raro, Epico, Lendario }

public class Habilidade
{
    public string nome;
    public float recarga, custoEnergia;
    public Action<Jogador, Jogo> usar;

    public Habilidade(string n, float r, Action<Jogador, Jogo> u, float custo = 15f)
    { nome = n; recarga = r; custoEnergia = custo; usar = u; }

    public static Habilidade[] Iniciais(string classe)
    {
        switch (classe)
        {
            case "Mago": return new[] { new Habilidade("Escudo Arcano", 8f, (j, g) => j.AtivarEscudo(4f, .4f), 14f), null, null };
            case "Clérigo": return new[] { new Habilidade("Cura Divina", 7f, (j, g) => { j.Curar(30f); OndaChao.Criar(j.transform.position, 2.5f, new Color(.4f, 1f, .5f, .5f)); }, 15f), null, null };
            case "Shaman": return new[] { new Habilidade("Aura de Urso", 10f, (j, g) => j.AtivarAuraUrso(5f), 16f), null, null };
            case "Missionário": return new[] { new Habilidade("Área de Adoração", 12f, (j, g) => { OndaChao.Criar(j.transform.position, 6f, new Color(1f, .9f, .3f, .45f), 4f); j.AtivarAreaAdoracao(4f, 6f); }, 18f), null, null };
            case "Pistoleiro": return new[] { new Habilidade("Disparada Rápida", 6f, (j, g) => j.DisparadaRapida(), 12f), null, null };
            case "Guerreiro": return new[] { new Habilidade("Corte Amplo", 5f, (j, g) => j.GolpeEspecial(4f, 180f, 1.5f), 12f), null, null };
            case "Ladino": return new[] { new Habilidade("Passo Sombrio", 5f, (j, g) => j.invisivelAte = Time.time + 2f, 12f), null, null };
            case "Bruto": return new[] { new Habilidade("Pancada", 6f, (j, g) => j.GolpeEspecial(3.5f, 360f, 2f), 14f), null, null };
            case "Caçador": return new[] { new Habilidade("Tiro Duplo", 4f, (j, g) => j.TiroDuplo(), 10f), null, null };
            default: return new Habilidade[3];
        }
    }
}

public class BuracoChao : MonoBehaviour
{
    Jogo jogo; Jogador jogador; public float raio = 1.6f;
    public void Criar(Jogo j, Jogador jog, float r = 1.6f) { jogo = j; jogador = jog; raio = r; Destroy(GetComponent<Collider>()); }

    void Update()
    {
        if (!jogo || !jogo.Ativo) return;
        if (jogador)
        {
            Vector3 diff = jogador.transform.position - transform.position; diff.y = 0f;
            bool emDash = Input.GetKey(KeyCode.Space);
            if (diff.magnitude <= raio * 0.72f && !emDash)
                jogador.Ferir(999f, true);
        }

        foreach (var ini in jogo.inimigos.ToArray())
        {
            if (!ini || ini.ignoraParedes || ini.tipo == TipoInimigo.Morcego) continue;
            Vector3 diff = ini.transform.position - transform.position; diff.y = 0f;
            if (diff.magnitude <= raio * 0.6f)
                ini.Ferir(999f, true, true, TipoDano.Normal);
        }
    }
}

public class EspinhosChaoCiclicos : MonoBehaviour
{
    Jogo jogo; Jogador alvo; float dano, proximoDano;
    public void Criar(Jogo j, Jogador a, float d = 14f) { jogo = j; alvo = a; dano = d; Destroy(GetComponent<Collider>()); }

    void Update()
    {
        if (!jogo || !jogo.Ativo || !alvo) return;
        float ciclo = Time.time % 2.4f;
        bool levantado = ciclo < 1.1f;
        transform.localScale = new Vector3(1.4f, levantado ? 0.9f : 0.12f, 1.4f);

        if (levantado && Time.time >= proximoDano)
        {
            Vector3 diff = alvo.transform.position - transform.position; diff.y = 0f;
            if (diff.magnitude <= 1.15f) { proximoDano = Time.time + 0.7f; alvo.Ferir(dano, false); }
        }
    }
}

public class EspinhosParedeProximidade : MonoBehaviour
{
    Jogo jogo;
    Jogador alvo;
    Vector3 dirParaDentro;
    Vector3 posBase;
    float dano, proximoDano, tempoRecolher;
    bool armado = true;
    bool estendido;
    float extensaoAtual = -0.35f;

    public void Criar(Jogo j, Jogador a, Vector3 direcaoParaDentro, float d = 16f)
    {
        jogo = j;
        alvo = a;
        dirParaDentro = new Vector3(direcaoParaDentro.x, 0f, direcaoParaDentro.z).normalized;
        if (dirParaDentro.sqrMagnitude < 0.001f) dirParaDentro = Vector3.left;
        dano = d;
        posBase = transform.position;

        var col = GetComponent<Collider>();
        if (col) Destroy(col);

        var rendPai = GetComponent<Renderer>();
        if (rendPai) rendPai.enabled = false;

        Vector3 tangente = new Vector3(-dirParaDentro.z, 0f, dirParaDentro.x);
        transform.rotation = Quaternion.LookRotation(dirParaDentro, Vector3.up);

        int qtdPontas = 4;
        float espaco = 0.42f;
        for (int i = 0; i < qtdPontas; i++)
        {
            float offset = (i - (qtdPontas - 1) * 0.5f) * espaco;
            Vector3 localPos = tangente * offset + Vector3.up * 0.45f;
            var ponta = Jogo.Forma(
                PrimitiveType.Cube,
                posBase + localPos,
                new Vector3(0.14f, 0.22f, 1.15f),
                new Color(0.82f, 0.22f, 0.22f),
                transform
            );
            ponta.transform.rotation = Quaternion.LookRotation(dirParaDentro, Vector3.up);
            var c = ponta.GetComponent<Collider>();
            if (c) Destroy(c);
        }

        // Comeca rente a face interna da parede
        extensaoAtual = -0.35f;
        transform.position = posBase + dirParaDentro * extensaoAtual;
    }

    void Update()
    {
        if (!jogo || !jogo.Ativo || !alvo) return;

        Vector3 frenteDeteccao = posBase + dirParaDentro * 1.15f;
        Vector3 diff = alvo.transform.position - frenteDeteccao;
        diff.y = 0f;

        if (armado && !estendido && diff.magnitude <= 1.65f)
        {
            estendido = true;
            armado = false;
            tempoRecolher = Time.time + 1.1f;
            alvo.Ferir(dano, false);
        }
        else if (estendido && Time.time >= tempoRecolher)
        {
            estendido = false;
        }
        else if (!estendido && !armado && diff.magnitude > 2.8f)
        {
            armado = true;
        }

        float alvoExtensao = estendido ? 1.05f : -0.35f;
        extensaoAtual = Mathf.MoveTowards(extensaoAtual, alvoExtensao, 10.5f * Time.deltaTime);
        transform.position = posBase + dirParaDentro * extensaoAtual;

        if (estendido && Time.time >= proximoDano)
        {
            Vector3 diffPonta = alvo.transform.position - (posBase + dirParaDentro * 0.65f);
            diffPonta.y = 0f;
            if (diffPonta.magnitude <= 1.15f)
            {
                proximoDano = Time.time + 0.6f;
                alvo.Ferir(dano * 0.5f, false);
            }
        }
    }
}

public class LaminaVaivem : MonoBehaviour
{
    Jogo jogo;
    Jogador alvo;
    Vector3 centro, eixo;
    float amplitude, velocidade, dano, proximoDano, fase;

    public void Criar(Jogo j, Jogador a, Vector3 posCentro, Vector3 dirEixo, float amp = 3.2f, float vel = 2.6f, float d = 18f)
    {
        jogo = j;
        alvo = a;
        centro = posCentro;
        eixo = dirEixo.sqrMagnitude > 0.001f ? dirEixo.normalized : Vector3.right;
        amplitude = amp;
        velocidade = vel;
        dano = d;
        fase = UnityEngine.Random.Range(0f, Mathf.PI * 2f); // dessincroniza as lâminas
        Destroy(GetComponent<Collider>());
    }

    void Update()
    {
        if (!jogo || !jogo.Ativo || !alvo) return;

        float desloc = Mathf.Sin(Time.time * velocidade + fase) * amplitude;
        transform.position = centro + eixo * desloc;

        // Gira conforme o eixo principal de movimento
        if (Mathf.Abs(eixo.y) > 0.5f)
            transform.Rotate(Vector3.forward * 420f * Time.deltaTime);
        else
            transform.Rotate(Vector3.up * 420f * Time.deltaTime);

        Vector3 diff = alvo.transform.position - transform.position;
        if (diff.magnitude <= 1.2f && Time.time >= proximoDano)
        {
            proximoDano = Time.time + 0.55f;
            alvo.Ferir(dano, false);
        }
    }
}
public class BarrilExplosivo : MonoBehaviour
{
    Jogo jogo; float raio = 4.2f, dano = 55f; bool explodiu;
    public void Criar(Jogo j) { jogo = j; Destroy(GetComponent<Collider>()); }

    void Update()
    {
        if (explodiu || !jogo || !jogo.Ativo) return;
        foreach (var p in FindObjectsByType<Projetil>(FindObjectsSortMode.None))
        {
            if (!p) continue;
            Vector3 diff = p.transform.position - transform.position; diff.y = 0f;
            if (diff.magnitude <= 1.25f) { Explodir(); return; }
        }
    }

    public void Explodir()
    {
        if (explodiu) return;
        explodiu = true;
        OndaChao.Criar(transform.position, raio, new Color(1f, 0.35f, 0.05f, 0.7f), 0.35f);
        if (jogo.jogador && Vector3.Distance(jogo.jogador.transform.position, transform.position) <= raio)
            jogo.jogador.Ferir(dano * 0.5f, false);
        foreach (var ini in jogo.inimigos.ToArray())
        {
            if (!ini) continue;
            if (Vector3.Distance(ini.transform.position, transform.position) <= raio)
                ini.Ferir(dano, true, true, TipoDano.Fogo);
        }
        Destroy(gameObject);
    }
}

public class MacaCurativa : MonoBehaviour
{
    Jogador alvo; float cura, fim;
    public void Criar(Jogador a, float valorCura, float duracao = 6f) { alvo = a; cura = valorCura; fim = Time.time + duracao; Destroy(GetComponent<Collider>()); }

    void Update()
    {
        if (!alvo || Time.time >= fim) { Destroy(gameObject); return; }
        if (transform.position.y > .35f) transform.position += Vector3.down * 4.5f * Time.deltaTime;
        var v = alvo.transform.position - transform.position; v.y = 0;
        if (v.magnitude <= 1.25f) { alvo.Curar(cura); Destroy(gameObject); }
    }
}

public class CirculoFocoIgneo : MonoBehaviour
{
    Jogo jogo; Jogador dono; float dano, raio = 2.6f, fim; bool explodiu;
    public void Criar(Jogo j, Jogador d, float danoFogo, float raioExplosao = 2.6f, float duracao = 10f)
    { jogo = j; dono = d; dano = danoFogo; raio = raioExplosao; fim = Time.time + duracao; }

    void Update()
    {
        if (explodiu || !jogo || !jogo.Ativo) return;
        if (Time.time >= fim) { Destroy(gameObject); return; }
        foreach (var ini in jogo.inimigos.ToArray())
        {
            if (!ini) continue;
            var v = ini.transform.position - transform.position; v.y = 0;
            if (v.magnitude <= raio) { Explodir(); return; }
        }
    }

    void Explodir()
    {
        explodiu = true;
        OndaChao.Criar(transform.position, raio, new Color(1f, .35f, .05f, .7f), .35f);
        foreach (var ini in jogo.inimigos.ToArray())
        {
            if (!ini) continue;
            var v = ini.transform.position - transform.position; v.y = 0;
            if (v.magnitude <= raio) ini.Ferir(dano, dono != null && dono.RaizesAtivas, false, TipoDano.Fogo);
        }
        Destroy(gameObject);
    }
}

public class ProjetilMagicoEspecial : MonoBehaviour
{
    Jogo jogo; Jogador dono; Vector3 dir; float resta, distanciaPercorrida, dano, vel, raioAcerto, chanceParalisa;
    bool atravessa; TipoDano tipo;
    readonly HashSet<int> idsAtingidos = new HashSet<int>();

    public void Criar(Jogo j, Jogador d, Vector3 direcao, float alcance, float danoTotal, float velocidade, bool perfura, float raio = .9f, float paralisa = 0f, TipoDano tipoDano = TipoDano.Normal)
    {
        jogo = j; dono = d;
        dir = new Vector3(direcao.x, 0f, direcao.z);
        if (dir.sqrMagnitude < 0.0001f) dir = d != null ? new Vector3(d.transform.forward.x, 0f, d.transform.forward.z) : Vector3.forward;
        dir.Normalize();

        resta = Mathf.Max(8f, alcance);
        dano = danoTotal;
        vel = velocidade * 1.2f;
        atravessa = perfura;
        raioAcerto = Mathf.Max(raio, Projetil.RaioAcerto);
        chanceParalisa = paralisa;
        tipo = tipoDano;
        var col = GetComponent<Collider>(); if (col) Destroy(col);
    }

    void ExplodirArea(Vector3 centro, float raioExplosao, Inimigo alvoPrincipal)
    {
        OndaChao.Criar(centro, raioExplosao, new Color(1f, .4f, .05f, .6f), .3f);
        var lista = jogo.inimigos.ToArray();
        for (int idx = 0; idx < lista.Length; idx++)
        {
            var ini = lista[idx];
            if (ini == null || ini.vida <= 0f) continue;

            float d = Vector3.Distance(
                new Vector3(ini.transform.position.x, 0f, ini.transform.position.z),
                new Vector3(centro.x, 0f, centro.z)
            );
            if (d <= raioExplosao)
            {
                bool critForcado = tipo == TipoDano.Fogo && dono.RaizesAtivas;
                float mult = (ini == alvoPrincipal) ? 1f : 0.7f;
                ini.Ferir(dano * mult, true || critForcado, atravessa, tipo);
            }
        }
    }

    void Update()
    {
        if (dono == null || jogo == null) { Destroy(gameObject); return; }

        Vector3 posAnterior = transform.position;
        float passo = vel * Time.deltaTime;
        Vector3 posNova = posAnterior + dir * passo;
        transform.position = posNova;
        resta -= passo;
        distanciaPercorrida += passo;

        var lista = jogo.inimigos.ToArray();
        for (int idx = 0; idx < lista.Length; idx++)
        {
            var i = lista[idx];
            if (i == null || i.vida <= 0f) continue;

            int id = i.GetInstanceID();
            if (idsAtingidos.Contains(id)) continue;

            float raioEfetivo = i.chefe ? Mathf.Max(raioAcerto, Projetil.RaioAcertoChefe) : raioAcerto;
            float distSeg = Projetil.DistPontoSegmentoXZ(i.transform.position, posAnterior, posNova);
            float distAtual = Vector3.Distance(
                new Vector3(i.transform.position.x, 0f, i.transform.position.z),
                new Vector3(posNova.x, 0f, posNova.z)
            );

            if (distSeg > raioEfetivo && distAtual > raioEfetivo * 0.85f) continue;

            idsAtingidos.Add(id);

            if (tipo == TipoDano.Fogo && !atravessa)
            {
                ExplodirArea(posNova, Mathf.Max(2.8f, raioAcerto), i);
                Destroy(gameObject);
                return;
            }

            bool critForcado = tipo == TipoDano.Fogo && dono.RaizesAtivas;
            i.Ferir(dano, true || critForcado, atravessa, tipo);

            if (chanceParalisa > 0f)
            {
                float chanceFinal = i.NoLago ? Mathf.Min(.98f, chanceParalisa + .3f) : chanceParalisa;
                if (UnityEngine.Random.value < chanceFinal) i.Paralisar(1.8f);
            }

            if (!atravessa) { Destroy(gameObject); return; }
        }

        if (resta <= 0f || (distanciaPercorrida > 1.4f && !jogo.Livre(posNova)))
        {
            if (tipo == TipoDano.Fogo && !atravessa)
                ExplodirArea(posNova, Mathf.Max(2.6f, raioAcerto * 0.85f), null);
            Destroy(gameObject);
        }
    }
}

public class ProjetilEspinhoVenenoso : MonoBehaviour
{
    Jogo jogo; Jogador alvo; Vector3 dir; float resta, distanciaPercorrida, danoInicial, danoVeneno, vel = 15.5f;
    public void Criar(Jogo j, Jogador a, Vector3 direcao, float alcance, float dInicial, float dVeneno)
    {
        jogo = j; alvo = a;
        dir = new Vector3(direcao.x, 0f, direcao.z).normalized;
        if (dir.sqrMagnitude < 0.001f) dir = Vector3.forward;
        resta = Mathf.Max(1f, alcance); danoInicial = dInicial; danoVeneno = dVeneno;
        var col = GetComponent<Collider>(); if (col) Destroy(col);
    }

    void Update()
    {
        if (!alvo || !jogo || !jogo.Ativo) { Destroy(gameObject); return; }
        Vector3 posAnterior = transform.position;
        float passo = vel * Time.deltaTime;
        Vector3 posNova = posAnterior + dir * passo;
        transform.position = posNova;
        resta -= passo; distanciaPercorrida += passo;

        if (Projetil.DistPontoSegmentoXZ(alvo.transform.position, posAnterior, posNova) <= 1.2f)
        {
            alvo.Ferir(danoInicial, false);
            if (UnityEngine.Random.value <= 0.5f)
                alvo.AplicarVeneno(danoVeneno, 3f);
            Destroy(gameObject); return;
        }
        if (resta <= 0f || (distanciaPercorrida > 0.9f && !jogo.Livre(posNova))) Destroy(gameObject);
    }
}

public class BolaVentoQuicante : MonoBehaviour
{
    Jogo jogo; Jogador dono; Vector3 dir; float resta, distanciaPercorrida, dano;
    readonly HashSet<int> idsAtingidos = new HashSet<int>();

    public void Criar(Jogo j, Jogador d, Vector3 direcao, float alcance, float danoTotal)
    {
        jogo = j; dono = d;
        dir = new Vector3(direcao.x, 0f, direcao.z).normalized;
        if (dir.sqrMagnitude < 0.001f) dir = Vector3.forward;
        resta = Mathf.Max(1f, alcance); dano = danoTotal;
        var col = GetComponent<Collider>(); if (col) Destroy(col);
    }

    void Update()
    {
        if (!dono || !jogo || !jogo.Ativo) { Destroy(gameObject); return; }
        Vector3 posAnterior = transform.position;
        float passo = 21f * Time.deltaTime;
        distanciaPercorrida += passo;
        Vector3 prox = posAnterior + dir * passo;
        if (distanciaPercorrida > 0.9f && !jogo.Livre(prox))
        {
            dir = Vector3.Reflect(dir, new Vector3(UnityEngine.Random.Range(-1f, 1f), 0, UnityEngine.Random.Range(-1f, 1f)).normalized);
            dir.y = 0f; dir.Normalize(); idsAtingidos.Clear();
            prox = posAnterior + dir * passo;
        }
        transform.position = prox; resta -= passo;
        foreach (var i in jogo.inimigos.ToArray())
        {
            if (!i || i.vida <= 0f || !idsAtingidos.Add(i.GetInstanceID())) continue;
            float raio = i.chefe ? Projetil.RaioAcertoChefe : Projetil.RaioAcerto;
            if (Projetil.DistPontoSegmentoXZ(i.transform.position, posAnterior, prox) <= raio)
                i.Ferir(dano * dono.MultVentoCaos, false, false, TipoDano.Normal);
        }
        if (resta <= 0f) Destroy(gameObject);
    }
}

public class LancaDeificaRetorno : MonoBehaviour
{
    Jogo jogo; Jogador dono; Vector3 dir; float dano, alcanceMax, percorrido; bool voltando;
    readonly HashSet<int> idsAtingidos = new HashSet<int>();

    public void Criar(Jogo j, Jogador d, Vector3 direcao, float alcance, float danoTotal)
    {
        jogo = j; dono = d;
        dir = new Vector3(direcao.x, 0f, direcao.z).normalized;
        if (dir.sqrMagnitude < 0.001f) dir = Vector3.forward;
        alcanceMax = Mathf.Max(1f, alcance); dano = danoTotal;
        var col = GetComponent<Collider>(); if (col) Destroy(col);
    }

    void Update()
    {
        if (!dono || !jogo || !jogo.Ativo) { Destroy(gameObject); return; }
        Vector3 posAnterior = transform.position;
        float vel = 28f;
        Vector3 posNova;
        if (!voltando)
        {
            Vector3 p = dir * vel * Time.deltaTime;
            posNova = posAnterior + p; transform.position = posNova; percorrido += p.magnitude;
            if (percorrido >= alcanceMax) { voltando = true; idsAtingidos.Clear(); }
        }
        else
        {
            Vector3 toPlayer = dono.transform.position - posAnterior; toPlayer.y = 0;
            if (toPlayer.magnitude < 1.15f) { Destroy(gameObject); return; }
            posNova = posAnterior + toPlayer.normalized * vel * Time.deltaTime;
            transform.position = posNova;
        }
        foreach (var i in jogo.inimigos.ToArray())
        {
            if (!i || i.vida <= 0f || !idsAtingidos.Add(i.GetInstanceID())) continue;
            float raio = i.chefe ? Projetil.RaioAcertoChefe : Projetil.RaioAcerto;
            if (Projetil.DistPontoSegmentoXZ(i.transform.position, posAnterior, posNova) <= raio)
                i.Ferir(dano, true, true, TipoDano.Deifico);
        }
    }
}

public class EspiritoBenevolente : MonoBehaviour
{
    Jogo jogo; Jogador dono; float fim, dano, proximoAtaque;
    public void Criar(Jogo j, Jogador d, float duracao, float danoBase) { jogo = j; dono = d; fim = Time.time + duracao; dano = danoBase; Destroy(GetComponent<Collider>()); }

    void Update()
    {
        if (!dono || !jogo || !jogo.Ativo || Time.time >= fim) { Destroy(gameObject); return; }
        Inimigo alvo = null; float melhor = 10f;
        foreach (var i in jogo.inimigos)
        {
            if (!i) continue;
            float d = Vector3.Distance(transform.position, i.transform.position);
            if (d < melhor) { melhor = d; alvo = i; }
        }
        if (!alvo) return;
        Vector3 dir = alvo.transform.position - transform.position; dir.y = 0;
        if (dir.magnitude > 1.5f) transform.position += dir.normalized * 8.5f * Time.deltaTime;
        else if (Time.time >= proximoAtaque) { proximoAtaque = Time.time + .65f; alvo.Ferir(dano, false, false, TipoDano.Deifico); }
    }
}

public class FlashDano : MonoBehaviour
{
    readonly List<Renderer> renderers = new List<Renderer>();
    readonly List<Color> coresOriginais = new List<Color>();
    readonly List<string> propsCor = new List<string>();
    float fim;

    void Awake()
    {
        foreach (var r in GetComponentsInChildren<Renderer>(true))
        {
            if (!r || !r.sharedMaterial) continue;
            string prop = r.sharedMaterial.HasProperty("_BaseColor") ? "_BaseColor"
                        : r.sharedMaterial.HasProperty("_Color") ? "_Color" : null;
            if (prop == null) continue;
            renderers.Add(r); propsCor.Add(prop); coresOriginais.Add(r.sharedMaterial.GetColor(prop));
        }
    }

    public void Piscar(Color cor, float duracao = .1f)
    {
        for (int i = 0; i < renderers.Count; i++) if (renderers[i]) renderers[i].material.SetColor(propsCor[i], cor);
        fim = Time.time + duracao;
    }

    void Update()
    {
        if (fim <= 0f || Time.time < fim) return;
        for (int i = 0; i < renderers.Count; i++) if (renderers[i]) renderers[i].material.SetColor(propsCor[i], coresOriginais[i]);
        fim = 0f;
    }
}

public class NumeroDano : MonoBehaviour
{
    string texto; Color cor; float fim, velY = 2.2f;
    public static void Criar(Vector3 pos, float valor, bool critico = false, bool perfurante = false)
    {
        var g = new GameObject("NumeroDano");
        g.transform.position = pos + Vector3.up * 2.2f + new Vector3(UnityEngine.Random.Range(-.4f, .4f), 0, 0);
        var nd = g.AddComponent<NumeroDano>();
        nd.texto = critico ? $"{Mathf.CeilToInt(valor)}!" : (perfurante ? $"{Mathf.CeilToInt(valor)}*" : Mathf.CeilToInt(valor).ToString());
        nd.cor = critico ? Color.yellow : (perfurante ? new Color(.6f, .95f, 1f) : Color.white);
        nd.fim = Time.time + .65f;
    }

    void Update() { transform.position += Vector3.up * velY * Time.deltaTime; if (Time.time >= fim) Destroy(gameObject); }

    void OnGUI()
    {
        if (!Camera.main) return;
        Vector3 s = Camera.main.WorldToScreenPoint(transform.position);
        if (s.z < 0) return;
        var style = new GUIStyle(GUI.skin.label) { fontSize = texto.EndsWith("!") ? 20 : 15, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        style.normal.textColor = cor;
        GUI.Label(new Rect(s.x - 30, Screen.height - s.y - 15, 60, 30), texto, style);
    }
}

public class OndaChao : MonoBehaviour
{
    float fim;
    public static GameObject Criar(Vector3 pos, float raio, Color cor, float duracao = .25f, Transform seguir = null)
    {
        var g = Jogo.Forma(PrimitiveType.Cylinder, new Vector3(pos.x, .05f, pos.z), new Vector3(raio * 2f, .02f, raio * 2f), cor, null);
        Destroy(g.GetComponent<Collider>());
        if (seguir) g.transform.SetParent(seguir, true);
        g.AddComponent<OndaChao>().fim = Time.time + duracao;
        return g;
    }
    void Update() { if (Time.time >= fim) Destroy(gameObject); }
}