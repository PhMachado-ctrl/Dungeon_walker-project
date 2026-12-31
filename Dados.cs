using System;
using System.Collections.Generic;
using UnityEngine;

public class Classe
{
    public string nome;
    public int custo;
    public int[] atributos; // FOR, DES, CON, MEN, SAB
    public Arma armaInicial;

    public Classe(string n, int cu, int[] attr, Arma arma)
    {
        nome = n;
        custo = cu;
        atributos = attr;
        armaInicial = arma;
    }

    static Arma ArmaPorNome(string nomeArma)
    {
        foreach (var a in Arma.Todas)
            if (a.nome == nomeArma) return a;
        return Arma.Todas[0];
    }

    public static readonly Classe[] Todas = {
<<<<<<< HEAD
        new Classe("Guerreiro",   0,   "BBCEE", "Alabarda",      "CCFFF", 12, 3.5f, .62f),
        new Classe("Ladino",      0,   "FBFCC", "Duas adagas",   "FSFFF", 6,  2f,   .20f, false, .25f),
        new Classe("Mago",        200,   "FCFAB", "Cajado",        "FFFAC", 9,  12f,  .50f, true),
        new Classe("Clérigo",     100,  "BFDFB", "Clava",         "BFFFC", 11, 2.5f, .52f),
        new Classe("Bruto",       100,  "AFBFD", "Machado",       "AFFFF", 16, 2.8f, .78f),
        new Classe("Caçador",     200,  "FBDFC", "Besta",         "FAFFF", 14, 14f,  .75f, true),
        new Classe("Shaman",      200,  "CDFFA", "Machado de mão","CDFFB", 10, 2.3f, .44f),
        new Classe("Missionário", 350, "DAFBA", "Arma deífica",  "FBFFB", 9,  12f,  .44f, true, .05f, true),
        new Classe("Pistoleiro",  350, "FAEBD", "2 revólveres",  "FAFFF", 7,  11f,  .18f, true),
=======
        new Classe("Guerreiro",   0,  new[] { 4, 2, 4, 1, 1 }, ArmaPorNome("Espada curta")),
        new Classe("Ladino",      0,  new[] { 1, 5, 2, 1, 1 }, ArmaPorNome("Duas adagas")),
        new Classe("Mago",        0,  new[] { 1, 2, 2, 5, 2 }, ArmaPorNome("Varinha de aprendiz")),
        new Classe("Clérigo",     0,  new[] { 2, 1, 3, 2, 4 }, ArmaPorNome("Cajado do peregrino")),
        new Classe("Bruto",       15, new[] { 5, 1, 5, 1, 1 }, ArmaPorNome("Porrete")),
        new Classe("Caçador",     15, new[] { 2, 4, 2, 1, 2 }, ArmaPorNome("Arco curto")),
        new Classe("Shaman",      20, new[] { 2, 2, 3, 2, 4 }, ArmaPorNome("Machadinha")),
        new Classe("Missionário", 20, new[] { 2, 1, 3, 2, 4 }, ArmaPorNome("Cajado do peregrino")),
        new Classe("Pistoleiro",  25, new[] { 1, 5, 2, 2, 1 }, ArmaPorNome("Revólver")),
>>>>>>> 0c7dc2d (Porcoes de cura)
    };
}

public class Carta
{
    public string nome, classe, chaveNivel;
    public Action<Jogador> efeito;
    public int nivelMax;
    public Habilidade habilidade;

    public Carta(string n, Action<Jogador> ef, string cl = null, string ch = null, int max = 1, Habilidade hab = null)
    {
        nome = n; efeito = ef; classe = cl; chaveNivel = ch; nivelMax = max; habilidade = hab;
    }

    public static readonly Carta[] Todas = {
        // Gerais (Atributos - Nv.1 a 10)
        new Carta("+1 Força", j => j.GanharAtributo(0, 1), null, "AttrFor", 10),
        new Carta("+1 Destreza", j => j.GanharAtributo(1, 1), null, "AttrDes", 10),
        new Carta("+1 Constituição (+25 vida)", j => j.GanharAtributo(2, 1), null, "AttrCon", 10),
        new Carta("+1 Mente", j => j.GanharAtributo(3, 1), null, "AttrMen", 10),
        new Carta("+1 Sabedoria", j => j.GanharAtributo(4, 1), null, "AttrSab", 10),

        // Guerreiro
        new Carta("Espadas afiadas (+5 dano/nv)", j => j.bonusDanoEspada += 5f, "Guerreiro", "EspadasAfiadas", 5),
        new Carta("Lâmina veloz (+velocidade corpo a corpo)", j => j.bonusVelocidadeCorpo += 5f, "Guerreiro", "LaminaVeloz", 3),
        new Carta("Emenda giratória (+25% giro extra/nv)", j => j.chanceGiroExtra += .25f, "Guerreiro", "EmendaGiratoria", 3),
        new Carta("Maestria com alabarda (+20% crítico/nv)", j => j.bonusCritAlabarda += .20f, "Guerreiro", "MaestriaAlabarda", 3),
        new Carta("Fintar (perfurante crítico)", null, "Guerreiro", "Fintar", 3,
            new Habilidade("Fintar", 6f, (j, g) => j.FintarAtaque(), 14f)),
        new Carta("Pose de batalha (+defesa e crítico)", null, "Guerreiro", "PoseBatalha", 5,
            new Habilidade("Pose de Batalha", 8f, (j, g) => j.AtivarPoseBatalha(), 14f)),
        new Carta("Explosão belicosa (40 + B FOR perfurante e cortante)", null, "Guerreiro", "ExplosaoBelicosa", 1,
            new Habilidade("Explosão Belicosa", 7f, (j, g) => j.UsarExplosaoBelicosa(), 50f)),

        // Ladino
        new Carta("Esquiva (+5% +2%/nv chance de desviar)", j => { }, "Ladino", "Esquiva", 10),
        new Carta("Arremessar adagas (3 + nv adagas)", null, "Ladino", "ArremessarAdagas", 4,
            new Habilidade("Arremessar Adagas", 5f, (j, g) => j.ArremessarAdagas(), 14f)),
        new Carta("Adagas peçonhentas (+5% veneno/nv)", j => j.chanceVenenoExtra += .05f, "Ladino", "AdagasPeconhentas", 5),
        new Carta("Caçador de feridas (+20% dano em sangrando/veneno)", j => j.bonusDanoFerida += .20f, "Ladino", "CacadorFeridas", 3),
        new Carta("Lâminas tóxicas", null, "Ladino", "VenenoLaminas", 3,
            new Habilidade("Veneno Lâminas", 10f, (j, g) => j.AtivarVenenoArmas(5f), 15f)),
        new Carta("Bomba de fumaça", null, "Ladino", "BombaFumaca", 3,
            new Habilidade("Bomba de Fumaça", 11f, (j, g) => j.LancarBombaFumaca(4f), 18f)),

        // Mago
        new Carta("Projéteis extras (+1 projétil/nv)", j => j.projeteisExtras++, "Mago", "ProjeteisExtras", 4),
        new Carta("Imbuir gelo", null, "Mago", "ImbuirGelo", 3,
            new Habilidade("Imbuir Gelo", 10f, (j, g) => j.AtivarImbuirGelo(), 16f)),
        new Carta("Bola de fogo", null, "Mago", "BolaDeFogo", 3,
            new Habilidade("Bola de Fogo", 6f, (j, g) => j.LancarBolaDeFogo(), 18f)),
        new Carta("Foco ígneo", null, "Mago", "FocoIgneo", 3,
            new Habilidade("Foco Ígneo", 8f, (j, g) => j.CriarFocoIgneo(), 20f)),
        new Carta("Disparo estelar", null, "Mago", "DisparoEstelar", 3,
            new Habilidade("Disparo Estelar", 7f, (j, g) => j.LancarDisparoEstelar(), 22f)),
        new Carta("Onda de choque", null, "Mago", "OndaChoque", 3,
            new Habilidade("Onda de Choque", 6f, (j, g) => j.LancarOndaChoque(), 16f)),

        // Clérigo
        new Carta("Fé curativa (+dano mágico por cura)", j => j.ganhoMagiaPorCura = true, "Clérigo", "FeCurativa", 3),
        new Carta("Golpe elétrico (+35% raio no crítico)", j => j.chanceRaioCritico += .35f, "Clérigo", "GolpeEletrico", 3),
        new Carta("Prece ampliada (+2% cura/nv)", j => j.bonusCuraPct += .02f, "Clérigo", "PreceAmpliada", 3),
        new Carta("Domínio das tumbas (+dano necrótico)", j => j.bonusNecroticoArma += 2f, "Clérigo", "DominioTumbas", 3),
        new Carta("Fogaréu sagrado", null, "Clérigo", "FogareuSagrado", 3,
            new Habilidade("Fogaréu Sagrado", 8f, (j, g) => j.FogareuSagrado(), 20f)),

        // Bruto
        new Carta("Fanático (+1% vida máx e cura ao matar)", j => j.fanaticoNv++, "Bruto", "Fanatico", 5),
        new Carta("Berserk (mais dano com pouca vida)", j => j.berserk = true, "Bruto", "Berserk", 3),
        new Carta("Fúria (+35% dano, +20% recebido)", null, "Bruto", "Furia", 1,
            new Habilidade("Fúria", 12f, (j, g) => j.AtivarFuria(6f), 16f)),
        new Carta("Furioso (dano ao apanhar)", null, "Bruto", "Furioso", 3,
            new Habilidade("Furioso", 10f, (j, g) => j.AtivarFurioso(5f), 16f)),
        new Carta("Fúria ardente (ataques de fogo + crítico)", null, "Bruto", "FuriaArdente", 3,
            new Habilidade("Fúria Ardente", 12f, (j, g) => j.AtivarFuriaArdente(5f), 20f)),

        // Caçador
        new Carta("Armadilha de prego (10+5/nv perfurante + sangramento)", null, "Caçador", "ArmadilhaPrego", 3,
            new Habilidade("Armadilha de Prego", 7f, (j, g) => j.ColocarArmadilhaPrego(), 15f)),
        new Carta("Arame farpado surpresa (8-12 perfurante, sangramento, paralisia)", null, "Caçador", "ArameFarpado", 3,
            new Habilidade("Arame Farpado", 9f, (j, g) => j.ColocarArameFarpado(), 18f)),

        // Shaman
        new Carta("Magia do vento", null, "Shaman", "MagiaDoVento", 3,
            new Habilidade("Magia do Vento", 7f, (j, g) => j.MagiaDoVento(), 18f)),
        new Carta("Raízes (fogo sempre crítico)", null, "Shaman", "Raizes", 3,
            new Habilidade("Raízes", 9f, (j, g) => j.InvocarRaizes(5f), 18f)),
        new Carta("Árvore da vida (maçãs de cura)", null, "Shaman", "ArvoreVida", 3,
            new Habilidade("Árvore da Vida", 14f, (j, g) => j.AtivarArvoreVida(7f), 22f)),
        new Carta("Espírito da águia (+vel e dano vento)", null, "Shaman", "EspiritoAguia", 3,
            new Habilidade("Espírito da Águia", 11f, (j, g) => j.AtivarEspiritoAguia(6f), 18f)),
        new Carta("Pomba da vida (10s: cura 1%-10% ao levar dano, 50 energia)", null, "Shaman", "PombaDaVida", 3,
            new Habilidade("Pomba da Vida", 15f, (j, g) => j.AtivarPombaDaVida(), 50f)),
        new Carta("Lobos espirituais (30 vida, 5-10 + C SAB, atrai foco, 40 energia)", null, "Shaman", "LobosEspirituais", 3,
            new Habilidade("Lobos Espirituais", 14f, (j, g) => j.InvocarLoboEspiritual(), 40f)),

        // Missionário
        new Carta("Consagração (+dano deífico)", j => j.bonusDeificoArma += 2f, "Missionário", "Consagracao", 3),
        new Carta("Lança deífica (vai e volta)", null, "Missionário", "LancaDeifica", 3,
            new Habilidade("Lança Deífica", 7f, (j, g) => j.LancarLancaDeifica(), 18f)),

        // Pistoleiro
        new Carta("Tiro fulmegante (Nv.1-5: 14 + DES perfurante, 50% +6%/nv sangramento no crítico)", null, "Pistoleiro", "TiroFulmegante", 5,
            new Habilidade("Tiro Fulmegante", 5f, (j, g) => j.AtirarTiroFulmegante(false), 14f)),
        new Carta("Tiro fulmegante faminto (+10% sangramento, +1.25% duração, cura = dano ao matar)", null, "Estrela Encoraçada", "TiroFulmeganteFaminto", 1,
            new Habilidade("Tiro Fulmegante Faminto", 5f, (j, g) => j.AtirarTiroFulmegante(true), 14f)),
        new Carta("Dança de balas (Nv.1-5: 5-10 tiros ricocheteantes, +2 dano e +0.25s/nv)", null, "Pistoleiro", "DancaBalas", 5,
            new Habilidade("Dança de Balas", 8f, (j, g) => j.AtivarDancaDeBalas(), 18f)),
        new Carta("Tiro explosivo (Nv.1-5: 20+6 fogo, 30% atordoar; Abstrato Nv.5: atrai +10% área +1.25s)", null, "Pistoleiro", "TiroExplosivo", 5,
            new Habilidade("Tiro Explosivo", 7f, (j, g) => j.AtirarTiroExplosivo(), 18f)),
        new Carta("Atirador focado (Nv.1-5: 0.50s+0.10s/nv, -4%-2%/nv CD, +10%+3%/nv crit)", null, "Pistoleiro", "AtiradorFocado", 5,
            new Habilidade("Atirador Focado", 9f, (j, g) => j.AtivarAtiradorFocado(), 15f)),

        // Estrela Encoraçada
        new Carta("Tentáculo: +8 ataque", j => j.tentaculoDano += 8f, "Estrela Encoraçada", "TentaculoAtk", 5),
        new Carta("Tentáculo: +1.5 alcance", j => j.tentaculoAlcance += 1.5f, "Estrela Encoraçada", "TentaculoAlc", 5),
        new Carta("Tentáculo: +6 cura", j => j.tentaculoCura += 6f, "Estrela Encoraçada", "TentaculoCura", 5),
        new Carta("Véu rubro (slot Nv.1-5: +duração e sangramento)", null, "Estrela Encoraçada", "VeuRubro", 5,
            new Habilidade("Véu Rubro", 10f, (j, g) => j.AtivarVeuRubro(), 18f)),
        new Carta("Fome de carne (+12% roubo de vida)", j => j.rouboVida += .12f, "Estrela Encoraçada"),
        new Carta("Pacto (+40% dano, -5 CON, -25 vida máx.)", j => { j.multDano *= 1.4f; j.pontos[2] = Mathf.Max(0, j.pontos[2] - 5); j.vidaMax = Mathf.Max(20f, j.vidaMax - 25f); }, "Estrela Encoraçada"),

        // O Trapaceiro
        new Carta("Disparo de Fortuna (gasta moedas)", null, "O Trapaceiro", "DisparoFortuna", 10,
            new Habilidade("Disparo de Fortuna", 6f, (j, g) => j.UsarDisparoFortuna(), 12f)),
        new Carta("Bolsos fundos (+1x ouro)", j => j.ouro += 1, "O Trapaceiro"),
        new Carta("Dado viciado (+15% crítico)", j => j.crit += .15f, "O Trapaceiro"),
        new Carta("Mão leve (+3 Destreza)", j => j.GanharAtributo(1, 3), "O Trapaceiro"),

        // O Abstrato
        new Carta("Buraco Negro (atrai e causa dano)", null, "O Abstrato", "BuracoNegro", 10,
            new Habilidade("Buraco Negro", 16f, (j, g) => j.UsarBuracoNegro(), 55f)),
        new Carta("Pedras Ricocheteantes", null, "O Abstrato", "PedrasRicocheteantes", 5,
            new Habilidade("Pedras Ricocheteantes", 9f, (j, g) => j.UsarPedrasRicocheteantes(), 18f)),
        new Carta("Entropia (+15% caos)", j => j.caos += .15f, "O Abstrato"),
        new Carta("Elemento instável (+30% dano)", j => j.multDano *= 1.3f, "O Abstrato"),
        new Carta("Fórmula impossível (+3 Mente)", j => j.GanharAtributo(3, 3), "O Abstrato"),

        // Der'lux
        new Carta("Bênção (+0.5 vida/s)", j => j.regen += .5f, "Der'lux"),
        new Carta("Vigília (+4 Sabedoria)", j => j.GanharAtributo(4, 4), "Der'lux"),
        new Carta("Manto (reduz fraqueza necrótica para 0.8x)", j => j.fraquezaNecrotica = .8f, "Der'lux"),
    };

    public static List<Carta> Sortear(string classe, string entidade, Jogador j)
    {
        var pool = new List<Carta>();
        foreach (var c in Todas)
        {
            if (c.chaveNivel == "TiroFulmeganteFaminto")
            {
                bool podeEvoluir = entidade == "Estrela Encoraçada" && j.NivelCarta("TiroFulmegante") >= 5 && j.NivelCarta("TiroFulmeganteFaminto") == 0;
                if (!podeEvoluir) continue;
                pool.Add(c);
                continue;
            }

            if (c.classe != null && c.classe != classe && c.classe != entidade) continue;
            if (!string.IsNullOrEmpty(c.chaveNivel) && j.NivelCarta(c.chaveNivel) >= c.nivelMax) continue;
            pool.Add(c);
        }

        var res = new List<Carta>();
        while (res.Count < 3 && pool.Count > 0)
        {
            int idx = UnityEngine.Random.Range(0, pool.Count);
            res.Add(pool[idx]);
            pool.RemoveAt(idx);
        }
        return res;
    }
}

public static class Nota
{
    public static int Nivel(int pontos)
    {
        if (pontos >= 10) return 6; // S
        if (pontos >= 8) return 5; // A
        if (pontos >= 6) return 4; // B
        if (pontos >= 4) return 3; // C
        if (pontos >= 2) return 2; // D
        if (pontos >= 1) return 1; // E
        return 0;                   // F
    }

    public static char Letra(int pontos)
    {
        switch (Nivel(pontos))
        {
            case 6: return 'S';
            case 5: return 'A';
            case 4: return 'B';
            case 3: return 'C';
            case 2: return 'D';
            case 1: return 'E';
            default: return 'F';
        }
    }
}

public class OndaChao : MonoBehaviour
{
    float fim;

    public static GameObject Criar(Vector3 pos, float raio, Color cor, float duracao, Transform seguir = null)
    {
        var g = Jogo.Forma(
            PrimitiveType.Cylinder,
            new Vector3(pos.x, 0.06f, pos.z),
            new Vector3(raio * 2f, 0.02f, raio * 2f),
            cor,
            seguir
        );
        var col = g.GetComponent<Collider>();
        if (col) Destroy(col);

        var onda = g.AddComponent<OndaChao>();
        onda.fim = Time.time + Mathf.Max(0.05f, duracao);
        return g;
    }

    void Update()
    {
        if (Time.time >= fim) Destroy(gameObject);
    }
}

public class FlashDano : MonoBehaviour
{
    Renderer rend;
    Color corOriginal;
    bool temCorOriginal;
    float fim;

    public void Piscar(Color cor, float duracao = 0.09f)
    {
        if (!rend) rend = GetComponent<Renderer>();
        if (!rend) return;

        if (!temCorOriginal)
        {
            corOriginal = rend.material.HasProperty("_BaseColor")
                ? rend.material.GetColor("_BaseColor")
                : rend.material.color;
            temCorOriginal = true;
        }

        AplicarCor(cor);
        fim = Time.time + duracao;
    }

    void AplicarCor(Color c)
    {
        if (rend.material.HasProperty("_BaseColor")) rend.material.SetColor("_BaseColor", c);
        if (rend.material.HasProperty("_Color")) rend.material.SetColor("_Color", c);
    }

    void Update()
    {
        if (temCorOriginal && Time.time >= fim)
        {
            AplicarCor(corOriginal);
            Destroy(this);
        }
    }
}

public static class RegrasAtributos
{
    public static float CalcularBonusEscalaArma(Jogador dono, int indiceAtributo, char letraEscala)
    {
        if (dono == null || indiceAtributo < 0 || indiceAtributo >= dono.pontos.Length) return 0f;

        float mult;
        switch (char.ToUpper(letraEscala))
        {
            case 'S': mult = 2.0f; break;
            case 'A': mult = 1.5f; break;
            case 'B': mult = 1.1f; break;
            case 'C': mult = 0.8f; break;
            case 'D': mult = 0.5f; break;
            case 'E': mult = 0.25f; break;
            default: mult = 0f; break;
        }

        return dono.pontos[indiceAtributo] * mult;
    }
}

public class NumeroDano : MonoBehaviour
{
    string texto;
    Color cor;
    Vector3 posMundo;
    float fim;
    Camera cam;

    public static void Criar(Vector3 pos, float valor, bool critico = false, bool perfurante = false)
    {
        var g = new GameObject("NumeroDano");
        var nd = g.AddComponent<NumeroDano>();
        nd.texto = Mathf.RoundToInt(valor).ToString();
        nd.cor = critico ? Color.yellow : (perfurante ? new Color(1f, 0.5f, 0.2f) : Color.white);
        nd.posMundo = pos + Vector3.up * 1.8f + new Vector3(UnityEngine.Random.Range(-0.4f, 0.4f), 0f, UnityEngine.Random.Range(-0.4f, 0.4f));
        nd.fim = Time.time + 0.65f;
        nd.cam = Camera.main;
    }

    void Update()
    {
        posMundo += Vector3.up * 2.2f * Time.deltaTime;
        if (Time.time >= fim) Destroy(gameObject);
    }

    void OnGUI()
    {
        if (!cam) cam = Camera.main;
        if (!cam) return;

        Vector3 sp = cam.WorldToScreenPoint(posMundo);
        if (sp.z < 0f) return;

        Color prev = GUI.color;
        GUI.color = cor;
        GUI.Label(new Rect(sp.x - 20f, Screen.height - sp.y - 12f, 60f, 24f), texto);
        GUI.color = prev;
    }
}