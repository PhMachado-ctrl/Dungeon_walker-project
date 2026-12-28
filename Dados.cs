using System;
using System.Collections.Generic;
using UnityEngine;

public static class Nota
{
    const string L = "FEDCBAS";
    public static int Pontos(char n) => n == 'S' ? 35 : L.IndexOf(n) * 5;
    public static int Nivel(int p) => p >= 35 ? 6 : Math.Min(p / 5, 5);
    public static char Letra(int p) => L[Nivel(p)];
}

public class Classe
{
    public string nome, atributos, arma, escala;
    public int custo, dano;
    public float alcance, recarga, crit;
    public bool distancia, sagrado;

    public Classe(string n, int c, string at, string ar, string esc, int d, float al, float rec,
                  bool dist = false, float cr = .05f, bool sag = false)
    {
        nome = n; custo = c; atributos = at; arma = ar; escala = esc;
        dano = d; alcance = al; recarga = rec; distancia = dist; crit = cr; sagrado = sag;
    }

    public static readonly Classe[] Todas = {
        new Classe("Guerreiro",   0,   "BBCEE", "Alabarda",      "CCFFF", 12, 3.5f, .62f),
        new Classe("Ladino",      0,   "FBFCC", "Duas adagas",   "FSFFF", 6,  2f,   .20f, false, .25f),
        new Classe("Mago",        200,   "FCFAB", "Cajado",        "FFFAC", 9,  12f,  .50f, true),
        new Classe("Clérigo",     100,  "BFDFB", "Clava",         "BFFFC", 11, 2.5f, .52f),
        new Classe("Bruto",       100,  "AFBFD", "Machado",       "AFFFF", 16, 2.8f, .78f),
        new Classe("Caçador",     200,  "FBDFC", "Besta",         "FAFFF", 14, 14f,  .75f, true),
        new Classe("Shaman",      200,  "CDFFA", "Machado de mão","CDFFB", 10, 2.3f, .44f),
        new Classe("Missionário", 350, "DAFBA", "Arma deífica",  "FBFFB", 9,  12f,  .44f, true, .05f, true),
        new Classe("Pistoleiro",  350, "FAEBD", "2 revólveres",  "FAFFF", 7,  11f,  .18f, true),
    };
}

public class Carta
{
    public string nome, classe, chaveNivel;
    public int nivelMax;
    public Action<Jogador> efeito;
    public Habilidade habilidade;

    public Carta(string n, Action<Jogador> e, string c = null, string chave = null, int maxNv = 1, Habilidade hab = null)
    {
        nome = n; efeito = e; classe = c; chaveNivel = chave; nivelMax = maxNv; habilidade = hab;
    }

    static readonly List<Carta> Todas = new List<Carta> {
        new Carta("+1 Força (Nv. máx 10)", j => j.SubirAtributo(0, 1), null, "AttrFor", 10),
        new Carta("+1 Destreza (Nv. máx 10)", j => j.SubirAtributo(1, 1), null, "AttrDes", 10),
        new Carta("+1 Constituição (+25 vida)", j => { j.SubirAtributo(2, 1); j.vidaMax += 25; j.vida += 25; }, null, "AttrCon", 10),
        new Carta("+1 Mente (Nv. máx 10)", j => j.SubirAtributo(3, 1), null, "AttrMen", 10),
        new Carta("+1 Sabedoria (Nv. máx 10)", j => j.SubirAtributo(4, 1), null, "AttrSab", 10),
        new Carta("Cura 50% da vida", j => j.Curar(j.vidaMax * .5f)),
        new Carta("Passos leves: +15% velocidade", j => j.velocidade *= 1.15f),
        new Carta("Sede de sangue: +8% roubo de vida", j => j.roubo += .08f),

        new Carta("Projétil perfurante", j => j.perfura = true, "Mago"),
        new Carta("Sobrecarga: +30% dano", j => j.bonus += .3f, "Mago"),
        new Carta("Projéteis extras: +1 projétil", j => j.projeteisExtras += 1, "Mago", "ProjExtra", 4),
        new Carta("Imbuir gelo (habilidade: +gelo nos ataques)", null, "Mago", "ImbuirGelo", 3,new Habilidade("Imbuir Gelo", 10f, (j, g) => j.AtivarImbuirGelo(), 16f)),
        new Carta("Bola de fogo (escala Inteligência)", null, "Mago", "BolaFogo", 3, new Habilidade("Bola de Fogo", 6f, (j, g) => j.LancarBolaDeFogo(), 18f)),
        new Carta("Foco ígneo (círculos explosivos)", null, "Mago", "FocoIgneo", 3, new Habilidade("Foco Ígneo", 8f, (j, g) => j.ColocarFocoIgneo(), 20f)),
        new Carta("Disparo estelar (perfura + extras)", null, "Mago", "DisparoEstelar", 3, new Habilidade("Disparo Estelar", 7f, (j, g) => j.LancarDisparoEstelar(), 22f)),
        new Carta("Onda de choque (raio + paralisia)", null, "Mago", "OndaChoque", 3, new Habilidade("Onda de Choque", 6f, (j, g) => j.LancarOndaChoque(), 16f)),

        new Carta("Muralha: -20% dano recebido", j => j.defesa *= .8f, "Guerreiro"),
        new Carta("Golpe giratório: ataca em 360°", j => j.angulo = 180, "Guerreiro"),
        new Carta("Fintar (perfura + crítico auto)", null, "Guerreiro", "Fintar", 3, new Habilidade("Fintar", 6f, (j, g) => j.FintarAtaque(), 14f)),
        new Carta("Espadas afiadas: +5 dano com espadas", j => j.bonusEspadaDano += 5f, "Guerreiro", "Espadas", 5),
        new Carta("Lâmina veloz: +5 velocidade corpo a corpo", j => j.bonusVelocidadeCorpo += 5f, "Guerreiro", "VelCorpo", 3),
        new Carta("Emenda giratória: chance de giro extra", j => j.chanceEmendaGiratoria = Math.Min(.75f, j.chanceEmendaGiratoria + .25f), "Guerreiro", "Emenda", 3),
        new Carta("Maestria com alabarda: +20% crítico", j => j.bonusCritAlabarda += .20f, "Guerreiro", "AlabardaCrit", 3),

        new Carta("Assassino: +20% crítico", j => j.crit += .2f, "Ladino"),
        new Carta("Sombra: dash recarrega 2x mais rápido", j => j.recargaDash *= .5f, "Ladino"),
        new Carta("Arremessar adagas", null, "Ladino", "ArremessarAdagas", 4, new Habilidade("Arremessar Adagas", 5f, (j, g) => j.ArremessarAdagas(), 14f)),
        new Carta("Lâminas tóxicas: veneno temporário", null, "Ladino", "VenenoLaminas", 3, new Habilidade("Veneno Lâminas", 10f, (j, g) => j.AtivarVenenoArmas(5f), 15f)),
        new Carta("Bomba de fumaça: confunde inimigos", null, "Ladino", "BombaFumaca", 3, new Habilidade("Bomba de Fumaça", 11f, (j, g) => j.LancarBombaFumaca(4f), 18f)),
        new Carta("Adagas peçonhentas: +5% chance veneno", j => j.chanceVenenoExtra += .05f, "Ladino", "VenenoExtra", 5),
        new Carta("Caçador de feridas: +20% vs sangrando/veneno", j => j.bonusSangueVeneno += .20f, "Ladino", "SangueVeneno", 3),

        new Carta("Luz sagrada: ataques deíficos", j => j.sagrado = true, "Clérigo"),
        new Carta("Fé curativa: +2% dano mágico por cura", j => j.ganhoMagiaPorCura = true, "Clérigo", "FeCurativa", 3),
        new Carta("Golpe elétrico: crítico causa raio", j => j.golpeEletricoChance = Math.Min(1f, j.golpeEletricoChance + .35f), "Clérigo", "GolpeEletrico", 3),
        new Carta("Prece ampliada: +2% + Sabedoria em curas", j => j.curaExtraPct += .02f, "Clérigo", "PreceAmpliada", 3),
        new Carta("Fogaréu sagrado", null, "Clérigo", "FogareuSagrado", 3, new Habilidade("Fogaréu Sagrado", 8f, (j, g) => j.FogareuSagrado(), 20f)),
        new Carta("Domínio das tumbas: dano necrótico", j => j.AtualizarDominioTumbas(), "Clérigo", "DominioTumbas", 3),

        new Carta("Fúria (habilidade: +35% dano temporário)", null, "Bruto", "FuriaHab", 1, new Habilidade("Fúria", 12f, (j, g) => j.AtivarFuria(6f), 16f)),
        new Carta("Berserk: menos vida = mais físico/fogo", j => j.berserkAtivo = true, "Bruto", "Berserk", 3),
        new Carta("Furioso: dano escala ao apanhar", null, "Bruto", "Furioso", 3, new Habilidade("Furioso", 10f, (j, g) => j.AtivarFurioso(5f), 16f)),
        new Carta("Fanático: +1% vida máx por abate", j => j.fanaticoNivel = Math.Min(5, j.fanaticoNivel + 1), "Bruto", "Fanatico", 5),
        new Carta("Fúria ardente: fogo e crítico", null, "Bruto", "FuriaArdente", 3, new Habilidade("Fúria Ardente", 12f, (j, g) => j.AtivarFuriaArdente(5f), 20f)),

        new Carta("Virote perfurante", j => j.perfura = true, "Caçador"),

        new Carta("Espírito do urso: +25% dano, -15% recebido", j => { j.bonus += .25f; j.defesa *= .85f; }, "Shaman"),
        new Carta("Magia do vento: bolas quicantes", null, "Shaman", "MagiaDoVento", 3, new Habilidade("Magia do Vento", 7f, (j, g) => j.MagiaDoVento(), 18f)),
        new Carta("Raízes: prende e crítico em fogo", null, "Shaman", "Raizes", 3, new Habilidade("Raízes", 9f, (j, g) => j.InvocarRaizes(5f), 18f)),
        new Carta("Árvore da vida: maçãs curativas", null, "Shaman", "ArvoreVida", 3, new Habilidade("Árvore da Vida", 14f, (j, g) => j.AtivarArvoreVida(7f), 22f)),
        new Carta("Espírito da águia: velocidade e vento/caos", null, "Shaman", "EspiritoAguia", 3, new Habilidade("Espírito da Águia", 11f, (j, g) => j.AtivarEspiritoAguia(6f), 18f)),

        new Carta("Fé ardente: +30% dano", j => j.bonus += .3f, "Missionário"),
        new Carta("Lança deífica", null, "Missionário", "LancaDeifica", 3, new Habilidade("Lança Deífica", 7f, (j, g) => j.LancarLancaDeifica(), 18f)),
        new Carta("Consagração: arma com dano deífico", j => j.AtualizarDeificoArma(), "Missionário", "Consagracao", 3),

        new Carta("Gatilho rápido: +30% cadência", j => j.cadencia *= .7f, "Pistoleiro"),

        new Carta("Tentáculo: +8 ataque", j => j.bonusDanoTentaculo += 8f, "Estrela Encoraçada", "TentDano", 5),
        new Carta("Tentáculo: +1.5 alcance", j => j.bonusAlcanceTentaculo += 1.5f, "Estrela Encoraçada", "TentAlcance", 5),
        new Carta("Tentáculo: +6 cura", j => j.bonusCuraTentaculo += 6f, "Estrela Encoraçada", "TentCura", 5),

        new Carta("Buraco Negro (gasta 55 energia, até Nv.10)", null, "O Abstrato", "BuracoNegro", 10, new Habilidade("Buraco Negro", 14f, (j, g) => j.InvocarBuracoNegro(), 55f)),
        new Carta("Pedras Ricocheteantes (1s, 3 dano)", null, "O Abstrato", "PedrasRicochete", 5, new Habilidade("Pedras Ricocheteantes", 6f, (j, g) => j.AtirarPedrasRicocheteantes(), 15f)),
        new Carta("Disparo de Fortuna (Nv.1-10, consome moedas)", null, "O Trapaceiro", "DisparoFortuna", 10, new Habilidade("Disparo de Fortuna", 8f, (j, g) => j.DispararFortuna(), 10f)),
    };

    static Carta() => Todas.AddRange(new[] {
        new Carta("Véu rubro: tecla E te deixa invisível por 3s", j => j.veu = true, "Estrela Encoraçada"),
        new Carta("Fome de carne: +12% roubo de vida", j => j.roubo += .12f, "Estrela Encoraçada"),
        new Carta("Pacto: +40% dano, -5 Constituição, -25 vida máx.", j => { j.bonus += .4f; j.pontos[2] = Math.Max(0, j.pontos[2] - 5); j.vidaMax = Math.Max(10, j.vidaMax - 25); j.vida = Math.Min(j.vida, j.vidaMax); }, "Estrela Encoraçada"),
        new Carta("Bolsos fundos: +1x ouro", j => j.ouro += 1, "O Trapaceiro"),
        new Carta("Dado viciado: +15% crítico", j => j.crit += .15f, "O Trapaceiro"),
        new Carta("Mão leve: +3 Destreza", j => j.SubirAtributo(1, 3), "O Trapaceiro"),
        new Carta("Entropia: +15% chance de efeito caótico", j => j.caos += .15f, "O Abstrato"),
        new Carta("Elemento instável: +30% dano", j => j.bonus += .3f, "O Abstrato"),
        new Carta("Fórmula impossível: +3 Mente", j => j.SubirAtributo(3, 3), "O Abstrato"),
        new Carta("Bênção: +0,5 de vida por segundo", j => j.regen += .5f, "Der'lux"),
        new Carta("Vigília: +4 Sabedoria", j => j.SubirAtributo(4, 4), "Der'lux"),
        new Carta("Manto: resiste ao dano necrótico", j => j.fraquezaNecro = .8f, "Der'lux"),
    });

    public static List<Carta> Sortear(string classe, string entidade, Jogador j)
    {
        var p = Todas.FindAll(c =>
        {
            bool ehAtributoMax = !string.IsNullOrEmpty(c.chaveNivel) && c.chaveNivel.StartsWith("Attr") && j.NivelCarta(c.chaveNivel) >= c.nivelMax;
            bool nvOk = string.IsNullOrEmpty(c.chaveNivel) || j.NivelCarta(c.chaveNivel) < c.nivelMax || ehAtributoMax;
            if (!nvOk) return false;

            bool classeOk = c.classe == null || c.classe == classe || c.classe == entidade || ehAtributoMax;
            if (!classeOk) return false;

            if (c.nome.StartsWith("Véu rubro") && j.veu) return false;
            if (c.nome.Contains("perfurante") && j.perfura) return false;
            if (c.nome.StartsWith("Golpe giratório") && j.angulo >= 180) return false;
            if (c.nome.StartsWith("Luz sagrada") && j.sagrado) return false;
            if (c.habilidade != null && string.IsNullOrEmpty(c.chaveNivel) && j.JaTemHabilidade(c.habilidade.nome)) return false;
            return true;
        });

        var r = new List<Carta>();
        while (r.Count < 3 && p.Count > 0)
        {
            int i = UnityEngine.Random.Range(0, p.Count);
            r.Add(p[i]);
            p.RemoveAt(i);
        }
        return r;
    }
}