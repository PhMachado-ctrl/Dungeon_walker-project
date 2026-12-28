using System;
using System.Collections.Generic;
using UnityEngine;

public enum RaridadeEquip { Comum, Raro, Epico, Lendario }

public static class RegrasAtributos
{
    public static int NotaParaIndice(char nota)
    {
        switch (char.ToUpperInvariant(nota))
        {
            case 'F': return 0;
            case 'E': return 1;
            case 'D': return 2;
            case 'C': return 3;
            case 'B': return 4;
            case 'A': return 5;
            case 'S': return 6;
            default: return 0;
        }
    }

    public static char IndiceParaNota(int idx)
    {
        const string L = "FEDCBA";
        if (idx >= 6) return 'S';
        return L[Mathf.Clamp(idx, 0, 5)];
    }

    public static int NotaDoJogador(Jogador j, int attrIdx)
    {
        if (j == null || j.pontos == null || attrIdx < 0 || attrIdx >= j.pontos.Length) return 0;
        return Nota.Nivel(j.pontos[attrIdx]);
    }

    // Tabela de bônus/penalidade para arma quando exigência base é B (F=-6, E=-4, D=-2, C=0, B=+5, A=+7, S=+12)
    static readonly float[] TabelaArmaBaseB = { -6f, -4f, -2f, 0f, 5f, 7f, 12f };

    public static float CalcularBonusEscalaArma(Jogador j, int attrIdx, char exigencia)
    {
        int idxJogador = NotaParaIndice(IndiceParaNota(NotaDoJogador(j, attrIdx)));
        int idxExig = NotaParaIndice(exigencia);
        int delta = idxJogador - idxExig;

        // Base centrada em B (4)
        int idxTabela = Mathf.Clamp(4 + delta, 0, TabelaArmaBaseB.Length - 1);
        float baseVal = TabelaArmaBaseB[idxTabela];

        // Ajuste fino para manter os marcos exatos da regra
        if (exigencia == 'B') return baseVal;
        return baseVal + (idxExig - 4) * 1.0f;
    }

    // Força em armadura: F -4, E -2, D 0, C +2, B +4, A +6, S +10
    static readonly float[] TabelaForcaArmadura = { -4f, -2f, 0f, 2f, 4f, 6f, 10f };

    public static float CalcularBonusVelocidadeForca(Jogador j, char exigenciaForca)
    {
        if (exigenciaForca == '-') return 0f;
        int idxJ = NotaParaIndice(IndiceParaNota(NotaDoJogador(j, 0)));
        int idxE = NotaParaIndice(exigenciaForca);
        return TabelaForcaArmadura[Mathf.Clamp(idxJ - idxE + 3, 0, TabelaForcaArmadura.Length - 1)];
    }

    // Constituição em armadura (defesa): F -6, E -4, D -2, C 0, B 0, A +5, S +12
    public static float CalcularBonusDefesaConstituicao(Jogador j, char exigenciaCon, float protecaoBase)
    {
        if (exigenciaCon == '-') return protecaoBase;
        int idxJ = NotaParaIndice(IndiceParaNota(NotaDoJogador(j, 2)));
        int idxE = NotaParaIndice(exigenciaCon);

        float mod = 0f;
        switch (idxJ)
        {
            case 0: mod = (idxE >= 5) ? -8f : -6f; break; // F
            case 1: mod = -4f; break; // E
            case 2: mod = -2f; break; // D
            case 3: mod = 0f; break;  // C
            case 4: mod = 0f; break;  // B
            case 5: mod = 5f; break;  // A
            default: mod = 12f; break; // S
        }
        return Mathf.Max(0f, protecaoBase + mod);
    }

    // Regra dupla CON + DES: se iguais, soma os dois; senão pega o maior
    static readonly float[] TabelaDuplaIgual = { -8f, -4f, 0f, 4f, 8f, 12f, 16f };

    public static float CalcularBonusDuploConDes(Jogador j, char exigCon, char exigDes)
    {
        int conJ = NotaParaIndice(IndiceParaNota(NotaDoJogador(j, 2)));
        int desJ = NotaParaIndice(IndiceParaNota(NotaDoJogador(j, 1)));

        if (conJ == desJ)
            return TabelaDuplaIgual[Mathf.Clamp(conJ, 0, TabelaDuplaIgual.Length - 1)];

        float valCon = (exigCon == '-') ? 0f : CalcularBonusEscalaArma(j, 2, exigCon) * 0.5f;
        float valDes = (exigDes == '-') ? 0f : CalcularBonusEscalaArma(j, 1, exigDes) * 0.5f;
        return Mathf.Max(valCon, valDes);
    }

    // Destreza em armadura leve: bônus em defesa e velocidade do dash
    public static void CalcularBonusDestrezaLeve(Jogador j, char exigDes, float bonusExtra, out float bonusDefesa, out float bonusDash)
    {
        bonusDefesa = 0f;
        bonusDash = 0f;
        if (exigDes == '-') return;

        float baseDes = CalcularBonusEscalaArma(j, 1, exigDes);
        bonusDefesa = Mathf.Max(0f, baseDes * 0.35f + bonusExtra);
        bonusDash = Mathf.Max(0f, baseDes * 0.45f + bonusExtra);
    }
}

public class Arma
{
    public string nome, escala;
    public int dano;
    public float alcance, recarga, crit, chanceStagger, empurrao;
    public bool distancia, sagrado, contundente, cajado, crossbow, armaRapida, atiraBolasVento;
    public char exigenciaAtributo = '-';
    public int atributoExigidoIdx = -1; // 0=FOR, 1=DES, 2=CON, 3=MEN, 4=SAB
    public float chanceVenenoBase;
    public RaridadeEquip raridade = RaridadeEquip.Comum;

    public Arma(string n, string esc, int d, float al, float rec,
                bool dist = false, float cr = .05f, bool sag = false, bool cont = false, bool caj = false, bool xb = false,
                char exigAttr = '-', int attrIdx = -1, float chanceVen = 0f, float chanceStag = .25f,
                bool rapida = false, float emp = 0f, bool bolasVento = false, RaridadeEquip rar = RaridadeEquip.Comum)
    {
        nome = n; escala = esc; dano = d; alcance = al; recarga = rec;
        distancia = dist; crit = cr; sagrado = sag; contundente = cont; cajado = caj; crossbow = xb;
        exigenciaAtributo = exigAttr; atributoExigidoIdx = attrIdx; chanceVenenoBase = chanceVen;
        chanceStagger = chanceStag; armaRapida = rapida; empurrao = emp; atiraBolasVento = bolasVento; raridade = rar;
    }

    public static readonly Arma[] Todas = {
        new Arma("Alabarda",               "CCFFF", 12, 3.5f, .70f, false, .05f, false, false, false, false, 'B', 0, 0f, .35f),
        new Arma("Adaga envenenada",       "FSFFF", 7,  2.1f, .24f, false, .18f, false, false, false, false, 'B', 1, .05f, .15f, true, 0f, false, RaridadeEquip.Raro),
        new Arma("Braço de criade",        "FFFCS", 8,  12f,  .65f, true,  .05f, false, false, true,  false, 'C', 4, 0f, 0f, false, 0f, true, RaridadeEquip.Comum),
        new Arma("Punhal repulsor",        "FSFFF", 8,  2.0f, .26f, false, .14f, false, false, false, false, 'B', 1, 0f, .20f, true, 8f, false, RaridadeEquip.Comum),
        new Arma("Cajado de madeira",      "FFFDF", 8,  11f,  .60f, true,  .05f, false, false, true),
        new Arma("Cajado de aprendiz",     "FFFCF", 9,  11f,  .62f, true,  .05f, false, false, true),
        new Arma("Cajado de carvalho",     "FFFDD", 10, 10f,  .68f, true,  .05f, false, false, true),
        new Arma("Cajado de osso",         "FFFCE", 9,  10f,  .58f, true,  .10f, false, false, true),
        new Arma("Cajado do peregrino",    "FFFFC", 9,  11f,  .60f, true,  .05f, false, false, true),
        new Arma("Cajado curto",           "FFFDF", 6,  9f,   .42f, true,  .05f, false, false, true),
        new Arma("Espada curta",           "DDFFF", 10, 2.4f, .48f),
        new Arma("Machadinha",             "DEFFF", 10, 2.2f, .50f),
        new Arma("Porrete",                "CFFFF", 11, 2.3f, .65f, false, .03f, false, true),
        new Arma("Lança de madeira",       "DDFFF", 10, 3.8f, .65f),
        new Arma("Faca enferrujada",       "FDFFF", 6,  1.8f, .30f, false, .12f),
        new Arma("Arco curto",             "FDFFF", 9,  11f,  .60f, true,  .08f),
        new Arma("Varinha de aprendiz",    "FFFDE", 8,  10f,  .50f, true),
        new Arma("Lança de caça",          "DBFFF", 13, 4.2f, .65f),
        new Arma("Foice sangrenta",        "CBFFF", 15, 3.0f, .72f, false, .18f),
        new Arma("Manopla de ferro",       "BDDFF", 9,  1.8f, .28f, false, .08f, false, true),
        new Arma("Arco de osso",           "FAFFF", 12, 13f,  .60f, true,  .18f),
        new Arma("Grimório em chamas",     "FFFAD", 14, 11f,  .70f, true),
        new Arma("Duas adagas",            "FSFFF", 6,  2.0f, .25f, false, .25f),
        new Arma("Espada grande de pedra", "SBFFF", 22, 3.2f, 1.05f, false, .08f, false, true),
        new Arma("Clava pesada",           "BFFFC", 14, 2.5f, .72f, false, .06f, false, true),
        new Arma("Martelo de guerra",      "ADFFF", 20, 2.8f, .95f, false, .05f, false, true),
        new Arma("Cajado rúnico",          "FFFAC", 11, 12f,  .55f, true,  .05f, false, false, true),
        new Arma("Crossbow",               "FBDFC", 15, 14f,  .82f, true,  .12f, false, false, false, true),
        new Arma("Besta reforçada",        "FAFFF", 17, 14f,  .85f, true,  .12f),
        new Arma("Machado de guerra",      "ADFFF", 19, 2.8f, .90f),
        new Arma("Arma deífica pesada",    "FBFFB", 13, 12f,  .55f, true,  .05f, true),
    };

    public static Arma Sortear() => Todas[UnityEngine.Random.Range(0, Todas.Length)];
}

public class Armadura
{
    public string nome;
    public float multDefesa, bonusVida, multVelocidade, espinhos, danoEspinhos, bonusDash;
    public bool leve, usaDuplaConDes;
    public char exigForca = '-', exigCon = '-', exigDes = '-';

    public Armadura(string n, float def, float vida, float vel = 1f, float esp = 0f, float danoEsp = 0f,
                    bool ehLeve = false, bool duplaConDes = false, char f = '-', char con = '-', char des = '-', float dashBonus = 0f)
    {
        nome = n; multDefesa = def; bonusVida = vida; multVelocidade = vel;
        espinhos = esp; danoEspinhos = danoEsp; leve = ehLeve; usaDuplaConDes = duplaConDes;
        exigForca = f; exigCon = con; exigDes = des; bonusDash = dashBonus;
    }

    public static readonly Armadura[] Todas = {
        new Armadura("Armadura leve",   .92f, 0f,  1.12f, 0f, 0f, true,  false, '-', '-', 'C', 2f),
        new Armadura("Armadura média",  .82f, 20f, 1.00f, 0f, 0f, false, true,  '-', 'C', 'C', 0f),
        new Armadura("Armadura pesada", .68f, 45f, .88f,  0f, 0f, false, false, 'C', 'A', '-', 0f),
        new Armadura("Manto sacro",     .85f, 15f, 1.05f),
        new Armadura("Gibão de pano",        .95f, 10f, 1.03f, 0f, 0f, true,  false, '-', '-', 'D', 1f),
        new Armadura("Colete de couro",      .90f, 10f, 1.00f, 0f, 0f, true,  false, '-', '-', 'C', 1.5f),
        new Armadura("Cota de malha gasta",  .85f, 15f, .95f,  0f, 0f, false, true,  'D', 'C', 'C', 0f),
        new Armadura("Peitoral de ferro",    .80f, 20f, .92f,  0f, 0f, false, false, 'C', 'B', '-', 0f),
        new Armadura("Túnica de viajante",   .96f, 5f,  1.08f, 0f, 0f, true,  false, '-', '-', 'D', 1f),
        new Armadura("Armadura de espinhos", .80f, 20f, .95f,  .6f, 12f, false, false, 'B', 'B', '-', 0f),
        new Armadura("Couraça de ossos",     .75f, 30f, .95f,  .25f, 0f, false, false, 'C', 'A', '-', 0f),
        new Armadura("Traje das sombras",    .94f, 0f,  1.22f, 0f, 0f, true,  false, '-', '-', 'B', 3f),
        new Armadura("Placas do colosso",    .60f, 70f, .80f,  0f, 0f, false, false, 'A', 'S', '-', 0f),
    };

    public static Armadura Sortear() => Todas[UnityEngine.Random.Range(0, Todas.Length)];
}

public enum RaridadeItem { Comum, Raro, Epico, Lendario }

public class Item
{
    public string id, nome, efeito;
    public RaridadeItem raridade;
    public int nivelMax;
    public Action<Jogador, int> aplicarPorNivel;
    public Action<Jogador, int> removerPorNivel;

    public Item(string id, string nome, string efeito, Action<Jogador, int> aplicar,
                Action<Jogador, int> remover = null, RaridadeItem rar = RaridadeItem.Comum, int maxNv = 10)
    {
        this.id = id; this.nome = nome; this.efeito = efeito; this.raridade = rar;
        this.nivelMax = Mathf.Max(1, maxNv); this.aplicarPorNivel = aplicar; this.removerPorNivel = remover;
    }

    public string Descricao(int nivelAtual)
    {
        string tagRar = raridade == RaridadeItem.Lendario ? "[Lendário] " : "";
        return $"{tagRar}{nome} (Nv.{nivelAtual}/{nivelMax}) | {efeito}";
    }

    public static readonly Item[] Todos = {
        new Item("foco_marcial", "Foco marcial", "+5% crítico por nível em ataques corpo a corpo consecutivos",
            (j, nv) => j.nivelFocoMarcial += nv,
            (j, nv) => j.nivelFocoMarcial = Math.Max(0, j.nivelFocoMarcial - nv),
            RaridadeItem.Comum, 10),
        new Item("anel_vampirico", "Anel vampírico", "+5% roubo de vida por nível", (j, nv) => j.roubo += .05f * nv, (j, nv) => j.roubo = Mathf.Max(0f, j.roubo - .05f * nv), RaridadeItem.Comum, 10),
        new Item("olho_falcao", "Olho de falcão", "+8% crítico por nível", (j, nv) => j.crit += .08f * nv, (j, nv) => j.crit = Mathf.Max(0f, j.crit - .08f * nv), RaridadeItem.Comum, 10),
        new Item("botas_aladas", "Botas aladas", "+10% velocidade por nível", (j, nv) => j.velocidade *= Mathf.Pow(1.1f, nv), (j, nv) => j.velocidade /= Mathf.Pow(1.1f, nv), RaridadeItem.Comum, 10),
        new Item("coracao_pedra", "Coração de pedra", "+30 vida máxima por nível", (j, nv) => { j.vidaMax += 30f * nv; j.vida = Mathf.Min(j.vidaMax, j.vida + 30f * nv); }, (j, nv) => { j.vidaMax = Mathf.Max(1f, j.vidaMax - 30f * nv); j.vida = Mathf.Min(j.vida, j.vidaMax); }, RaridadeItem.Comum, 10),
        new Item("pena_vento", "Pena do vento", "dash recarrega 25% mais rápido por nível", (j, nv) => j.recargaDash *= Mathf.Pow(.75f, nv), (j, nv) => j.recargaDash /= Mathf.Pow(.75f, nv), RaridadeItem.Comum, 10),
        new Item("trevo_dourado", "Trevo dourado", "+1x ouro por nível", (j, nv) => j.ouro += nv, (j, nv) => j.ouro = Math.Max(1, j.ouro - nv), RaridadeItem.Raro, 10),
        new Item("brasa_eterna", "Brasa eterna", "+12% dano por nível", (j, nv) => j.bonus += .12f * nv, (j, nv) => j.bonus = Mathf.Max(0f, j.bonus - .12f * nv), RaridadeItem.Raro, 10),
        new Item("ampulheta_arcana", "Ampulheta arcana", "+1.5 regen de energia/s por nível", (j, nv) => j.regenEnergiaExtra += 1.5f * nv, (j, nv) => j.regenEnergiaExtra = Mathf.Max(0f, j.regenEnergiaExtra - 1.5f * nv), RaridadeItem.Raro, 10),
        new Item("selo_cronomante", "Selo do cronomante", "-8% recarga de habilidades por nível", (j, nv) => j.reducaoRecargaHabilidades = Mathf.Min(.75f, j.reducaoRecargaHabilidades + .08f * nv), (j, nv) => j.reducaoRecargaHabilidades = Mathf.Max(0f, j.reducaoRecargaHabilidades - .08f * nv), RaridadeItem.Epico, 10),
        new Item("colar_fogo_farduo", "Colar fogo fárduo", "a cada 2s dispara projéteis de fogo aleatórios", (j, nv) => j.nivelColarFogoFarduo += nv, (j, nv) => j.nivelColarFogoFarduo = Math.Max(0, j.nivelColarFogoFarduo - nv), RaridadeItem.Epico, 10),
        new Item("meteoro_sem_bencao", "Meteoro sem bênção", "a cada 5s cai meteoro aleatório (concussão)", (j, nv) => j.nivelMeteoroSemBencao += nv, (j, nv) => j.nivelMeteoroSemBencao = Math.Max(0, j.nivelMeteoroSemBencao - nv), RaridadeItem.Lendario, 10),
        new Item("amuleto_vital", "Amuleto vital", "cura 0.25/s + 0.05/s por nível (máx Nv.10)", (j, nv) => j.nivelAmuletoVital += nv, (j, nv) => j.nivelAmuletoVital = Math.Max(0, j.nivelAmuletoVital - nv), RaridadeItem.Raro, 10),
    };

    public static Item Sortear() => Todos[UnityEngine.Random.Range(0, Todos.Length)];
}