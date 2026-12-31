using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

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

public class PortaoSaida : MonoBehaviour
{
    Jogo jogo; Jogador alvo; float proximoAviso;
    public void Criar(Jogo j, Jogador a) { jogo = j; alvo = a; var col = GetComponent<Collider>(); if (col) Destroy(col); }
    void Update()
    {
        if (!jogo || !jogo.Ativo || !alvo || Time.time < proximoAviso) return;
        Vector3 d = alvo.transform.position - transform.position; d.y = 0f;
        if (d.magnitude <= 1.8f) { proximoAviso = Time.time + 0.6f; jogo.AbrirMenuPortao(); }
    }
}

public class Jogo : MonoBehaviour
{
    enum Estado { Classe, Entidade, Mapa, MapaFloresta, MapaCripta, Carregando, Jogando, Cartas, SubstituirSlot, SubstituirPassivaEntidade, SubstituirItem, Loot, Portao, AvisoAto, Fim }
    Estado estado = Estado.Classe;
    public const int N = 40; public const float T = 2f;
    public bool[,] chao;
    public int CenarioAtual => cenario;
    public int ObterMoedas() => moedas;
    public void ConsumirMoedas(int qtd) { moedas = Mathf.Max(0, moedas - qtd); PlayerPrefs.SetInt("moedas", moedas); }
    public List<Inimigo> inimigos = new List<Inimigo>();
    public List<Bau> baus = new List<Bau>();
    public List<Lago> lagos = new List<Lago>();
    public readonly List<BuracoChao> buracos = new List<BuracoChao>();
    readonly List<Vector3> posicoesArmadilhas = new List<Vector3>();
    Texture2D texMapa; const float TamMapa = 160f;
    Classe classe; Entidade entidade; public Jogador jogador; public GameObject mundo; Camera cam;
    List<Carta> cartas; int camada, cenario, atoFloresta = 1, atoCripta = 1, moedas; string aviso = "";
    Arma armaLoot; Armadura armaduraLoot;
    readonly List<object> opcoesLoot = new List<object>();
    Carta cartaPendente, cartaHover; int camadaPendente;
    Item itemPendente; object lootHover;

    bool florestaAto1Concluido, florestaAto2Concluido, florestaAto3Concluido, criptaAto1Concluido;
    bool aguardandoPortao; PortaoSaida portaoAtual;
    int proximoAtoFloresta = 2; string textoAvisoAto = "";
    string textoLoading = "A carregar fase..."; float progressoLoading; bool geracaoEmAndamento;

    static readonly string[] Cenarios = { "Floresta", "Cripta (mortos-vivos)", "Caverna" };
    static readonly Color[] Cores = {
        new Color(.2f, .45f, .2f), new Color(.3f, .28f, .4f),
        new Color(.45f, .33f, .22f), new Color(.14f, .32f, .16f)
    };
    static readonly Dictionary<Color, Material> cacheMateriais = new Dictionary<Color, Material>();

    bool EhFlorestaAto2 => cenario == 0 && atoFloresta >= 2;
    bool EhCriptaAto2 => cenario == 1 && atoCripta == 2;

    int TotalCamadas
    {
        get
        {
            if (cenario == 0)
            {
                if (atoFloresta == 2) return 5;
                if (atoFloresta == 3) return 7;
                if (atoFloresta == 4) return 10;
                return 3;
            }
            return EhCriptaAto2 ? 5 : 3;
        }
    }

    bool CamadaTemBoss()
    {
        if (cenario == 0)
        {
            if (atoFloresta == 3) return camada == 4 || camada == 7;
            if (atoFloresta == 4) return camada == 4 || camada == 7 || camada == 10;
        }
        return camada == TotalCamadas;
    }

    [RuntimeInitializeOnLoadMethod]
    static void Iniciar() => new GameObject("Jogo").AddComponent<Jogo>();

    void Start()
    {
        moedas = PlayerPrefs.GetInt("moedas", 0);
        florestaAto1Concluido = PlayerPrefs.GetInt("floresta_ato1_concluido", 0) == 1;
        florestaAto2Concluido = PlayerPrefs.GetInt("floresta_ato2_concluido", 0) == 1;
        florestaAto3Concluido = PlayerPrefs.GetInt("floresta_ato3_concluido", 0) == 1;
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
        Shader shader = null;

        if (GraphicsSettings.currentRenderPipeline != null)
        {
            shader = Shader.Find("Universal Render Pipeline/Lit")
                  ?? Shader.Find("Universal Render Pipeline/Simple Lit")
                  ?? Shader.Find("Universal Render Pipeline/Unlit");
        }
        else
        {
            shader = Shader.Find("Standard")
                  ?? Shader.Find("Unlit/Color");
        }

        if (shader == null)
            shader = Shader.Find("Sprites/Default") ?? Shader.Find("Hidden/InternalErrorShader");

        var mat = new Material(shader);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", cor);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", cor);
        return mat;
    }

    public static GameObject Forma(PrimitiveType t, Vector3 pos, Vector3 esc, Color cor, Transform pai)
    {
        var g = GameObject.CreatePrimitive(t);
        g.transform.SetParent(pai); g.transform.position = pos; g.transform.localScale = esc;
        if (!cacheMateriais.TryGetValue(cor, out var mat) || mat == null) { mat = ObterMaterialSeguro(cor); cacheMateriais[cor] = mat; }
        g.GetComponent<Renderer>().sharedMaterial = mat;
        return g;
    }

    void DesenharBarrasBosses()
    {
        float largura = 420f;
        float altura = 22f;
        float x = (Screen.width - largura) * 0.5f;
        float y = 14f;
        int indice = 0;

        foreach (var ini in inimigos)
        {
            if (!ini || !ini.chefe || ini.vida <= 0f) continue;

            float posY = y + indice * (altura + 10f);
            float pct = Mathf.Clamp01(ini.vida / Mathf.Max(1f, ini.vidaMax));

            // Fundo
            GUI.color = new Color(0.12f, 0.12f, 0.12f, 0.9f);
            GUI.DrawTexture(new Rect(x - 2f, posY - 2f, largura + 4f, altura + 4f), Texture2D.whiteTexture);

            // Preenchimento vermelho/roxo
            GUI.color = new Color(0.85f, 0.15f, 0.25f, 1f);
            GUI.DrawTexture(new Rect(x, posY, largura * pct, altura), Texture2D.whiteTexture);

            // Texto centralizado
            GUI.color = Color.white;
            var estilo = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            GUI.Label(new Rect(x, posY, largura, altura), $"BOSS  {Mathf.CeilToInt(ini.vida)} / {Mathf.CeilToInt(ini.vidaMax)}", estilo);

            indice++;
        }

        GUI.color = Color.white;
    }

    public bool Livre(Vector3 p) { int x = Mathf.RoundToInt(p.x / T), z = Mathf.RoundToInt(p.z / T); return x >= 0 && z >= 0 && x < N && z < N && chao[x, z]; }
    public bool EstaNoLago(Vector3 p) { foreach (var l in lagos) if (l && l.Contem(p)) return true; return false; }
    public bool EstaSobreBuraco(Vector3 p) { foreach (var b in buracos) { if (!b) continue; Vector3 d = p - b.transform.position; d.y = 0f; if (d.magnitude <= b.raio) return true; } return false; }

    bool PosicaoLivreDeArmadilhas(Vector3 pos, float distMinima)
    {
        if (EstaSobreBuraco(pos)) return false;
        foreach (var p in posicoesArmadilhas) { Vector3 d = pos - p; d.y = 0f; if (d.magnitude < distMinima) return false; }
        return true;
    }

    Vector3 SortearPosicaoLivreNaSala(Vector2Int sala, float raio, float distMinima, float alturaY, int tentativas = 12)
    {
        for (int t = 0; t < tentativas; t++)
        {
            Vector3 cand = new Vector3(sala.x * T + Random.Range(-raio, raio), alturaY, sala.y * T + Random.Range(-raio, raio));
            if (Livre(cand) && PosicaoLivreDeArmadilhas(cand, distMinima)) return cand;
        }
        return new Vector3(sala.x * T, alturaY, sala.y * T);
    }

    void SpawnarPortao()
    {
        if (portaoAtual) Destroy(portaoAtual.gameObject);
        Vector3 dir = jogador.transform.forward; dir.y = 0f;
        if (dir.sqrMagnitude < 0.01f) dir = Vector3.forward;
        dir.Normalize();
        Vector3 pos = jogador.transform.position + dir * 3f;
        if (!Livre(pos)) pos = jogador.transform.position - dir * 3f;
        if (!Livre(pos)) pos = jogador.transform.position + Vector3.right * 3f;
        var g = Forma(PrimitiveType.Cube, new Vector3(pos.x, 1.4f, pos.z), new Vector3(2.2f, 2.8f, 0.45f), new Color(0.25f, 0.85f, 1f), mundo.transform);
        portaoAtual = g.AddComponent<PortaoSaida>();
        portaoAtual.Criar(this, jogador);
        aguardandoPortao = true;
    }

    public void AbrirMenuPortao() { if (estado == Estado.Jogando) estado = Estado.Portao; DesenharMinimapa();
        DesenharBarrasBosses();
        return;
    }

    void VoltarMenuPersonagem()
    {
        PlayerPrefs.SetInt("moedas", moedas); PlayerPrefs.Save();
        if (jogador) Destroy(jogador.gameObject);
        if (mundo) Destroy(mundo);
        aguardandoPortao = false; estado = Estado.Classe;
    }

    public void SpawnarSlimeDividido(Vector3 pos, int estagio)
    {
        var g = Forma(PrimitiveType.Sphere, pos, Vector3.one * (.45f + estagio * .18f), new Color(.25f, .9f, .35f), mundo.transform);
        var ini = g.AddComponent<Inimigo>(); ini.Criar(this, jogador, 14f + estagio * 8f, 5f + estagio * 2f, false, false, TipoInimigo.Slime);
        ini.estagioSlime = estagio; inimigos.Add(ini);
    }

    public void SpawnarBossAbstrato(Vector3 pos)
    {
        if (!Livre(pos)) pos = jogador.transform.position + Vector3.right * 2f;
        var g = Forma(PrimitiveType.Capsule, new Vector3(pos.x, 2.1f, pos.z), Vector3.one * 2f, Color.magenta, mundo.transform);
        var chefe = g.AddComponent<Inimigo>(); chefe.Criar(this, jogador, 220 + camada * 30, 16 + camada * 2, cenario == 1);
        chefe.chefe = true; inimigos.Add(chefe);
    }

    void IniciarGeracaoComLoading(string msg) { if (!geracaoEmAndamento) StartCoroutine(GerarComLoading(msg)); }

    IEnumerator GerarComLoading(string msg)
    {
        geracaoEmAndamento = true; estado = Estado.Carregando; textoLoading = msg; progressoLoading = .15f;
        if (jogador) jogador.enabled = false;
        yield return null;
        Gerar(); progressoLoading = .65f;
        if (cam && jogador) cam.transform.position = jogador.transform.position - cam.transform.forward * 30;
        yield return new WaitForEndOfFrame(); progressoLoading = 1f;
        if (jogador) jogador.enabled = true;
        estado = Estado.Jogando; geracaoEmAndamento = false;
    }

    void Gerar()
    {
        aguardandoPortao = false;
        if (mundo) Destroy(mundo);
        mundo = new GameObject("Dungeon"); inimigos.Clear(); baus.Clear(); lagos.Clear(); buracos.Clear(); posicoesArmadilhas.Clear(); chao = new bool[N, N];
        var salas = new List<Vector2Int>(); var atual = new Vector2Int(5, 5);
        for (int i = 0; i < 6 + camada; i++)
        {
            var c = i == 0 ? atual : new Vector2Int(Random.Range(5, N - 5), Random.Range(5, N - 5));
            while (atual.x != c.x) { Cavar(atual, 1); atual.x += c.x > atual.x ? 1 : -1; }
            while (atual.y != c.y) { Cavar(atual, 1); atual.y += c.y > atual.y ? 1 : -1; }
            Cavar(c, Random.Range(2, 5)); salas.Add(c);
        }
        Color corBase = Cores[EhFlorestaAto2 ? 3 : cenario];
        for (int x = 0; x < N; x++) for (int z = 0; z < N; z++)
        {
            var p = new Vector3(x * T, -.5f, z * T);
            if (chao[x, z]) Forma(PrimitiveType.Cube, p, new Vector3(T, 1, T), corBase * ((x + z) % 2 == 0 ? 1f : .9f), mundo.transform);
            else if (Vizinho(x, z)) Forma(PrimitiveType.Cube, p + Vector3.up, new Vector3(T, 2, T), corBase * .5f, mundo.transform);
        }
        jogador.Teleportar(new Vector3(salas[0].x * T, 1.15f, salas[0].y * T));

        // 1. Lagos (na Floresta e na Caverna)
        if (cenario == 0 || cenario == 2)
        {
            for (int i = 1; i < salas.Count; i++)
            {
                if (Random.value < 0.35f)
                {
                    Vector3 pLago = new Vector3(salas[i].x * T, 0.03f, salas[i].y * T);
                    var gLago = Forma(PrimitiveType.Cylinder, pLago, new Vector3(6.4f, 0.05f, 6.4f), new Color(0.15f, 0.45f, 0.85f, 0.75f), mundo.transform);
                    var colL = gLago.GetComponent<Collider>(); if (colL) Destroy(colL);
                    var lago = gLago.AddComponent<Lago>();
                    lago.raio = 3.2f;
                    lagos.Add(lago);
                }
            }
        }

        // 2. Armadilhas no chão e Buracos (em todas as salas a partir da 1)
        for (int i = 1; i < salas.Count; i++)
        {
            // Armadilha de espinhos
            if (Random.value < 0.55f)
            {
                Vector3 pArm = SortearPosicaoLivreNaSala(salas[i], 3.0f, 2.5f, 0.08f, 15);
                var gArm = Forma(PrimitiveType.Cylinder, pArm, new Vector3(1.6f, 0.1f, 1.6f), new Color(0.75f, 0.15f, 0.15f), mundo.transform);
                gArm.AddComponent<ArmadilhaChao>().Criar(this, jogador);
                posicoesArmadilhas.Add(pArm);
            }

            // Buraco no chão
            if (Random.value < 0.40f)
            {
                Vector3 pBur = SortearPosicaoLivreNaSala(salas[i], 3.0f, 3.0f, 0.04f, 15);
                var gBur = Forma(PrimitiveType.Cylinder, pBur, new Vector3(3.2f, 0.06f, 3.2f), new Color(0.05f, 0.05f, 0.05f), mundo.transform);
                var bur = gBur.AddComponent<BuracoChao>();
                bur.Criar(this, jogador, 1.6f);
                buracos.Add(bur);
                posicoesArmadilhas.Add(pBur);
            }
        }

        // 3. Inimigos variados (incluindo Slimes, Lobos, Ouriços, Plantas, Fantasmas, Morcegos e Cripta)
        for (int i = 1; i < salas.Count; i++)
        {
            for (int k = 0; k < 2 + camada / 2; k++)
            {
                var p = SortearPosicaoLivreNaSala(salas[i], 3.0f, 2.0f, 1.15f, 12);
                float roll = Random.value;

                if (cenario == 0) // Floresta
                {
                    if (roll < 0.22f)
                    {
                        SpawnarSlimeDividido(new Vector3(p.x, 0.7f, p.z), 3);
                        continue;
                    }
                    else if (roll < 0.40f)
                    {
                        var g = Forma(PrimitiveType.Cube, new Vector3(p.x, 0.7f, p.z), new Vector3(0.7f, 0.6f, 1.3f), new Color(0.45f, 0.45f, 0.5f), mundo.transform);
                        var ini = g.AddComponent<Inimigo>();
                        ini.Criar(this, jogador, 22 + camada * 10, 7 + camada * 2, false, false, TipoInimigo.Lobo);
                        inimigos.Add(ini);
                        continue;
                    }
                    else if (roll < 0.55f)
                    {
                        var g = Forma(PrimitiveType.Cylinder, new Vector3(p.x, 0.9f, p.z), new Vector3(0.9f, 0.9f, 0.9f), new Color(0.15f, 0.65f, 0.2f), mundo.transform);
                        var ini = g.AddComponent<Inimigo>();
                        ini.Criar(this, jogador, 20 + camada * 9, 6 + camada * 2, false, false, TipoInimigo.PlantaEspinhos);
                        inimigos.Add(ini);
                        continue;
                    }
                    else if (roll < 0.68f)
                    {
                        var g = Forma(PrimitiveType.Sphere, new Vector3(p.x, 0.6f, p.z), new Vector3(0.9f, 0.6f, 0.9f), new Color(0.55f, 0.35f, 0.15f), mundo.transform);
                        var ini = g.AddComponent<Inimigo>();
                        ini.Criar(this, jogador, 24 + camada * 10, 6 + camada * 2, false, false, TipoInimigo.Ourico);
                        inimigos.Add(ini);
                        continue;
                    }
                }
                else if (cenario == 1) // Cripta (mortos-vivos)
                {
                    if (roll < 0.25f)
                    {
                        var g = Forma(PrimitiveType.Capsule, p, new Vector3(0.9f, 1.0f, 0.9f), new Color(0.75f, 0.85f, 1f, 0.6f), mundo.transform);
                        var ini = g.AddComponent<Inimigo>();
                        ini.Criar(this, jogador, 20 + camada * 9, 6 + camada * 2, true, false, TipoInimigo.Fantasma);
                        ini.ignoraParedes = true;
                        inimigos.Add(ini);
                        continue;
                    }
                    else if (roll < 0.45f)
                    {
                        var g = Forma(PrimitiveType.Capsule, p, new Vector3(0.95f, 1.05f, 0.95f), new Color(0.45f, 0.1f, 0.55f), mundo.transform);
                        var ini = g.AddComponent<Inimigo>();
                        ini.Criar(this, jogador, 28 + camada * 12, 8 + camada * 2, true, false, TipoInimigo.Comum);
                        ini.ehMortoVivoCripta = true;
                        inimigos.Add(ini);
                        continue;
                    }
                    else if (roll < 0.60f)
                    {
                        var g = Forma(PrimitiveType.Capsule, p, new Vector3(0.9f, 1.0f, 0.9f), new Color(0.55f, 0.05f, 0.1f), mundo.transform);
                        var ini = g.AddComponent<Inimigo>();
                        ini.Criar(this, jogador, 26 + camada * 10, 7 + camada * 2, true, false, TipoInimigo.Comum);
                        ini.vampiro = true;
                        inimigos.Add(ini);
                        continue;
                    }
                }
                else if (cenario == 2) // Caverna
                {
                    if (roll < 0.30f)
                    {
                        var g = Forma(PrimitiveType.Cube, new Vector3(p.x, 1.6f, p.z), new Vector3(1.1f, 0.35f, 0.6f), new Color(0.25f, 0.2f, 0.3f), mundo.transform);
                        var ini = g.AddComponent<Inimigo>();
                        ini.Criar(this, jogador, 16 + camada * 8, 5 + camada * 2, false, false, TipoInimigo.Morcego);
                        ini.chanceDesvioProjetil = 0.35f;
                        inimigos.Add(ini);
                        continue;
                    }
                    else if (roll < 0.50f)
                    {
                        SpawnarSlimeDividido(new Vector3(p.x, 0.7f, p.z), 3);
                        continue;
                    }
                }

                // Inimigo comum ou atirador (fallback)
                bool ehAtirador = Random.value < .35f;
                var gComum = Forma(PrimitiveType.Capsule, p, ehAtirador ? new Vector3(.85f, 1f, .85f) : Vector3.one, ehAtirador ? new Color(1f, .55f, .1f) : Color.red, mundo.transform);
                var iniComum = gComum.AddComponent<Inimigo>();
                iniComum.Criar(this, jogador, ehAtirador ? 18 + camada * 8 : 25 + camada * 12, ehAtirador ? 5 + camada * 2 : 6 + camada * 3, cenario == 1, ehAtirador);
                inimigos.Add(iniComum);
            }
        }

        for (int i = 1; i < salas.Count; i++)
        {
            float rollRar = Random.value;
            RaridadeBau rar = rollRar < .03f ? RaridadeBau.Epico : rollRar < .10f ? RaridadeBau.Lendario : rollRar < .38f ? RaridadeBau.Raro : RaridadeBau.Comum;
            Color corBau = rar == RaridadeBau.Lendario ? new Color(1f, .82f, .15f) : rar == RaridadeBau.Epico ? new Color(.75f, .25f, .95f) : rar == RaridadeBau.Raro ? new Color(.2f, .7f, .95f) : new Color(.65f, .45f, .25f);
            var bau = Forma(PrimitiveType.Cube, SortearPosicaoLivreNaSala(salas[i], 3.2f, 2.8f, 0.3f, 20), new Vector3(.9f, .6f, .6f), corBau, mundo.transform).AddComponent<Bau>();
            bau.Criar(this, jogador, rar); baus.Add(bau);
        }

        if (CamadaTemBoss())
        {
            var s = salas[salas.Count - 1];
            var g = Forma(PrimitiveType.Capsule, new Vector3(s.x * T, 2.1f, s.y * T), Vector3.one * 2, EhFlorestaAto2 ? new Color(.1f, .65f, .35f) : Color.magenta, mundo.transform);
            var chefe = g.AddComponent<Inimigo>(); chefe.Criar(this, jogador, EhFlorestaAto2 ? 340 : 250, EhFlorestaAto2 ? 22 : 18, cenario == 1);
            chefe.chefe = true; inimigos.Add(chefe);
        }
        GerarMinimapa();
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
        float margem = 12f; var r = new Rect(margem, Screen.height - TamMapa - margem, TamMapa, TamMapa);
        GUI.DrawTexture(r, texMapa); float esc = TamMapa / (N * T);
        void Ponto(Vector3 pos, Color cor, float tam)
        {
            GUI.color = cor;
            GUI.DrawTexture(new Rect(r.x + pos.x * esc - tam * .5f, r.y + TamMapa - pos.z * esc - tam * .5f, tam, tam), Texture2D.whiteTexture);
        }
        foreach (var b in baus) if (b) Ponto(b.transform.position, Color.yellow, 4f);
        foreach (var ini in inimigos) if (ini) Ponto(ini.transform.position, ini.chefe ? Color.magenta : Color.red, ini.chefe ? 6f : 4f);
        if (portaoAtual) Ponto(portaoAtual.transform.position, Color.cyan, 6f);
        Ponto(jogador.transform.position, Color.white, 6f);
        GUI.color = Color.white;
    }

    void Cavar(Vector2Int c, int r) { for (int x = c.x - r; x <= c.x + r; x++) for (int z = c.y - r; z <= c.y + r; z++) if (x > 0 && z > 0 && x < N - 1 && z < N - 1) chao[x, z] = true; }
    bool Vizinho(int x, int z) { for (int i = -1; i <= 1; i++) for (int k = -1; k <= 1; k++) if (Livre(new Vector3((x + i) * T, 0, (z + k) * T))) return true; return false; }

    void Entrar(int c, int ato = 1)
    {
        if (c == 0)
        {
            if (ato == 2 && !florestaAto1Concluido) return;
            if (ato == 3 && !florestaAto2Concluido) return;
            if (ato == 4 && !florestaAto3Concluido) return;
        }
        if (c == 1 && ato == 2 && !criptaAto1Concluido) return;

        if (jogador) Destroy(jogador.gameObject);

        cenario = c; atoFloresta = c == 0 ? ato : 1; atoCripta = c == 1 ? ato : 1; camada = 1;
        var g = Forma(PrimitiveType.Capsule, Vector3.zero, Vector3.one, Color.cyan, null);
        jogador = g.AddComponent<Jogador>(); jogador.Criar(this, classe, cam);
        if (entidade != null) { moedas -= entidade.custo; PlayerPrefs.SetInt("moedas", moedas); PlayerPrefs.Save(); entidade.Aplicar(jogador); }
        IniciarGeracaoComLoading("A entrar na fase...");
    }

    public void AbrirLootMultiplo(List<object> itens) { armaLoot = null; armaduraLoot = null; opcoesLoot.Clear(); opcoesLoot.AddRange(itens); estado = Estado.Loot; }
    void Encerrar(string msg) { aviso = msg; estado = Estado.Fim; PlayerPrefs.SetInt("moedas", moedas); PlayerPrefs.Save(); if (jogador) Destroy(jogador.gameObject); Destroy(mundo); }

    public void Matou(Inimigo i)
    {
        if (!inimigos.Remove(i)) return;
        Entidade.Somar("mortes"); if (i.chefe) Entidade.Somar("bosses"); Ganhar(i.chefe ? 15 : 1);

        // Drop de poção de cura: 20% em inimigos comuns, 100% em bosses
        float chancePocao = i.chefe ? 1.0f : 0.20f;
        if (Random.value < chancePocao)
            jogador.GanharPocaoCura(1);

        Vector3 pos = i.transform.position; int estagio = i.estagioSlime; bool ehSlime = i.tipo == TipoInimigo.Slime;
        if (jogador.armaAtual != null && jogador.armaAtual.curaAoMatarSeDesA > 0f && Nota.Nivel(jogador.pontos[1]) >= 5) jogador.Curar(jogador.armaAtual.curaAoMatarSeDesA);
        if (jogador.armaAtual != null && jogador.armaAtual.nome == "Lâmina cortante Crepúsculo" && Nota.Nivel(jogador.pontos[4]) >= 5)
            OndaChao.Criar(pos, 2.6f, new Color(0.45f, 0.1f, 0.55f, 0.55f), 2f).AddComponent<PocaVenenosaCrepusculo>().Criar(this, 2f);
        jogador.RegistrarAbateFanatico(); Destroy(i.gameObject);
        if (ehSlime && estagio > 1)
            for (int k = 0; k < estagio - 1; k++) SpawnarSlimeDividido(pos + new Vector3(k * 1.2f, 0, 0), estagio - 1);
    }

    public void Ganhar(int v) => moedas += v * jogador.ouro;
    public bool Ativo => estado == Estado.Jogando;

    void Update()
    {
        if (estado == Estado.Portao && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) { estado = Estado.Jogando; return; }
        if (estado != Estado.Jogando) return;
        if (jogador.vida <= 0) { Encerrar("Morreste."); return; }
        if (inimigos.Count == 0 && !aguardandoPortao)
        {
            if (camada == TotalCamadas)
            {
                if (cenario == 0 && atoFloresta == 1) { florestaAto1Concluido = true; PlayerPrefs.SetInt("floresta_ato1_concluido", 1); PlayerPrefs.Save(); proximoAtoFloresta = 2; textoAvisoAto = "Ato 1 concluído! Avançando para o Ato 2."; estado = Estado.AvisoAto; return; }
                if (cenario == 0 && atoFloresta == 2) { florestaAto2Concluido = true; PlayerPrefs.SetInt("floresta_ato2_concluido", 1); PlayerPrefs.Save(); proximoAtoFloresta = 3; textoAvisoAto = "Ato 2 concluído! Avançando para o Ato 3 (7 níveis + 2 Bosses)."; estado = Estado.AvisoAto; return; }
                if (cenario == 0 && atoFloresta == 3) { florestaAto3Concluido = true; PlayerPrefs.SetInt("floresta_ato3_concluido", 1); PlayerPrefs.Save(); proximoAtoFloresta = 4; textoAvisoAto = "Ato 3 concluído! Avançando para o Ato 4 (10 níveis + 3 Bosses)."; estado = Estado.AvisoAto; return; }
                if (cenario == 1 && atoCripta == 1) { criptaAto1Concluido = true; PlayerPrefs.SetInt("cripta_ato1_concluido", 1); PlayerPrefs.Save(); }
                if (cenario == 1) Entidade.Somar("cripta"); if (cenario == 2) Entidade.Somar("caverna");
                Ganhar((EhFlorestaAto2 || EhCriptaAto2) ? 25 : 10); Encerrar("Masmorra concluída!");
            }
            else { cartas = Carta.Sortear(classe.nome, entidade?.nome, jogador); estado = Estado.Cartas; }
        }
    }

    string LimparBonusEntidade(string texto)
    {
        if (string.IsNullOrEmpty(texto)) return "";
        string[] cortadores = { "Estrela", "Abstrato", "Trapaceiro", "Der'lux", "estrela", "abstrato" };
        foreach (var palavra in cortadores)
        {
            int idx = texto.IndexOf(palavra);
            if (idx > 0) { int ini = texto.LastIndexOfAny(new[] { ';', '.', ',' }, idx); if (ini > 0) texto = texto.Substring(0, ini); }
        }
        return texto.Trim();
    }

    string NomeCurtoCarta(Carta c) { int p = c.nome.IndexOf('('); return p > 0 ? c.nome.Substring(0, p).Trim() : c.nome; }

    string DescricaoCompletaCarta(Carta c)
    {
        string tipo = c.habilidade != null ? $"Habilidade | Custo: {c.habilidade.custoEnergia} | Recarga: {c.habilidade.recarga}s" : "Passiva / Atributo";
        string esc = c.nivelMax > 1 ? $"\nNível máx.: {c.nivelMax}" : "";
        return $"{NomeCurtoCarta(c)}\n\n{tipo}{esc}\n\n{LimparBonusEntidade(c.nome)}";
    }

    void OnGUI()
    {
        if (estado == Estado.Carregando) { GUI.Box(new Rect(Screen.width * .5f - 180, Screen.height * .5f - 45, 360, 90), textoLoading); return; }
        if (estado == Estado.Jogando)
        {
            var a = jogador.pontos;
            string statusPocao = jogador.RecargaPocaoRestante > 0f
                ? $"Poções [F]: {jogador.pocoesCura}/{jogador.maxPocoesCura} ({jogador.RecargaPocaoRestante:0.0}s)"
                : $"Poções [F]: {jogador.pocoesCura}/{jogador.maxPocoesCura}";

            GUI.Box(new Rect(10, 10, 650, 118),
                $"{classe.nome} ({jogador.armaAtual.nome})  Camada {camada}/{TotalCamadas}  Inimigos {inimigos.Count}  Itens {jogador.itensEquipados.Count}/{Jogador.MAX_ITENS}  Passivas Ent.: {jogador.passivasEntidade.Count}/{Jogador.MAX_PASSIVAS_ENTIDADE}\n" +
                $"Vida {Mathf.CeilToInt(jogador.vida)}/{Mathf.CeilToInt(jogador.vidaMax)}  Energia {Mathf.CeilToInt(jogador.energia)}/{Mathf.CeilToInt(jogador.energiaMax)}  Moedas {moedas}  {statusPocao}\n" +
                $"FOR {Nota.Letra(a[0])}  DES {Nota.Letra(a[1])}  CON {Nota.Letra(a[2])}  MEN {Nota.Letra(a[3])}  SAB {Nota.Letra(a[4])}\n{jogador.StatusSlots()}");
            DesenharMinimapa(); return;
        }

        GUILayout.BeginArea(new Rect(Screen.width / 2 - 190, 40, 380, Screen.height - 80), GUI.skin.box);
        if (estado == Estado.Classe)
        {
            GUILayout.Label($"Escolhe a classe (moedas: {moedas})");
            foreach (var c in Classe.Todas)
            {
                bool tem = c.custo == 0 || PlayerPrefs.GetInt(c.nome, 0) == 1;
                if (GUILayout.Button(tem ? c.nome : $"{c.nome} - {c.custo}", GUILayout.Height(32)))
                { if (tem) { classe = c; estado = Estado.Entidade; } else if (moedas >= c.custo) { moedas -= c.custo; PlayerPrefs.SetInt(c.nome, 1); PlayerPrefs.SetInt("moedas", moedas); } }
            }
        }
        else if (estado == Estado.Entidade)
        {
            GUILayout.Label("Quem te vai acompanhar?");
            if (GUILayout.Button("Ninguém", GUILayout.Height(32))) { entidade = null; estado = Estado.Mapa; }
            foreach (var e in Entidade.Todas)
            {
                GUI.enabled = e.Liberada && moedas >= e.custo;
                if (GUILayout.Button(e.Liberada ? e.nome + (e.custo > 0 ? $" ({e.custo})" : "") : $"{e.nome}\n{e.missao}: {e.Progresso}/{e.meta}", GUILayout.Height(48))) { entidade = e; estado = Estado.Mapa; }
                GUI.enabled = true;
            }
            if (GUILayout.Button("Voltar", GUILayout.Height(36))) estado = Estado.Classe;
        }
        else if (estado == Estado.Mapa)
        {
            GUILayout.Label("Mapa-múndi");
            for (int i = 0; i < Cenarios.Length; i++)
                if (GUILayout.Button(Cenarios[i], GUILayout.Height(50))) { if (i == 0) estado = Estado.MapaFloresta; else if (i == 1) estado = Estado.MapaCripta; else Entrar(i, 1); }
            if (GUILayout.Button("Voltar")) estado = Estado.Entidade;
        }
        else if (estado == Estado.MapaFloresta)
        {
            GUILayout.Label("Floresta: escolhe o acto");
            if (GUILayout.Button("Acto 1 (3 níveis)", GUILayout.Height(46))) Entrar(0, 1);
            GUI.enabled = florestaAto1Concluido; if (GUILayout.Button(florestaAto1Concluido ? "Acto 2 (5 níveis + Boss)" : "Acto 2 (Bloqueado)", GUILayout.Height(46))) Entrar(0, 2);
            GUI.enabled = florestaAto2Concluido; if (GUILayout.Button(florestaAto2Concluido ? "Acto 3 (7 níveis + 2 Bosses)" : "Acto 3 (Bloqueado)", GUILayout.Height(46))) Entrar(0, 3);
            GUI.enabled = florestaAto3Concluido; if (GUILayout.Button(florestaAto3Concluido ? "Acto 4 (10 níveis + 3 Bosses)" : "Acto 4 (Bloqueado)", GUILayout.Height(46))) Entrar(0, 4);
            GUI.enabled = true;
            if (GUILayout.Button("Voltar", GUILayout.Height(36))) estado = Estado.Mapa;
        }
        else if (estado == Estado.MapaCripta)
        {
            GUILayout.Label("Cripta: escolhe o acto");
            if (GUILayout.Button("Acto 1 (3 níveis)", GUILayout.Height(50))) Entrar(1, 1);
            GUI.enabled = criptaAto1Concluido; if (GUILayout.Button(criptaAto1Concluido ? "Acto 2 (5 níveis + Boss)" : "Acto 2 (Bloqueado)", GUILayout.Height(50))) Entrar(1, 2);
            GUI.enabled = true;
            if (GUILayout.Button("Voltar", GUILayout.Height(36))) estado = Estado.Mapa;
        }
        else if (estado == Estado.Cartas)
        {
            cartaHover = null;
            GUILayout.Label("Escolhe uma carta");
            foreach (var c in cartas)
            {
                int nv = string.IsNullOrEmpty(c.chaveNivel) ? 0 : jogador.NivelCarta(c.chaveNivel);
                string rot = c.nivelMax > 1 ? $"{NomeCurtoCarta(c)} [Nv.{nv}/{c.nivelMax}]" : NomeCurtoCarta(c);
                Rect rBtn = GUILayoutUtility.GetRect(new GUIContent(rot), GUI.skin.button, GUILayout.Height(46));
                if (rBtn.Contains(Event.current.mousePosition)) cartaHover = c;
                if (GUI.Button(rBtn, rot))
                {
                    if (!string.IsNullOrEmpty(c.chaveNivel)) jogador.SubirNivelCarta(c.chaveNivel, c.nivelMax);
                    if (c.habilidade != null) { if (!jogador.AdicionarHabilidade(c.habilidade)) { cartaPendente = c; camadaPendente = camada + 1; estado = Estado.SubstituirSlot; return; } }
                    else if (entidade != null && c.classe == entidade.nome) { if (!jogador.AdicionarPassivaEntidade(c)) { cartaPendente = c; camadaPendente = camada + 1; estado = Estado.SubstituirPassivaEntidade; return; } }
                    else c.efeito?.Invoke(jogador);
                    SpawnarPortao(); estado = Estado.Jogando;
                }
            }
        }
        else if (estado == Estado.SubstituirSlot)
        {
            GUILayout.Label($"Slots cheios! Nova: {cartaPendente.habilidade.nome}");
            for (int s = 0; s < 3; s++)
                if (GUILayout.Button($"Substituir [{s + 1}] {(jogador.slots[s] != null ? jogador.slots[s].nome : "Vazio")}", GUILayout.Height(46)))
                { jogador.SubstituirHabilidade(s, cartaPendente.habilidade); cartaPendente = null; SpawnarPortao(); estado = Estado.Jogando; }
            if (GUILayout.Button("Descartar", GUILayout.Height(34))) { cartaPendente = null; SpawnarPortao(); estado = Estado.Jogando; }
        }
        else if (estado == Estado.SubstituirPassivaEntidade)
        {
            GUILayout.Label($"Passivas de entidade cheias ({Jogador.MAX_PASSIVAS_ENTIDADE}/{Jogador.MAX_PASSIVAS_ENTIDADE})!\nNova: {NomeCurtoCarta(cartaPendente)}");
            for (int p = 0; p < jogador.passivasEntidade.Count; p++)
                if (GUILayout.Button($"Substituir [{p + 1}] {NomeCurtoCarta(jogador.passivasEntidade[p])}", GUILayout.Height(46)))
                { jogador.SubstituirPassivaEntidade(p, cartaPendente); cartaPendente = null; SpawnarPortao(); estado = Estado.Jogando; }
            if (GUILayout.Button("Descartar", GUILayout.Height(34))) { cartaPendente = null; SpawnarPortao(); estado = Estado.Jogando; }
        }
        else if (estado == Estado.SubstituirItem)
        {
            GUILayout.Label($"Inventário cheio ({Jogador.MAX_ITENS}/{Jogador.MAX_ITENS})! Novo: {itemPendente.nome}");
            for (int i = 0; i < jogador.itensEquipados.Count; i++)
                if (GUILayout.Button($"Substituir [{i + 1}] {jogador.itensEquipados[i].item.nome}", GUILayout.Height(46)))
                { jogador.SubstituirItem(i, itemPendente); itemPendente = null; opcoesLoot.Clear(); estado = Estado.Jogando; }
            if (GUILayout.Button("Descartar (+5 moedas)", GUILayout.Height(36))) { itemPendente = null; opcoesLoot.Clear(); Ganhar(5); estado = Estado.Jogando; }
        }
        else if (estado == Estado.Loot)
        {
            lootHover = null;
            GUILayout.Label($"Itens: {jogador.itensEquipados.Count}/{Jogador.MAX_ITENS}");
            foreach (var item in opcoesLoot)
            {
                if (item is Item it)
                {
                    int nvAtual = jogador.NivelItem(it.id);
                    bool podeUp = nvAtual > 0 && nvAtual < it.nivelMax;
                    bool podeNovo = nvAtual == 0 && jogador.itensEquipados.Count < Jogador.MAX_ITENS;
                    string rot = podeUp ? $"[Upgrade] {it.nome} (Nv.{nvAtual}->{nvAtual + 1})" : (podeNovo ? $"[Item] {it.nome}" : $"[Trocar] {it.nome}");
                    if (GUILayout.Button(rot, GUILayout.Height(44)))
                    { if (podeUp || podeNovo) { jogador.ColetarItem(it); opcoesLoot.Clear(); estado = Estado.Jogando; } else { itemPendente = it; estado = Estado.SubstituirItem; return; } }
                }
                else if (item is Arma a)
                {
                    Rect rA = GUILayoutUtility.GetRect(new GUIContent($"[Arma] {a.nome}"), GUI.skin.button, GUILayout.Height(44));
                    if (rA.Contains(Event.current.mousePosition)) lootHover = a;
                    if (GUI.Button(rA, $"[Arma] {a.nome}")) { jogador.EquiparArma(a); opcoesLoot.Clear(); estado = Estado.Jogando; }
                }
                else if (item is Armadura ar)
                {
                    Rect rAr = GUILayoutUtility.GetRect(new GUIContent($"[Armadura] {ar.nome}"), GUI.skin.button, GUILayout.Height(44));
                    if (rAr.Contains(Event.current.mousePosition)) lootHover = ar;
                    if (GUI.Button(rAr, $"[Armadura] {ar.nome}")) { jogador.EquiparArmadura(ar); opcoesLoot.Clear(); estado = Estado.Jogando; }
                }
            }
            if (GUILayout.Button("Descartar (+5 moedas)", GUILayout.Height(35))) { opcoesLoot.Clear(); Ganhar(5); estado = Estado.Jogando; }
        }
        else if (estado == Estado.Portao)
        {
            GUILayout.Label("Portão da próxima camada");
            if (GUILayout.Button("Continuar (próxima camada)", GUILayout.Height(46))) { aguardandoPortao = false; camada++; IniciarGeracaoComLoading("A gerar próxima camada..."); }
            if (GUILayout.Button("Menu (seleção de personagem)", GUILayout.Height(46))) VoltarMenuPersonagem();
            GUILayout.Label("Pressione ESC para cancelar e explorar.");
        }
        else if (estado == Estado.AvisoAto)
        {
            GUILayout.Label(textoAvisoAto);
            if (GUILayout.Button($"Ir para o Ato {proximoAtoFloresta}", GUILayout.Height(46))) Entrar(0, proximoAtoFloresta);
        }
        else { GUILayout.Label(aviso); if (GUILayout.Button("Continuar", GUILayout.Height(40))) estado = Estado.Classe; }
        GUILayout.EndArea();

        if (estado == Estado.Cartas && cartaHover != null)
            GUI.Box(new Rect(Screen.width / 2 + 205, 40, 270, 220), DescricaoCompletaCarta(cartaHover));

        if (estado == Estado.Loot && lootHover != null)
        {
            string comp = "";
            if (lootHover is Arma nA)
                comp = $"COMPARAÇÃO DE ARMA\n\n[EQUIPADA]\n{jogador.armaAtual.nome}\nDano: {jogador.armaAtual.dano} | Alc: {jogador.armaAtual.alcance:0.0} | Vel: {jogador.armaAtual.cadencia:0.00}s\n\n[NOVA]\n{nA.nome}\nDano: {nA.dano} | Alc: {nA.alcance:0.0} | Vel: {nA.cadencia:0.00}s";
            else if (lootHover is Armadura nAr)
                comp = $"COMPARAÇÃO DE ARMADURA\n\n[EQUIPADA]\n{(jogador.armaduraAtual != null ? jogador.armaduraAtual.nome : "Nenhuma")}\nVida: +{(jogador.armaduraAtual != null ? jogador.armaduraAtual.bonusVida : 0)} | Red.: {(jogador.armaduraAtual != null ? jogador.armaduraAtual.reducaoDano * 100f : 0):0}%\n\n[NOVA]\n{nAr.nome}\nVida: +{nAr.bonusVida} | Red.: {nAr.reducaoDano * 100f:0}%";
            if (!string.IsNullOrEmpty(comp)) GUI.Box(new Rect(Screen.width / 2 + 205, 40, 280, 240), comp);
        }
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
        var lista = new List<object>(); var itensUsados = new HashSet<string>();
        void AdicionarItemUnico()
        {
            var pool = new List<Item>();
            foreach (var it in Item.Todos) if (!itensUsados.Contains(it.id)) pool.Add(it);
            if (pool.Count == 0) return;
            var escolhido = pool[Random.Range(0, pool.Count)];
            itensUsados.Add(escolhido.id); lista.Add(escolhido);
        }
        switch (raridade)
        {
            case RaridadeBau.Lendario: for (int i = 0; i < Random.Range(1, 3); i++) AdicionarItemUnico(); break;
            case RaridadeBau.Epico: lista.Add(Arma.Sortear(jogo.CenarioAtual)); lista.Add(Armadura.Sortear()); if (Random.value < .5f) AdicionarItemUnico(); else lista.Add(Arma.Sortear(jogo.CenarioAtual)); break;
            case RaridadeBau.Raro: lista.Add(Random.value < .5f ? (object)Arma.Sortear(jogo.CenarioAtual) : Armadura.Sortear()); if (Random.Range(1, 3) == 2) AdicionarItemUnico(); break;
            default: for (int i = 0; i < Random.Range(1, 3); i++) { if (Random.value < .6f) AdicionarItemUnico(); else lista.Add(Armadura.Sortear()); } break;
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
                if (Vector3.Distance(alvo.transform.position, transform.position) <= Raio) alvo.Ferir(15, false);
                float danoIni = raridade == RaridadeBau.Lendario ? 45f : raridade == RaridadeBau.Epico ? 35f : raridade == RaridadeBau.Raro ? 25f : 18f;
                foreach (var ini in jogo.inimigos.ToArray())
                    if (ini && Vector3.Distance(ini.transform.position, transform.position) <= Raio) ini.Ferir(danoIni, false, false, TipoDano.Fogo);
                Destroy(gameObject); return;
            }
            if (Time.time >= proximoPisca) { rend.material.color = rend.material.color != Color.red ? Color.red : Color.yellow; proximoPisca = Time.time + Mathf.Clamp(restante * .15f, .05f, .18f); }
            return;
        }
        var v = alvo.transform.position - transform.position; v.y = 0;
        if (v.magnitude > 1.2f) return;
        if (Random.value < alvo.armadilha) { armado = true; tempoExplosao = Time.time + Atraso; OndaChao.Criar(transform.position, Raio, new Color(1f, 0f, 0f, .2f), Atraso); return; }
        jogo.AbrirLootMultiplo(GerarLootPorRaridade()); Destroy(gameObject);
    }
}

public class BuracoChao : MonoBehaviour
{
    Jogo jogo;
    Jogador alvo;
    public float raio = 1.6f;
    float proximoDano;

    public void Criar(Jogo j, Jogador a, float r = 1.6f)
    {
        jogo = j;
        alvo = a;
        raio = r;
        var col = GetComponent<Collider>();
        if (col) Destroy(col);
    }

    void Update()
    {
        if (!jogo || !jogo.Ativo || !alvo || Time.time < proximoDano) return;
        Vector3 d = alvo.transform.position - transform.position;
        d.y = 0f;
        if (d.magnitude <= raio)
        {
            proximoDano = Time.time + 0.8f;
            alvo.Ferir(15f, false);
        }
    }
}