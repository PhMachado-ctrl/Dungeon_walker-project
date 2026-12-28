
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum TipoInimigo { Comum, Eletrico, PlantaEspinhos, Lobo, Slime, Ourico, Fantasma, Morcego }

public class Lago : MonoBehaviour
{
    public float raio = 3.2f;
    public bool Contem(Vector3 pos) { var v = pos - transform.position; v.y = 0; return v.magnitude <= raio; }
}

public class ArmadilhaChao : MonoBehaviour
{
    Jogo jogo; Jogador alvo; float proximoDano;
    public void Criar(Jogo j, Jogador a) { jogo = j; alvo = a; Destroy(GetComponent<Collider>()); }

    void Update()
    {
        if (!jogo || !jogo.Ativo || !alvo || Time.time < proximoDano) return;
        var v = alvo.transform.position - transform.position; v.y = 0;
        if (v.magnitude < 1.0f) { proximoDano = Time.time + 1.0f; alvo.Ferir(10f, false); }
    }
}

public class Jogo : MonoBehaviour
{
    enum Estado { Classe, Entidade, Mapa, MapaFloresta, MapaCripta, Carregando, Jogando, Cartas, SubstituirSlot, SubstituirItem, Loot, Fim }
    Estado estado = Estado.Classe;
    public const int N = 40; public const float T = 2f;
    public bool[,] chao;
    public int ObterMoedas() => moedas;
    public void ConsumirMoedas(int qtd) { moedas = Mathf.Max(0, moedas - qtd); PlayerPrefs.SetInt("moedas", moedas); }
    public List<Inimigo> inimigos = new List<Inimigo>();
    public List<Bau> baus = new List<Bau>();
    public List<Lago> lagos = new List<Lago>();
    public readonly List<BuracoChao> buracos = new List<BuracoChao>();
    readonly List<Vector3> posicoesArmadilhas = new List<Vector3>();
    Texture2D texMapa;
    const float TamMapa = 160f;
    Classe classe; Entidade entidade; public Jogador jogador; GameObject mundo; Camera cam;
    List<Carta> cartas; int camada, cenario, atoFloresta = 1, atoCripta = 1, moedas; string aviso = "";
    Arma armaLoot; Armadura armaduraLoot;
    readonly List<object> opcoesLoot = new List<object>();
    Carta cartaPendente; int camadaPendente;
    Item itemPendente;

    bool florestaAto1Concluido;
    bool criptaAto1Concluido;
    string textoLoading = "A carregar fase...";
    float progressoLoading;
    bool geracaoEmAndamento;

    static readonly string[] Cenarios = { "Floresta", "Cripta (mortos-vivos)", "Caverna" };
    static readonly Color[] Cores = {
        new Color(.2f, .45f, .2f), new Color(.3f, .28f, .4f),
        new Color(.45f, .33f, .22f), new Color(.14f, .32f, .16f)
    };
    static readonly Dictionary<Color, Material> cacheMateriais = new Dictionary<Color, Material>();

    bool EhFlorestaAto2 => cenario == 0 && atoFloresta == 2;
    bool EhCriptaAto2 => cenario == 1 && atoCripta == 2;
    int TotalCamadas => (EhFlorestaAto2 || EhCriptaAto2) ? 5 : 3;

    [RuntimeInitializeOnLoadMethod]
    static void Iniciar() => new GameObject("Jogo").AddComponent<Jogo>();

    void Start()
    {
        moedas = PlayerPrefs.GetInt("moedas", 0);
        florestaAto1Concluido = PlayerPrefs.GetInt("floresta_ato1_concluido", 0) == 1;
        criptaAto1Concluido = PlayerPrefs.GetInt("cripta_ato1_concluido", 0) == 1;
        cam = Camera.main;
        if (!cam) { cam = new GameObject("Camera").AddComponent<Camera>(); cam.tag = "MainCamera"; }
        cam.orthographic = true; cam.orthographicSize = 11;
        cam.transform.rotation = Quaternion.Euler(35, 45, 0);
        if (!FindFirstObjectByType<Light>())
        {
            var l = new GameObject("Sol").AddComponent<Light>();
            l.type = LightType.Directional; l.transform.rotation = Quaternion.Euler(50, -30, 0);
        }
    }

    static Material ObterMaterialSeguro(Color cor)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit")
            ?? Shader.Find("Standard")
            ?? Shader.Find("Sprites/Default")
            ?? Shader.Find("Unlit/Color");

        var mat = new Material(shader);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", cor);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", cor);
        return mat;
    }

    public static GameObject Forma(PrimitiveType t, Vector3 pos, Vector3 esc, Color cor, Transform pai)
    {
        var g = GameObject.CreatePrimitive(t);
        g.transform.SetParent(pai);
        g.transform.position = pos;
        g.transform.localScale = esc;

        if (!cacheMateriais.TryGetValue(cor, out var mat) || mat == null)
        {
            mat = ObterMaterialSeguro(cor);
            cacheMateriais[cor] = mat;
        }

        g.GetComponent<Renderer>().sharedMaterial = mat;
        return g;
    }

    public bool Livre(Vector3 p) { int x = Mathf.RoundToInt(p.x / T), z = Mathf.RoundToInt(p.z / T); return x >= 0 && z >= 0 && x < N && z < N && chao[x, z]; }
    public bool EstaNoLago(Vector3 p) { foreach (var l in lagos) if (l && l.Contem(p)) return true; return false; }

    public bool EstaSobreBuraco(Vector3 p)
    {
        foreach (var b in buracos)
        {
            if (!b) continue;
            Vector3 d = p - b.transform.position; d.y = 0f;
            if (d.magnitude <= b.raio) return true;
        }
        return false;
    }

    bool PosicaoLivreDeArmadilhas(Vector3 pos, float distMinima)
    {
        if (EstaSobreBuraco(pos)) return false;
        foreach (var p in posicoesArmadilhas)
        {
            Vector3 d = pos - p; d.y = 0f;
            if (d.magnitude < distMinima) return false;
        }
        return true;
    }

    Vector3 SortearPosicaoLivreNaSala(Vector2Int sala, float raio, float distMinima, float alturaY, int tentativas = 12)
    {
        for (int t = 0; t < tentativas; t++)
        {
            Vector3 cand = new Vector3(
                sala.x * T + Random.Range(-raio, raio),
                alturaY,
                sala.y * T + Random.Range(-raio, raio)
            );
            if (!Livre(cand)) continue;
            if (PosicaoLivreDeArmadilhas(cand, distMinima)) return cand;
        }
        return new Vector3(sala.x * T, alturaY, sala.y * T);
    }

    void GerarEspinhosNasParedes(List<Vector2Int> salas)
    {
        Vector2Int[] dirs = {
            new Vector2Int(1, 0),
            new Vector2Int(-1, 0),
            new Vector2Int(0, 1),
            new Vector2Int(0, -1)
        };

        int colocados = 0;
        int maxPorGeracao = Mathf.Clamp(salas.Count * 2, 4, 18);

        for (int i = 1; i < salas.Count && colocados < maxPorGeracao; i++)
        {
            Vector2Int centro = salas[i];
            for (int r = 1; r <= 5 && colocados < maxPorGeracao; r++)
            {
                for (int d = 0; d < dirs.Length && colocados < maxPorGeracao; d++)
                {
                    int px = centro.x + dirs[d].x * r;
                    int pz = centro.y + dirs[d].y * r;
                    if (px <= 0 || pz <= 0 || px >= N - 1 || pz >= N - 1) continue;
                    if (chao[px, pz]) continue;

                    int nx = px - dirs[d].x;
                    int nz = pz - dirs[d].y;
                    if (nx < 0 || nz < 0 || nx >= N || nz >= N || !chao[nx, nz]) continue;

                    if (Random.value > 0.35f) continue;

                    Vector3 dirParaDentro = new Vector3(-dirs[d].x, 0f, -dirs[d].y);
                    Vector3 posFaceParede = new Vector3(px * T, 0.25f, pz * T) - dirParaDentro * (T * 0.5f);

                    var go = new GameObject("EspinhosParede");
                    go.transform.SetParent(mundo.transform);
                    go.transform.position = posFaceParede;
                    go.AddComponent<EspinhosParedeProximidade>().Criar(this, jogador, dirParaDentro, 16f);
                    colocados++;
                }
            }
        }
    }

    public void SpawnarSlimeDividido(Vector3 pos, int estagio)
    {
        var g = Forma(PrimitiveType.Sphere, pos, Vector3.one * (.45f + estagio * .18f), new Color(.25f, .9f, .35f), mundo.transform);
        var ini = g.AddComponent<Inimigo>();
        ini.Criar(this, jogador, 14f + estagio * 8f, 5f + estagio * 2f, false, false, TipoInimigo.Slime);
        ini.estagioSlime = estagio;
        inimigos.Add(ini);
    }

    void IniciarGeracaoComLoading(string msg)
    {
        if (geracaoEmAndamento) return;
        StartCoroutine(GerarComLoading(msg));
    }

    IEnumerator GerarComLoading(string msg)
    {
        geracaoEmAndamento = true;
        estado = Estado.Carregando;
        textoLoading = msg;
        progressoLoading = .15f;
        if (jogador) jogador.enabled = false;
        yield return null;

        Gerar();
        progressoLoading = .65f;
        if (cam && jogador) cam.transform.position = jogador.transform.position - cam.transform.forward * 30;

        yield return new WaitForEndOfFrame();
        progressoLoading = .85f;
        yield return null;
        yield return new WaitForEndOfFrame();

        progressoLoading = 1f;
        if (jogador) jogador.enabled = true;
        estado = Estado.Jogando;
        geracaoEmAndamento = false;
    }

    void Gerar()
    {
        if (mundo) Destroy(mundo);
        mundo = new GameObject("Dungeon"); inimigos.Clear(); baus.Clear(); lagos.Clear(); buracos.Clear(); posicoesArmadilhas.Clear(); chao = new bool[N, N];
        var salas = new List<Vector2Int>();
        var atual = new Vector2Int(5, 5);
        for (int i = 0; i < 6 + camada; i++)
        {
            var c = i == 0 ? atual : new Vector2Int(Random.Range(5, N - 5), Random.Range(5, N - 5));
            while (atual.x != c.x) { Cavar(atual, 1); atual.x += c.x > atual.x ? 1 : -1; }
            while (atual.y != c.y) { Cavar(atual, 1); atual.y += c.y > atual.y ? 1 : -1; }
            Cavar(c, Random.Range(2, 5)); salas.Add(c);
        }
        Color corBase = Cores[EhFlorestaAto2 ? 3 : cenario];
        for (int x = 0; x < N; x++)
            for (int z = 0; z < N; z++)
            {
                var p = new Vector3(x * T, -.5f, z * T);
                if (chao[x, z]) Forma(PrimitiveType.Cube, p, new Vector3(T, 1, T), corBase * ((x + z) % 2 == 0 ? 1f : .9f), mundo.transform);
                else if (Vizinho(x, z)) Forma(PrimitiveType.Cube, p + Vector3.up, new Vector3(T, 2, T), corBase * .5f, mundo.transform);
            }
        jogador.Teleportar(new Vector3(salas[0].x * T, 1.15f, salas[0].y * T));

        if (EhFlorestaAto2)
        {
            for (int i = 1; i < salas.Count; i++)
            {
                if (Random.value < .55f)
                {
                    Vector3 posLago = new Vector3(salas[i].x * T + Random.Range(-2f, 2f), .04f, salas[i].y * T + Random.Range(-2f, 2f));
                    var gLago = Forma(PrimitiveType.Cylinder, posLago, new Vector3(6.4f, .02f, 6.4f), new Color(.15f, .55f, .88f, .65f), mundo.transform);
                    Destroy(gLago.GetComponent<Collider>());
                    var lago = gLago.AddComponent<Lago>(); lago.raio = 3.2f; lagos.Add(lago);
                }
                for (int a = 0; a < 2; a++)
                {
                    Vector3 posArm = SortearPosicaoLivreNaSala(salas[i], 3.5f, 3.0f, .08f);
                    Forma(PrimitiveType.Cube, posArm, new Vector3(1.1f, .15f, 1.1f), new Color(.35f, .2f, .15f), mundo.transform)
                        .AddComponent<ArmadilhaChao>().Criar(this, jogador);
                    posicoesArmadilhas.Add(posArm);
                }
            }
        }

        if (EhFlorestaAto2 || EhCriptaAto2 || cenario == 2)
        {
            Vector3[] eixosLamina = {
                Vector3.right,
                Vector3.forward,
                Vector3.up,
                new Vector3(1f, 0f, 1f),
                new Vector3(-1f, 0f, 1f)
            };

            for (int i = 1; i < salas.Count; i++)
            {
                if (Random.value < 0.45f)
                {
                    Vector3 pb = SortearPosicaoLivreNaSala(salas[i], 3.4f, 3.8f, 0.03f);
                    if (PosicaoLivreDeArmadilhas(pb, 3.2f))
                    {
                        var gb = Forma(PrimitiveType.Cylinder, pb, new Vector3(3.2f, 0.03f, 3.2f), new Color(0.03f, 0.03f, 0.05f), mundo.transform);
                        var bc = gb.AddComponent<BuracoChao>(); bc.Criar(this, jogador, 1.6f); buracos.Add(bc);
                        posicoesArmadilhas.Add(pb);
                    }
                }

                if (cenario == 2 && Random.value < 0.55f)
                {
                    Vector3 pBar = SortearPosicaoLivreNaSala(salas[i], 3.5f, 3.0f, 0.65f);
                    Forma(PrimitiveType.Cylinder, pBar, new Vector3(0.95f, 1.2f, 0.95f), new Color(0.75f, 0.22f, 0.12f), mundo.transform)
                        .AddComponent<BarrilExplosivo>().Criar(this);
                    posicoesArmadilhas.Add(pBar);
                }

                if (Random.value < 0.45f)
                {
                    Vector3 pc = SortearPosicaoLivreNaSala(salas[i], 3.5f, 3.6f, 0.08f);
                    if (PosicaoLivreDeArmadilhas(pc, 3.0f))
                    {
                        Forma(PrimitiveType.Cube, pc, new Vector3(1.4f, 0.2f, 1.4f), new Color(0.65f, 0.65f, 0.72f), mundo.transform)
                            .AddComponent<EspinhosChaoCiclicos>().Criar(this, jogador, 14f);
                        posicoesArmadilhas.Add(pc);
                    }
                }

                if (Random.value < 0.40f)
                {
                    Vector3 eixo = eixosLamina[Random.Range(0, eixosLamina.Length)];
                    float yBase = Mathf.Abs(eixo.y) > 0.5f ? 1.8f : 0.9f;
                    Vector3 pl = SortearPosicaoLivreNaSala(salas[i], 2.8f, 3.6f, yBase);
                    if (PosicaoLivreDeArmadilhas(pl, 3.0f))
                    {
                        float amp = Mathf.Abs(eixo.y) > 0.5f ? 1.15f : 2.8f;
                        Forma(PrimitiveType.Cube, pl, new Vector3(0.35f, 0.25f, 2.2f), new Color(0.88f, 0.9f, 0.95f), mundo.transform)
                            .AddComponent<LaminaVaivem>().Criar(this, jogador, pl, eixo, amp, Random.Range(2.1f, 3.1f), 18f);
                        posicoesArmadilhas.Add(pl);
                    }
                }
            }

            GerarEspinhosNasParedes(salas);
        }

        for (int i = 1; i < salas.Count; i++)
            for (int k = 0; k < 2 + camada / 2; k++)
            {
                var p = new Vector3(salas[i].x * T + Random.Range(-3f, 3f), 1.15f, salas[i].y * T + Random.Range(-3f, 3f));
                if (EhFlorestaAto2)
                {
                    float r = Random.value;
                    TipoInimigo tipo = r < .2f ? TipoInimigo.Eletrico
                                     : r < .38f ? TipoInimigo.PlantaEspinhos
                                     : r < .58f ? TipoInimigo.Lobo
                                     : r < .78f ? TipoInimigo.Slime : TipoInimigo.Ourico;
                    CriarInimigoAto2(p, tipo);
                }
                else if (cenario == 1)
                {
                    float r = Random.value;
                    if (EhCriptaAto2 && r < 0.09f)
                    {
                        var g = Forma(PrimitiveType.Capsule, p, new Vector3(1.1f, 1.25f, 1.1f), new Color(0.45f, 0.15f, 0.65f), mundo.transform);
                        var ini = g.AddComponent<Inimigo>();
                        ini.Criar(this, jogador, 85 + camada * 18, 12 + camada * 3, true, true, TipoInimigo.Comum);
                        ini.ehMortoVivoCripta = true;
                        inimigos.Add(ini);
                    }
                    else if (r < 0.55f)
                    {
                        var g = Forma(PrimitiveType.Sphere, p, Vector3.one * 0.95f, new Color(0.75f, 0.85f, 1f, 0.65f), mundo.transform);
                        var ini = g.AddComponent<Inimigo>();
                        ini.Criar(this, jogador, 34 + camada * 10, 9 + camada * 2, true, false, TipoInimigo.Fantasma);
                        ini.ignoraParedes = true;
                        inimigos.Add(ini);
                    }
                    else
                    {
                        bool ehAtirador = Random.value < .35f;
                        Color cor = ehAtirador ? new Color(.55f, .3f, .75f) : new Color(.8f, .85f, .7f);
                        var g = Forma(PrimitiveType.Capsule, p, ehAtirador ? new Vector3(.85f, 1f, .85f) : Vector3.one, cor, mundo.transform);
                        var ini = g.AddComponent<Inimigo>();
                        ini.Criar(this, jogador, ehAtirador ? 18 + camada * 8 : 25 + camada * 12, ehAtirador ? 5 + camada * 2 : 6 + camada * 3, true, ehAtirador);
                        inimigos.Add(ini);
                    }
                }
                else if (cenario == 2 && Random.value < 0.35f)
                {
                    var g = Forma(PrimitiveType.Sphere, p, new Vector3(0.75f, 0.55f, 0.75f), new Color(0.22f, 0.18f, 0.26f), mundo.transform);
                    var ini = g.AddComponent<Inimigo>();
                    ini.Criar(this, jogador, 22 + camada * 7, 7 + camada * 2, false, false, TipoInimigo.Morcego);
                    ini.velocidade = 8.4f;
                    ini.chanceDesvioProjetil = 0.45f;
                    inimigos.Add(ini);
                }
                else
                {
                    bool ehAtirador = Random.value < .35f;
                    Color cor = ehAtirador ? new Color(1f, .55f, .1f) : Color.red;
                    var g = Forma(PrimitiveType.Capsule, p, ehAtirador ? new Vector3(.85f, 1f, .85f) : Vector3.one, cor, mundo.transform);
                    var ini = g.AddComponent<Inimigo>();
                    ini.Criar(this, jogador, ehAtirador ? 18 + camada * 8 : 25 + camada * 12, ehAtirador ? 5 + camada * 2 : 6 + camada * 3, false, ehAtirador);
                    inimigos.Add(ini);
                }
            }

        for (int i = 1; i < salas.Count; i++)
        {
            float rollRar = Random.value;
            RaridadeBau rar = rollRar < .03f ? RaridadeBau.Epico
                           : rollRar < .10f ? RaridadeBau.Lendario
                           : rollRar < .38f ? RaridadeBau.Raro : RaridadeBau.Comum;
            Color corBau = rar == RaridadeBau.Lendario ? new Color(1f, .82f, .15f)
                         : rar == RaridadeBau.Epico ? new Color(.75f, .25f, .95f)
                         : rar == RaridadeBau.Raro ? new Color(.2f, .7f, .95f) : new Color(.65f, .45f, .25f);
            Vector3 posBau = SortearPosicaoLivreNaSala(salas[i], 3.2f, 2.8f, 0.3f, 20);
            var bau = Forma(PrimitiveType.Cube, posBau, new Vector3(.9f, .6f, .6f), corBau, mundo.transform).AddComponent<Bau>();
            bau.Criar(this, jogador, rar); baus.Add(bau);
        }

        if (camada == TotalCamadas)
        {
            var s = salas[salas.Count - 1];
            var g = Forma(PrimitiveType.Capsule, new Vector3(s.x * T, 2.1f, s.y * T), Vector3.one * 2, EhFlorestaAto2 ? new Color(.1f, .65f, .35f) : Color.magenta, mundo.transform);
            var chefe = g.AddComponent<Inimigo>();
            chefe.Criar(this, jogador, EhFlorestaAto2 ? 340 : (EhCriptaAto2 ? 360 : 250), EhFlorestaAto2 ? 22 : (EhCriptaAto2 ? 24 : 18), cenario == 1);
            chefe.chefe = true; inimigos.Add(chefe);
        }
        GerarMinimapa();
    }

    void CriarInimigoAto2(Vector3 p, TipoInimigo tipo)
    {
        Color cor = Color.red; Vector3 esc = Vector3.one; float vida = 28 + camada * 10, dano = 7 + camada * 2; PrimitiveType prim = PrimitiveType.Capsule;
        switch (tipo)
        {
            case TipoInimigo.Eletrico: cor = new Color(.2f, .85f, 1f); vida = 36 + camada * 10; break;
            case TipoInimigo.PlantaEspinhos: cor = new Color(.18f, .55f, .18f); esc = new Vector3(1.1f, 1.3f, 1.1f); vida = 32 + camada * 8; break;
            case TipoInimigo.Lobo: cor = new Color(.45f, .45f, .5f); esc = new Vector3(.8f, .75f, 1.3f); prim = PrimitiveType.Cube; vida = 24 + camada * 8; break;
            case TipoInimigo.Slime: cor = new Color(.25f, .9f, .35f); prim = PrimitiveType.Sphere; vida = 22 + camada * 6; break;
            case TipoInimigo.Ourico: cor = new Color(.6f, .45f, .25f); prim = PrimitiveType.Sphere; esc = Vector3.one * .9f; vida = 28 + camada * 8; break;
        }
        var g = Forma(prim, p, esc, cor, mundo.transform);
        var ini = g.AddComponent<Inimigo>();
        ini.Criar(this, jogador, vida, dano, false, false, tipo);
        if (tipo == TipoInimigo.Slime) ini.estagioSlime = 3;
        inimigos.Add(ini);
    }

    void GerarMinimapa()
    {
        if (!texMapa) texMapa = new Texture2D(N, N) { filterMode = FilterMode.Point };
        var corChao = new Color(.35f, .35f, .35f, .9f); var corVazio = new Color(.08f, .08f, .08f, .75f);
        for (int x = 0; x < N; x++) for (int z = 0; z < N; z++) texMapa.SetPixel(x, z, chao[x, z] ? corChao : corVazio);
        texMapa.Apply();
    }

    void DesenharMinimapa()
    {
        if (!texMapa || !jogador) return;
        float margem = 12f;
        var r = new Rect(margem, Screen.height - TamMapa - margem, TamMapa, TamMapa);
        GUI.DrawTexture(r, texMapa);
        float esc = TamMapa / (N * T);

        void Ponto(Vector3 pos, Color cor, float tam)
        {
            float px = r.x + pos.x * esc - tam * .5f;
            float py = r.y + TamMapa - pos.z * esc - tam * .5f;
            GUI.color = cor;
            GUI.DrawTexture(new Rect(px, py, tam, tam), Texture2D.whiteTexture);
        }

        for (int i = baus.Count - 1; i >= 0; i--) { if (!baus[i]) { baus.RemoveAt(i); continue; } Ponto(baus[i].transform.position, Color.yellow, 4f); }
        foreach (var ini in inimigos) { if (!ini) continue; Ponto(ini.transform.position, ini.chefe ? Color.magenta : (ini.atirador ? new Color(1f, .55f, .1f) : Color.red), ini.chefe ? 6f : 4f); }
        Ponto(jogador.transform.position, Color.white, 6f);
        GUI.color = Color.white;
    }

    void Cavar(Vector2Int c, int r) { for (int x = c.x - r; x <= c.x + r; x++) for (int z = c.y - r; z <= c.y + r; z++) if (x > 0 && z > 0 && x < N - 1 && z < N - 1) chao[x, z] = true; }
    bool Vizinho(int x, int z) { for (int i = -1; i <= 1; i++) for (int k = -1; k <= 1; k++) if (Livre(new Vector3((x + i) * T, 0, (z + k) * T))) return true; return false; }

    void Entrar(int c, int ato = 1)
    {
        if (c == 0 && ato == 2 && !florestaAto1Concluido) return;
        if (c == 1 && ato == 2 && !criptaAto1Concluido) return;
        cenario = c;
        atoFloresta = c == 0 ? ato : 1;
        atoCripta = c == 1 ? ato : 1;
        camada = 1;
        var g = Forma(PrimitiveType.Capsule, Vector3.zero, Vector3.one, Color.cyan, null);
        jogador = g.AddComponent<Jogador>(); jogador.Criar(this, classe, cam);
        if (entidade != null)
        {
            moedas -= entidade.custo; PlayerPrefs.SetInt("moedas", moedas); PlayerPrefs.Save();
            entidade.Aplicar(jogador);
            if (entidade.nome == "Estrela Encoraçada")
            {
                jogador.vidaMax *= .9f;
                jogador.vida = Mathf.Min(jogador.vida, jogador.vidaMax);
            }
        }
        IniciarGeracaoComLoading("A entrar na fase...");
    }

    public void AbrirLootArma(Arma a) { opcoesLoot.Clear(); armaLoot = a; armaduraLoot = null; estado = Estado.Loot; }
    public void AbrirLootArmadura(Armadura ar) { opcoesLoot.Clear(); armaduraLoot = ar; armaLoot = null; estado = Estado.Loot; }
    public void AbrirLootMultiplo(List<object> itens) { armaLoot = null; armaduraLoot = null; opcoesLoot.Clear(); opcoesLoot.AddRange(itens); estado = Estado.Loot; }

    void Encerrar(string msg) { aviso = msg; estado = Estado.Fim; PlayerPrefs.SetInt("moedas", moedas); PlayerPrefs.Save(); if (jogador) Destroy(jogador.gameObject); Destroy(mundo); }

    public void Matou(Inimigo i)
    {
        if (!inimigos.Remove(i)) return;
        Entidade.Somar("mortes");
        if (i.chefe) Entidade.Somar("bosses");
        Ganhar(i.chefe ? 15 : 1);
        Vector3 pos = i.transform.position; int estagio = i.estagioSlime; bool ehSlime = i.tipo == TipoInimigo.Slime;
        TipoDano ultimoDano = i.ultimoTipoDano;
        jogador.RegistrarAbateFanatico();
        Destroy(i.gameObject);

        if (ehSlime && estagio > 1)
        {
            int proximo = estagio - 1;
            for (int k = 0; k < proximo; k++)
                SpawnarSlimeDividido(pos + new Vector3((k - (proximo - 1) * .5f) * 1.4f, 0, Random.Range(-.6f, .6f)), proximo);
        }
        else if (jogador.EhClerigo && (ultimoDano == TipoDano.Deifico || ultimoDano == TipoDano.Eletrico) && Random.value < jogador.chanceEspiritoBenevolente)
        {
            var g = Forma(PrimitiveType.Sphere, pos, Vector3.one * .7f, new Color(1f, .95f, .5f), mundo.transform);
            g.AddComponent<EspiritoBenevolente>().Criar(this, jogador, 8f, 10f + jogador.pontos[4] * .7f);
        }
    }

    public void Ganhar(int v) => moedas += v * jogador.ouro;

    void Update()
    {
        if (estado != Estado.Jogando) return;
        if (jogador.vida <= 0) Encerrar("Morreste.");
        else if (inimigos.Count == 0)
        {
            if (camada == TotalCamadas)
            {
                if (cenario == 0 && atoFloresta == 1)
                {
                    florestaAto1Concluido = true;
                    PlayerPrefs.SetInt("floresta_ato1_concluido", 1);
                    PlayerPrefs.Save();
                }
                if (cenario == 1 && atoCripta == 1)
                {
                    criptaAto1Concluido = true;
                    PlayerPrefs.SetInt("cripta_ato1_concluido", 1);
                    PlayerPrefs.Save();
                }
                if (cenario == 1) Entidade.Somar("cripta");
                if (cenario == 2) Entidade.Somar("caverna");
                Ganhar((EhFlorestaAto2 || EhCriptaAto2) ? 25 : 10); Encerrar("Masmorra concluída!");
            }
            else { cartas = Carta.Sortear(classe.nome, entidade?.nome, jogador); estado = Estado.Cartas; }
        }
    }

    public bool Ativo => estado == Estado.Jogando;

    void OnGUI()
    {
        if (estado == Estado.Carregando)
        {
            Color prev = GUI.color;
            GUI.color = new Color(.05f, .05f, .08f, 1f);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = prev;

            float w = 360f, h = 90f, x = Screen.width * .5f - w * .5f, y = Screen.height * .5f - h * .5f;
            GUI.Box(new Rect(x, y, w, h), textoLoading);
            GUI.DrawTexture(new Rect(x + 20f, y + 48f, w - 40f, 18f), Texture2D.whiteTexture);
            GUI.color = new Color(.2f, .75f, 1f, 1f);
            GUI.DrawTexture(new Rect(x + 20f, y + 48f, (w - 40f) * Mathf.Clamp01(progressoLoading), 18f), Texture2D.whiteTexture);
            GUI.color = prev;
            return;
        }

        if (estado == Estado.Jogando)
        {
            var a = jogador.pontos;
            string ven = jogador.Envenenado ? $"  [ENVENENADO {jogador.TempoVenenoRestante:0.0}s]" : "";
            string lent = Time.time < jogador.lentidaoAte ? "  [LENTO]" : "";
            GUI.Box(new Rect(10, 10, 580, 118),
                $"{classe.nome} ({jogador.armaAtual.nome})  Camada {camada}/{TotalCamadas}  Inimigos {inimigos.Count}  Itens {jogador.itensEquipados.Count}/{Jogador.MAX_ITENS}\n" +
                $"Vida {Mathf.CeilToInt(jogador.vida)}/{Mathf.CeilToInt(jogador.vidaMax)}  Energia {Mathf.CeilToInt(jogador.energia)}/{Mathf.CeilToInt(jogador.energiaMax)}  Moedas {moedas}{ven}{lent}\n" +
                $"FOR {Nota.Letra(a[0])}  DES {Nota.Letra(a[1])}  CON {Nota.Letra(a[2])}  MEN {Nota.Letra(a[3])}  SAB {Nota.Letra(a[4])}\n" +
                $"{jogador.StatusSlots()}\n" +
                "WASD mover | Rato atacar | Espaço dash" + (jogador.tentaculo ? " | Q tentáculo" : "") + (jogador.veu ? " | E véu" : ""));
            DesenharMinimapa();
            return;
        }
        GUILayout.BeginArea(new Rect(Screen.width / 2 - 190, 40, 380, Screen.height - 80), GUI.skin.box);
        if (estado == Estado.Classe)
        {
            GUILayout.Label($"Escolhe a classe (moedas: {moedas})");
            foreach (var c in Classe.Todas)
            {
                bool tem = c.custo == 0 || PlayerPrefs.GetInt(c.nome, 0) == 1;
                if (GUILayout.Button(tem ? c.nome : $"{c.nome} - comprar por {c.custo}", GUILayout.Height(32)))
                {
                    if (tem) { classe = c; estado = Estado.Entidade; }
                    else if (moedas >= c.custo) { moedas -= c.custo; PlayerPrefs.SetInt(c.nome, 1); PlayerPrefs.SetInt("moedas", moedas); }
                }
            }
        }
        else if (estado == Estado.Entidade)
        {
            GUILayout.Label("Quem te vai acompanhar?");
            if (GUILayout.Button("Ninguém", GUILayout.Height(32))) { entidade = null; estado = Estado.Mapa; }
            foreach (var e in Entidade.Todas)
            {
                GUI.enabled = e.Liberada && moedas >= e.custo;
                var texto = e.Liberada ? e.nome + (e.custo > 0 ? $" ({e.custo} moedas)" : "") : $"{e.nome}\n{e.missao}: {e.Progresso}/{e.meta}";
                if (GUILayout.Button(texto, GUILayout.Height(48))) { entidade = e; estado = Estado.Mapa; }
                GUI.enabled = true;
            }
        }
        else if (estado == Estado.Mapa)
        {
            GUILayout.Label("Mapa-múndi: escolhe o cenário");
            for (int i = 0; i < Cenarios.Length; i++)
                if (GUILayout.Button(Cenarios[i], GUILayout.Height(50)))
                {
                    if (i == 0) estado = Estado.MapaFloresta;
                    else if (i == 1) estado = Estado.MapaCripta;
                    else Entrar(i, 1);
                }
            if (GUILayout.Button("Voltar")) estado = Estado.Entidade;
        }
        else if (estado == Estado.MapaFloresta)
        {
            GUILayout.Label("Floresta: escolhe o acto");
            if (GUILayout.Button("Acto 1 (3 níveis)", GUILayout.Height(50))) Entrar(0, 1);

            GUI.enabled = florestaAto1Concluido;
            string rotAto2 = florestaAto1Concluido
                ? "Acto 2 (5 níveis + Boss)"
                : "Acto 2 (Bloqueado - conclui o Acto 1)";
            if (GUILayout.Button(rotAto2, GUILayout.Height(50))) Entrar(0, 2);
            GUI.enabled = true;

            if (GUILayout.Button("Voltar", GUILayout.Height(36))) estado = Estado.Mapa;
        }
        else if (estado == Estado.MapaCripta)
        {
            GUILayout.Label("Cripta: escolhe o acto");
            if (GUILayout.Button("Acto 1 (3 níveis)", GUILayout.Height(50))) Entrar(1, 1);

            GUI.enabled = criptaAto1Concluido;
            string rotAto2 = criptaAto1Concluido
                ? "Acto 2 (5 níveis + Boss)"
                : "Acto 2 (Bloqueado - conclui o Acto 1)";
            if (GUILayout.Button(rotAto2, GUILayout.Height(50))) Entrar(1, 2);
            GUI.enabled = true;

            if (GUILayout.Button("Voltar", GUILayout.Height(36))) estado = Estado.Mapa;
        }
        else if (estado == Estado.Cartas)
        {
            GUILayout.Label("Escolhe uma carta");
            foreach (var c in cartas)
            {
                int nv = string.IsNullOrEmpty(c.chaveNivel) ? 0 : jogador.NivelCarta(c.chaveNivel);
                string origem = string.IsNullOrEmpty(c.classe) ? "[Geral]"
                              : (c.classe == classe.nome ? "[Classe]" : "[Entidade]");
                string rot = c.nivelMax > 1 ? $"{origem} {c.nome} [Nv.{nv}/{c.nivelMax}]" : $"{origem} {c.nome}";
                if (GUILayout.Button(rot, GUILayout.Height(56)))
                {
                    if (!string.IsNullOrEmpty(c.chaveNivel)) jogador.SubirNivelCarta(c.chaveNivel, c.nivelMax);
                    if (c.habilidade != null)
                    {
                        if (!jogador.AdicionarHabilidade(c.habilidade))
                        { cartaPendente = c; camadaPendente = camada + 1; estado = Estado.SubstituirSlot; return; }
                    }
                    else c.efeito?.Invoke(jogador);
                    camada++; IniciarGeracaoComLoading("A gerar próxima camada...");
                }
            }
        }
        else if (estado == Estado.SubstituirSlot)
        {
            GUILayout.Label($"Slots cheios! Substituir apaga o nível da antiga.\nNova: {cartaPendente.habilidade.nome}");
            for (int s = 0; s < 3; s++)
            {
                string atual = jogador.slots[s] != null ? jogador.slots[s].nome : "Vazio";
                if (GUILayout.Button($"Substituir [{s + 1}] {atual}", GUILayout.Height(46)))
                { jogador.SubstituirHabilidade(s, cartaPendente.habilidade); cartaPendente = null; camada = camadaPendente; IniciarGeracaoComLoading("A gerar próxima camada..."); }
            }
            if (GUILayout.Button("Descartar", GUILayout.Height(34))) { cartaPendente = null; camada = camadaPendente; IniciarGeracaoComLoading("A gerar próxima camada..."); }
        }
        else if (estado == Estado.SubstituirItem)
        {
            GUILayout.Label($"Inventário cheio ({Jogador.MAX_ITENS}/{Jogador.MAX_ITENS})! Escolhe um item para substituir (o nível dele voltará a 0).\nNovo: {itemPendente.nome}");
            for (int i = 0; i < jogador.itensEquipados.Count; i++)
            {
                var slot = jogador.itensEquipados[i];
                string rot = $"Substituir [{i + 1}] {slot.item.nome} (Nv.{slot.nivel}/{slot.item.nivelMax})";
                if (GUILayout.Button(rot, GUILayout.Height(46)))
                {
                    jogador.SubstituirItem(i, itemPendente);
                    itemPendente = null;
                    opcoesLoot.Clear();
                    estado = Estado.Jogando;
                }
            }
            if (GUILayout.Button("Descartar novo item (+5 moedas)", GUILayout.Height(36)))
            {
                itemPendente = null;
                opcoesLoot.Clear();
                Ganhar(5);
                estado = Estado.Jogando;
            }
        }
        else if (estado == Estado.Loot)
        {
            GUILayout.Label($"Inventário de itens: {jogador.itensEquipados.Count}/{Jogador.MAX_ITENS}");
            if (opcoesLoot.Count > 0)
            {
                foreach (var item in opcoesLoot)
                {
                    if (item is Item it)
                    {
                        int nvAtual = jogador.NivelItem(it.id);
                        bool jaTem = nvAtual > 0;
                        bool podeUp = jaTem && nvAtual < it.nivelMax;
                        bool podeNovo = !jaTem && jogador.itensEquipados.Count < Jogador.MAX_ITENS;

                        if (jaTem && !podeUp)
                        {
                            GUI.enabled = false;
                            GUILayout.Button($"[Item] {it.nome} (Nv. Máx {it.nivelMax})", GUILayout.Height(46));
                            GUI.enabled = true;
                        }
                        else
                        {
                            string rot = podeUp
                                ? $"[Upgrade Item] {it.nome} (Nv.{nvAtual} -> {nvAtual + 1})"
                                : (podeNovo
                                    ? $"[Item] {it.Descricao(1)}"
                                    : $"[Trocar Item] {it.nome} (Inventário cheio - zera o antigo)");

                            if (GUILayout.Button(rot, GUILayout.Height(46)))
                            {
                                if (podeUp || podeNovo)
                                {
                                    jogador.ColetarItem(it);
                                    opcoesLoot.Clear();
                                    estado = Estado.Jogando;
                                }
                                else
                                {
                                    itemPendente = it;
                                    estado = Estado.SubstituirItem;
                                    return;
                                }
                            }
                        }
                    }
                    else if (item is Arma a && GUILayout.Button($"[Arma] {a.nome} | Dano {a.dano}", GUILayout.Height(46))) { jogador.EquiparArma(a); opcoesLoot.Clear(); estado = Estado.Jogando; }
                    else if (item is Armadura ar && GUILayout.Button($"[Armadura] {ar.nome} | Vida +{ar.bonusVida}", GUILayout.Height(46))) { jogador.EquiparArmadura(ar); opcoesLoot.Clear(); estado = Estado.Jogando; }
                }
            }
            else if (armaLoot != null)
            {
                GUILayout.Label($"Encontraste: {armaLoot.nome} (Dano {armaLoot.dano})");
                if (GUILayout.Button("Equipar arma", GUILayout.Height(40))) { jogador.EquiparArma(armaLoot); estado = Estado.Jogando; }
            }
            else if (armaduraLoot != null)
            {
                GUILayout.Label($"Encontraste: {armaduraLoot.nome} (Vida +{armaduraLoot.bonusVida})");
                if (GUILayout.Button("Equipar armadura", GUILayout.Height(40))) { jogador.EquiparArmadura(armaduraLoot); estado = Estado.Jogando; }
            }
            if (GUILayout.Button("Descartar (+5 moedas)", GUILayout.Height(35))) { opcoesLoot.Clear(); Ganhar(5); estado = Estado.Jogando; }
        }
        else { GUILayout.Label(aviso); if (GUILayout.Button("Continuar", GUILayout.Height(40))) estado = Estado.Classe; }
        GUILayout.EndArea();
    }
}

public class Bau : MonoBehaviour
{
    public RaridadeBau raridade = RaridadeBau.Comum;
    Jogo jogo; Jogador alvo; Renderer rend; bool armado; float tempoExplosao, proximoPisca;
    const float Atraso = 1.3f, Raio = 3.5f;

    public void Criar(Jogo j, Jogador a, RaridadeBau rar = RaridadeBau.Comum)
    { jogo = j; alvo = a; raridade = rar; rend = GetComponent<Renderer>(); Destroy(GetComponent<Collider>()); }

    List<object> GerarLootPorRaridade()
    {
        var lista = new List<object>();
        var itensUsados = new HashSet<string>();

        void AdicionarItemUnico()
        {
            var pool = new List<Item>();
            foreach (var it in Item.Todos)
                if (!itensUsados.Contains(it.id)) pool.Add(it);
            if (pool.Count == 0) return;
            var escolhido = pool[Random.Range(0, pool.Count)];
            itensUsados.Add(escolhido.id);
            lista.Add(escolhido);
        }

        switch (raridade)
        {
            case RaridadeBau.Lendario:
                int qL = Random.Range(1, 3);
                for (int i = 0; i < qL; i++) AdicionarItemUnico();
                break;
            case RaridadeBau.Epico:
                bool temItem = Random.value < .5f;
                lista.Add(Arma.Sortear());
                lista.Add(Armadura.Sortear());
                if (temItem) AdicionarItemUnico();
                else lista.Add(Arma.Sortear());
                break;
            case RaridadeBau.Raro:
                int qR = Random.Range(1, 3);
                lista.Add(Random.value < .5f ? (object)Arma.Sortear() : Armadura.Sortear());
                if (qR == 2) AdicionarItemUnico();
                break;
            default:
                int qC = Random.Range(1, 3);
                for (int i = 0; i < qC; i++)
                {
                    if (Random.value < .6f) AdicionarItemUnico();
                    else lista.Add(Armadura.Sortear());
                }
                break;
        }
        return lista;
    }

    void Update()
    {
        if (!jogo.Ativo || !alvo) return;
        if (armado)
        {
            float restante = tempoExplosao - Time.time;
            if (restante <= 0)
            {
                OndaChao.Criar(transform.position, Raio, new Color(1f, .3f, 0f, .55f), .25f);
                if (Vector3.Distance(alvo.transform.position, transform.position) <= Raio)
                    alvo.Ferir(15, false);

                float danoInimigo = raridade == RaridadeBau.Lendario ? 45f
                                   : raridade == RaridadeBau.Epico ? 35f
                                   : raridade == RaridadeBau.Raro ? 25f : 18f;

                foreach (var ini in jogo.inimigos.ToArray())
                {
                    if (!ini) continue;
                    var distIni = ini.transform.position - transform.position; distIni.y = 0;
                    if (distIni.magnitude <= Raio)
                        ini.Ferir(danoInimigo, false, false, TipoDano.Fogo);
                }

                Destroy(gameObject);
                return;
            }
            if (Time.time >= proximoPisca) { rend.material.color = rend.material.color != Color.red ? Color.red : Color.yellow; proximoPisca = Time.time + Mathf.Clamp(restante * .15f, .05f, .18f); }
            return;
        }
        var v = alvo.transform.position - transform.position; v.y = 0;
        if (v.magnitude > 1.2f) return;
        if (Random.value < alvo.armadilha) { armado = true; tempoExplosao = Time.time + Atraso; OndaChao.Criar(transform.position, Raio, new Color(1f, 0f, 0f, .2f), Atraso); return; }

        jogo.AbrirLootMultiplo(GerarLootPorRaridade());
        Destroy(gameObject);
    }
}
