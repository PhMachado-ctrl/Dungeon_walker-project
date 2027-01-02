using System.Collections.Generic;
using UnityEngine;

public enum RaridadeEquip { Comum, Incomum, Raro, Epico, Lendario }
public enum RaridadeBau { Comum, Raro, Epico, Lendario }

public class Arma
{
    public string nome, escala;
    public float dano, alcance, cadencia, crit, empurrao, bonusDanoFogo, bonusDanoGelo, bonusDanoEletrico, bonusDanoVento;
    public bool distancia, duasMaos, sagrado, cajado, adaga;
    public char reqLetra; public int reqIdx;
    public int municaoMax; public float tempoRecarga;
    public string requerEntidade;
    public RaridadeEquip raridade;

    // Novos campos de armas especiais
    public bool apenasCriptaAteAchar;
    public float chanceAtordoar;
    public float chanceSangramento;
    public float duracaoSangramento = 0.30f;
    public float rouboVidaArma;
    public float danoEletricoBonus;
    public float danoFogoBonus;
    public float danoNecroticoBonus;
    public float curaAoMatarSeDesA;
    public bool invocaGatoNekonomicoin;
    public float custoEnergiaAtaque;

    public bool EhCajadoOuVarinha =>
        cajado ||
        nome.ToLower().Contains("cajado") ||
        nome.ToLower().Contains("varinha") ||
        nome == "Braço de criade" ||
        nome == "Cabeça do dragão";

    public Arma(string n, string esc, float d, float alc, float cad, bool dist, float cr = .08f, bool dm = false, bool sag = false, bool caj = false, bool emp = false, char rL = 'F', int rI = 0, float bFogo = 0f, float fEmp = 0f, bool ehAdaga = false, float bEletrico = 0f, bool bolaVento = false, RaridadeEquip rar = RaridadeEquip.Comum)
    {
        nome = n; escala = esc; dano = d; alcance = alc; cadencia = cad; distancia = dist; crit = cr;
        duasMaos = dm; sagrado = sag; cajado = caj; reqLetra = rL; reqIdx = rI; empurrao = fEmp;
        adaga = ehAdaga; bonusDanoEletrico = bEletrico; bonusDanoFogo = bFogo; raridade = rar;
    }

    public static readonly Arma[] Todas = {
        new Arma("Alabarda", "CCFFF", 14, 4.2f, .85f, false, .10f, true, false, false, false, 'B', 0),
        new Arma("Lança de madeira", "CBFFF", 9, 3.8f, .62f, false, .08f),
        new Arma("Lança de caça", "DBFFF", 11, 3.9f, .60f, false, .10f),
        new Arma("Duas adagas", "FSFFF", 7, 2.2f, .24f, false, .25f, false, false, false, false, 'F', 0, 0f, 0f, true),
        new Arma("Faca enferrujada", "FDFFF", 6, 2.0f, .28f, false, .12f, false, false, false, false, 'F', 0, 0f, 0f, true),
        new Arma("Punhal repulsor", "FSFFF", 6, 2.1f, .26f, false, .14f, false, false, false, false, 'F', 0, 0f, 8f, true),
        new Arma("Espada curta", "DDFFF", 10, 2.8f, .48f, false, .10f),
        new Arma("Foice sangrenta", "CBFFF", 13, 3.4f, .65f, false, .18f),
        new Arma("Espada grande de pedra", "SBFFF", 22, 3.8f, 1.05f, false, .08f, true),
        // Machadinha do Shaman com área aumentada (4.2f)
        new Arma("Machadinha", "DEFFF", 9, 4.2f, .55f, false, .10f),
        new Arma("Machado de guerra", "ADFFF", 18, 3.6f, .92f, false, .10f, true),
        new Arma("Porrete", "CFFFF", 11, 2.6f, .70f, false, .06f),
        new Arma("Clava pesada", "BFFFC", 16, 3.0f, .88f, false, .06f, true),
        new Arma("Manopla de ferro", "BDDFF", 8, 2.2f, .32f, false, .12f),
        new Arma("Martelo de guerra", "ADFFF", 20, 3.5f, .98f, false, .08f, true),

        // Cajados e varinhas (gastam 1 de energia por ataque via EhCajadoOuVarinha)
        new Arma("Cajado de madeira", "FFFDF", 8, 11f, .60f, true, .08f, false, false, true),
        new Arma("Cajado de aprendiz", "FFFCF", 9, 11f, .62f, true, .08f, false, false, true),
        new Arma("Cajado de carvalho", "FFFDD", 10, 10f, .68f, true, .08f, false, false, true),
        new Arma("Cajado de osso", "FFFCE", 11, 10f, .58f, true, .10f, false, false, true),
        new Arma("Cajado do peregrino", "FFFFC", 9, 11f, .60f, true, .08f, false, true, true),
        new Arma("Cajado curto", "FFFDF", 7, 9f, .42f, true, .10f, false, false, true),
        new Arma("Cajado rúnico", "FFFAC", 14, 12f, .55f, true, .12f, false, false, true),
        new Arma("Braço de criade", "FFFCS", 10, 12f, .65f, true, .08f, false, false, true),
        new Arma("Varinha de aprendiz", "FFFDE", 7, 10f, .50f, true, .10f, false, false, true),
        new Arma("Grimório em chamas", "FFFAD", 13, 11f, .70f, true, .10f, false, false, true, false, 'F', 0, 5f),

        // Arcos, bestas e armas de fogo
        new Arma("Arco curto", "FDFFF", 9, 11f, .60f, true, .12f),
        new Arma("Arco de osso", "FAFFF", 13, 13f, .60f, true, .15f),
        new Arma("Crossbow", "FBDFC", 16, 14f, .80f, true, .12f) { municaoMax = 2, tempoRecarga = 1.25f },
        new Arma("Besta reforçada", "FAFFF", 19, 14f, .80f, true, .14f) { municaoMax = 2, tempoRecarga = 1.25f },
        new Arma("Arma deífica pesada", "FBFFB", 15, 12f, .55f, true, .10f, false, true),
        new Arma("Revólver", "FAFFF", 12, 12f, .30f, true, .16f) { municaoMax = 8, tempoRecarga = 1.00f },

        // Raras
        new Arma("Adaga envenenada", "FSFFF", 8, 2.2f, .24f, false, .18f, false, false, false, false, 'F', 0, 0f, 0f, true, 0f, false, RaridadeEquip.Raro),
        new Arma("Lâmina dupla", "DDFFF", 12, 3.0f, .46f, false, .14f, false, false, false, false, 'F', 0, 0f, 0f, false, 0f, false, RaridadeEquip.Raro),
        new Arma("Espada serra", "BBFFF", 15, 3.2f, .60f, false, .12f, false, false, false, false, 'F', 0, 0f, 0f, false, 0f, false, RaridadeEquip.Raro) { chanceSangramento = 0.25f, duracaoSangramento = 3f },
        new Arma("Adaga de devoradora", "FBFFF", 11, 2.3f, .24f, false, .16f, false, false, false, false, 'F', 0, 0f, 0f, true, 0f, false, RaridadeEquip.Raro) { requerEntidade = "Estrela Encoraçada", chanceSangramento = 0.10f, duracaoSangramento = 3f, curaAoMatarSeDesA = 10f },

        // Épicas
        new Arma("Martelo concussão", "SFFFF", 20, 3.6f, .95f, false, .06f, false, true, false, false, 'S', 0, 0f, .35f, false, 4f, false, RaridadeEquip.Epico) { chanceAtordoar = 0.60f, danoEletricoBonus = 2f },
        new Arma("Livro nekonomicoin", "FFFFB", 0, 10f, .45f, true, .05f, false, false, false, false, 'B', 4, 0f, 0f, false, 0f, false, RaridadeEquip.Epico) { invocaGatoNekonomicoin = true },

        // Lendárias
        new Arma("Lâmina cortante Crepúsculo", "AFFFB", 23, 4.6f, 1.05f, false, .08f, false, false, false, false, 'A', 0, 0f, .25f, false, 0f, false, RaridadeEquip.Lendario) { danoNecroticoBonus = 10f, apenasCriptaAteAchar = true },
        new Arma("Adagas da estrela ferida", "FAFFF", 27, 2.3f, .20f, false, .22f, false, false, false, false, 'A', 1, 0f, .15f, true, 0f, false, RaridadeEquip.Lendario) { chanceSangramento = 0.80f, duracaoSangramento = 0.30f, rouboVidaArma = 0.03f },
        new Arma("Cabeça do dragão", "FFFAF", 17, 13f, .58f, true, .08f, false, false, true, false, 'A', 3, 0f, 0f, false, 0f, false, RaridadeEquip.Lendario) { danoFogoBonus = 10f },
    };

    public static Arma Sortear(int cenarioAtual = -1)
    {
        var pool = new List<Arma>();
        bool estrelaLiberada = Entidade.Todas[0].Liberada;
        bool crepusculoLiberada = PlayerPrefs.GetInt("achou_crepusculo", 0) == 1;

        foreach (var a in Todas)
        {
            if (!string.IsNullOrEmpty(a.requerEntidade) && a.requerEntidade == "Estrela Encoraçada" && !estrelaLiberada)
                continue;
            if (a.apenasCriptaAteAchar && !crepusculoLiberada && cenarioAtual != 1)
                continue;
            pool.Add(a);
        }

        return pool[UnityEngine.Random.Range(0, pool.Count)];
    }
}

public class Armadura
{
    public string nome; public float bonusVida, reducaoDano;
    public Armadura(string n, float v, float r) { nome = n; bonusVida = v; reducaoDano = r; }

    public static readonly Armadura[] Todas = {
        new Armadura("Armadura leve", 15, .05f),
        new Armadura("Armadura média", 30, .10f),
        new Armadura("Armadura pesada", 50, .16f),
        new Armadura("Manto sacro", 25, .08f),
        new Armadura("Gibão de pano", 10, .03f),
        new Armadura("Colete de couro", 20, .07f),
        new Armadura("Cota de malha gasta", 35, .11f),
        new Armadura("Peitoral de ferro", 45, .14f),
        new Armadura("Túnica de viajante", 18, .05f),
        new Armadura("Armadura de espinhos", 40, .12f),
        new Armadura("Couraça de ossos", 42, .13f),
        new Armadura("Traje das sombras", 22, .08f),
        new Armadura("Placas do colosso", 65, .20f),
    };

    public static Armadura Sortear() => Todas[UnityEngine.Random.Range(0, Todas.Length)];
}

public class Item
{
    public string id, nome; public int nivelMax = 10; public RaridadeEquip raridade;
    public Item(string i, string n, RaridadeEquip r = RaridadeEquip.Comum) { id = i; nome = n; raridade = r; }

    public string Descricao(int nv) => $"{nome} (Nv.{nv}/{nivelMax})";

    public static readonly Item[] Todos = {
        new Item("foco_marcial", "Foco marcial", RaridadeEquip.Comum),
        new Item("anel_vampirico", "Anel vampírico", RaridadeEquip.Comum),
        new Item("olho_falcao", "Olho de falcão", RaridadeEquip.Comum),
        new Item("botas_aladas", "Botas aladas", RaridadeEquip.Comum),
        new Item("coracao_pedra", "Coração de pedra", RaridadeEquip.Comum),
        new Item("pena_vento", "Pena do vento", RaridadeEquip.Comum),
        new Item("trevo_dourado", "Trevo dourado", RaridadeEquip.Raro),
        new Item("brasa_eterna", "Brasa eterna", RaridadeEquip.Raro),
        new Item("ampulheta_arcana", "Ampulheta arcana", RaridadeEquip.Raro),
        new Item("amuleto_vital", "Amuleto vital", RaridadeEquip.Raro),
        new Item("selo_cronomante", "Selo do cronomante", RaridadeEquip.Epico),
        new Item("colar_fogo", "Colar fogo fárduo", RaridadeEquip.Epico),
        new Item("meteoro", "Meteoro sem bênção", RaridadeEquip.Lendario),
    };
}