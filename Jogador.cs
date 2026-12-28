using System;
using System.Collections.Generic;
using UnityEngine;

public class Jogador : MonoBehaviour
{
    public const int MAX_ITENS = 4;

    public class SlotItem
    {
        public Item item;
        public int nivel;
        public SlotItem(Item item, int nivel) { this.item = item; this.nivel = nivel; }
    }

    public readonly List<SlotItem> itensEquipados = new List<SlotItem>();
    public List<Item> itensColetados
    {
        get
        {
            var lista = new List<Item>();
            foreach (var s in itensEquipados) if (s?.item != null) lista.Add(s.item);
            return lista;
        }
    }

    Jogo jogo; Classe c; Camera cam; CharacterController cc;

    public int[] pontos = new int[5];
    public float vida, vidaMax, energia, energiaMax = 100f, velocidade = 10.5f, roubo, defesa = 1, bonus, crit, cadencia, recargaDash = .85f, angulo = 60;
    public bool perfura, sagrado, tentaculo, veu;
    public int ouro = 1; public float armadilha = .2f, caos, regen, fraquezaNecro = 1, invisivelAte;
    public Arma armaAtual; public Armadura armaduraAtual;
    public Habilidade[] slots = new Habilidade[3];
    float[] recargasSlots = new float[3];

    // Extras de itens / equipamentos / tentáculo / regras de atributos
    public float regenEnergiaExtra;
    public float reducaoRecargaHabilidades;
    public int nivelColarFogoFarduo;
    public int nivelMeteoroSemBencao;
    public int nivelAmuletoVital;
    public int nivelFocoMarcial;
    public int comboCorpoACorpo;
    public float bonusVelocidadeDashArmadura;
    public float bonusDanoTentaculo;
    public float bonusAlcanceTentaculo;
    public float bonusCuraTentaculo;

    public float imbuirGeloAte;
    public bool ImbuirGeloAtivo => Time.time < imbuirGeloAte;

    public float lentidaoAte;
    public float multVelocidadeLentidao = 1f;

    float proximoFogoFarduo, proximoMeteoro, proximoEspinhosArmadura;
    float escudoAte, escudoMult = 1f, auraUrsoAte, adoracaoAte, adoracaoRaio, proximoTentaculo, proximoVeu, proximoAtaque, proximoDash, fimDash;

    public bool Magico => c != null && c.nome == "Mago";
    public bool EhClerigo => c != null && c.nome == "Clérigo";
    public float MultVentoCaos => (Time.time < espiritoAguiaAte ? 1.35f : 1f) + caos * .4f;
    public bool RaizesAtivas => Time.time < raizesAte;

    float venenoPorSeg, venenoAte, tickVeneno;
    public bool Envenenado => Time.time < venenoAte;
    public float TempoVenenoRestante => Mathf.Max(0f, venenoAte - Time.time);
    public void AplicarVeneno(float dps, float duracao) { venenoPorSeg = Mathf.Max(venenoPorSeg, dps); venenoAte = Mathf.Max(venenoAte, Time.time + duracao); }

    public int projeteisExtras;
    public float danoGeloArma;
    public bool berserkAtivo;
    public int fanaticoNivel;
    public float bonusFuriosoAcumulado, furiosoAte, furiaArdenteAte, furiaArdenteTick;
    float furiaAte, multDefesaFuria = 1f;
    bool furiaAtiva;
    public float bonusEspadaDano, bonusVelocidadeCorpo, chanceEmendaGiratoria, bonusCritAlabarda;
    public bool proximoGolpePosRoll;
    public float venenoAtaqueAte, chanceVenenoExtra, bonusSangueVeneno, bombaFumacaAte;
    public bool bombaFumacaAtiva => Time.time < bombaFumacaAte;
    public Vector3 centroBombaFumaca;
    public float raizesAte, arvoreVidaAte, proximoMaca, espiritoAguiaAte;
    public float danoDeificoArma;
    public bool ganhoMagiaPorCura;
    public float bonusMagiaRecuperaVida, golpeEletricoChance, curaExtraPct, danoNecroticoArma, chanceEspiritoBenevolente = .3f;

    readonly Dictionary<string, int> niveisCartas = new Dictionary<string, int>();
    public int NivelCarta(string k) => niveisCartas.TryGetValue(k, out int v) ? v : 0;
    public void SubirNivelCarta(string k, int maxNv) => niveisCartas[k] = Mathf.Min(maxNv, NivelCarta(k) + 1);
    public bool JaTemHabilidade(string nome) { foreach (var h in slots) if (h != null && h.nome == nome) return true; return false; }

    public int NivelItem(string id)
    {
        foreach (var s in itensEquipados) if (s != null && s.item != null && s.item.id == id) return s.nivel;
        return 0;
    }

    public bool PodePegarItem(Item it = null)
    {
        if (it == null) return false;
        var existente = itensEquipados.Find(s => s.item.id == it.id);
        if (existente != null) return existente.nivel < it.nivelMax;
        return itensEquipados.Count < MAX_ITENS;
    }

    public bool ColetarItem(Item it)
    {
        if (it == null) return false;
        var existente = itensEquipados.Find(s => s.item.id == it.id);
        if (existente != null)
        {
            if (existente.nivel >= it.nivelMax) return false;
            existente.nivel++;
            it.aplicarPorNivel?.Invoke(this, 1);
            return true;
        }
        if (itensEquipados.Count >= MAX_ITENS) return false;
        itensEquipados.Add(new SlotItem(it, 1));
        it.aplicarPorNivel?.Invoke(this, 1);
        return true;
    }

    public bool SubstituirItem(int indiceSlot, Item novoItem)
    {
        if (novoItem == null || indiceSlot < 0 || indiceSlot >= itensEquipados.Count) return false;
        var antigo = itensEquipados[indiceSlot];
        if (antigo != null && antigo.item != null)
        {
            antigo.item.removerPorNivel?.Invoke(this, antigo.nivel);
            antigo.nivel = 0;
        }
        itensEquipados[indiceSlot] = new SlotItem(novoItem, 1);
        novoItem.aplicarPorNivel?.Invoke(this, 1);
        return true;
    }

    float CalcularEnergiaMax() => (60f + (pontos[3] + pontos[4]) * 1.5f) * .9f;

    public void SubirAtributo(int idx, int qtd)
    {
        pontos[idx] = Mathf.Min(50, pontos[idx] + qtd);
        energiaMax = CalcularEnergiaMax();
        energia = Mathf.Min(energiaMax, energia + 10f);
    }

    public bool AdicionarHabilidade(Habilidade h) { for (int i = 0; i < 3; i++) if (slots[i] == null) { slots[i] = h; recargasSlots[i] = 0; return true; } return false; }
    public void SubstituirHabilidade(int idx, Habilidade h)
    {
        if (idx < 0 || idx >= 3 || h == null) return;
        if (slots[idx] != null) niveisCartas.Remove(slots[idx].nome.Replace(" ", ""));
        slots[idx] = h; recargasSlots[idx] = 0f;
    }

    public void AtualizarImbuirGelo() { danoGeloArma = 5f + Mathf.Max(pontos[3], pontos[4]) + NivelCarta("ImbuirGelo") * 2f; }

    public void AtivarImbuirGelo()
    {
        int nv = Mathf.Max(1, NivelCarta("ImbuirGelo"));
        danoGeloArma = 5f + Mathf.Max(pontos[3], pontos[4]) + nv * 2f;
        imbuirGeloAte = Time.time + 8f + nv * 1.5f;
        OndaChao.Criar(transform.position, 2.2f, new Color(.35f, .85f, 1f, .45f), .4f, transform);
    }

    public void AplicarLentidao(float mult, float duracao)
    {
        multVelocidadeLentidao = Mathf.Min(multVelocidadeLentidao, Mathf.Clamp(mult, 0.25f, 1f));
        lentidaoAte = Mathf.Max(lentidaoAte, Time.time + duracao);
    }

    public void DrenarEnergia(float minValor, float maxValor)
    {
        float drenagem = UnityEngine.Random.Range(minValor, maxValor);
        energia = Mathf.Max(0f, energia - drenagem);
    }

    public void AtualizarDeificoArma() { danoDeificoArma = 3f + pontos[4] + NivelCarta("Consagracao") * 2f; }
    public void AtualizarDominioTumbas() { danoNecroticoArma = 3f + Mathf.Max(pontos[3], pontos[4]) + NivelCarta("DominioTumbas") * 2f; }

    public void InvocarBuracoNegro()
    {
        int nv = Mathf.Clamp(NivelCarta("BuracoNegro") + 1, 1, 10);
        float duracao = 1.5f + (nv - 1) * 2f;
        float escala = 1f + (nv - 1) * .03f;
        Vector3 pos = transform.position + transform.forward * 4f;
        var g = OndaChao.Criar(pos, 3.6f * escala, new Color(.18f, .05f, .35f, .7f), duracao);
        g.AddComponent<BuracoNegroCaotico>().Criar(jogo, this, pos, 3.6f * escala, duracao, nv);
    }

    public void AtirarPedrasRicocheteantes()
    {
        int qtd = 4 + NivelCarta("PedrasRicochete") * 2;
        for (int i = 0; i < qtd; i++)
        {
            float ang = (i - (qtd - 1) * .5f) * 18f;
            Vector3 dir = Quaternion.Euler(0, ang, 0) * transform.forward;
            var g = Jogo.Forma(PrimitiveType.Cube, transform.position + dir * .8f, Vector3.one * .35f, new Color(.55f, .55f, .6f), null);
            g.AddComponent<PedraRicocheteante>().Criar(jogo, this, dir, 16f, 3f + pontos[3] * .2f, 1f);
        }
    }

    public void DispararFortuna()
    {
        if (jogo == null) return;
        int nv = Mathf.Clamp(NivelCarta("DisparoFortuna") + 1, 1, 10);
        int moedasAtuais = jogo.ObterMoedas();
        float pctConsumo = Mathf.Min(.5f, .05f * nv);
        int gasto = Mathf.FloorToInt(moedasAtuais * pctConsumo);
        if (gasto > 0) jogo.ConsumirMoedas(gasto);

        float dano = gasto * .6f + nv * 5f;
        Vector3 dir = transform.forward;
        var g = Jogo.Forma(PrimitiveType.Sphere, transform.position + dir * .9f, Vector3.one * .65f, new Color(1f, .82f, .1f), null);
        g.AddComponent<ProjetilMagicoEspecial>().Criar(jogo, this, dir, 20f, dano, 26f, true, 1.2f, 0f, TipoDano.Normal);
    }

    public void LancarBolaDeFogo()
    {
        float dano = 14f + pontos[3] * 1.4f + NivelCarta("BolaFogo") * 6f;
        var g = Jogo.Forma(PrimitiveType.Sphere, transform.position + transform.forward, Vector3.one * .95f, new Color(1f, .4f, .05f), null);
        g.AddComponent<ProjetilMagicoEspecial>().Criar(jogo, this, transform.forward, 16f, dano, 22f, false, 2.2f, 0f, TipoDano.Fogo);
    }

    public void ColocarFocoIgneo()
    {
        float dano = 16f + pontos[3] * 1.2f + NivelCarta("FocoIgneo") * 5f;
        for (int i = 0; i < 3; i++)
        {
            Vector3 p = transform.position + Quaternion.Euler(0, i * 120f, 0) * transform.forward * 3.5f;
            var g = OndaChao.Criar(p, 2.4f, new Color(1f, .35f, .05f, .35f), 10f);
            g.AddComponent<CirculoFocoIgneo>().Criar(jogo, this, dano, 2.4f, 10f);
        }
    }

    public void LancarDisparoEstelar()
    {
        float dano = 12f + pontos[3] * 1.1f;
        var g = Jogo.Forma(PrimitiveType.Cube, transform.position + transform.forward, new Vector3(.25f, .25f, 1.2f), new Color(.5f, .85f, 1f), null);
        g.transform.forward = transform.forward;
        g.AddComponent<ProjetilMagicoEspecial>().Criar(jogo, this, transform.forward, 20f, dano, 28f, true, 1.1f, 0f, TipoDano.Normal);

        if (UnityEngine.Random.value < .45f)
        {
            int extras = UnityEngine.Random.Range(2, 4);
            for (int k = 0; k < extras; k++)
            {
                Vector3 dir = Quaternion.Euler(0, (k - (extras - 1) * .5f) * 14f, 0) * transform.forward;
                var g2 = Jogo.Forma(PrimitiveType.Cube, transform.position + dir, new Vector3(.2f, .2f, 1f), new Color(.7f, .95f, 1f), null);
                g2.transform.forward = dir;
                g2.AddComponent<ProjetilMagicoEspecial>().Criar(jogo, this, dir, 18f, dano * .75f, 26f, true, .95f, 0f, TipoDano.Normal);
            }
        }
    }

    public void LancarOndaChoque()
    {
        float dano = 11f + pontos[3] * 1.0f;
        var g = Jogo.Forma(PrimitiveType.Cube, transform.position + transform.forward, new Vector3(.4f, .4f, 1.6f), new Color(.3f, .85f, 1f), null);
        g.transform.forward = transform.forward;
        g.AddComponent<ProjetilMagicoEspecial>().Criar(jogo, this, transform.forward, 15f, dano, 32f, true, 1.2f, .55f, TipoDano.Eletrico);
    }

    public void RegistrarAbateFanatico()
    {
        if (c == null || c.nome != "Bruto" || fanaticoNivel <= 0) return;
        float pct = fanaticoNivel * .01f;
        vidaMax *= 1f + pct; Curar(vidaMax * pct);
    }

    public void AtivarFuria(float duracao)
    {
        if (!furiaAtiva)
        {
            furiaAtiva = true;
            bonus += .35f;
            multDefesaFuria = 1.2f;
            defesa *= multDefesaFuria;
        }
        furiaAte = Mathf.Max(furiaAte, Time.time + duracao);
        OndaChao.Criar(transform.position, 2.2f, new Color(1f, .2f, .1f, .45f), duracao, transform);
    }

    public void AtivarFurioso(float dur) { furiosoAte = Time.time + dur; bonusFuriosoAcumulado = 0f; OndaChao.Criar(transform.position, 2.1f, new Color(1f, .25f, .1f, .35f), dur, transform); }
    public void AtivarFuriaArdente(float dur) { furiaArdenteAte = Time.time + dur; crit += .25f; OndaChao.Criar(transform.position, 2.0f, new Color(1f, .45f, 0f, .4f), dur, transform); }

    public void FintarAtaque()
    {
        OndaChao.Criar(transform.position + transform.forward * 1.4f, 2.2f, new Color(1f, .9f, .4f, .4f), .2f);
        foreach (var i in jogo.inimigos.ToArray())
            if (Vector3.Distance(transform.position, i.transform.position) <= armaAtual.alcance + 1.2f)
                i.Ferir(armaAtual.dano * 1.4f + pontos[0], true, true, TipoDano.Normal);
    }

    public void ArremessarAdagas()
    {
        int qtd = 3 + NivelCarta("ArremessarAdagas");
        for (int k = 0; k < qtd; k++)
        {
            Vector3 dir = Quaternion.Euler(0, (k - (qtd - 1) * .5f) * 14f, 0) * transform.forward;
            var g = Jogo.Forma(PrimitiveType.Cube, transform.position + dir, new Vector3(.15f, .15f, .8f), Color.gray, null);
            g.transform.forward = dir;
            g.AddComponent<ProjetilMagicoEspecial>().Criar(jogo, this, dir, 15f, 2f + pontos[1], 24f, false, .75f, 0f, TipoDano.Normal);
        }
    }

    public void AtivarVenenoArmas(float dur) { venenoAtaqueAte = Time.time + dur; chanceVenenoExtra = Mathf.Max(chanceVenenoExtra, .4f); }
    public void LancarBombaFumaca(float dur) { centroBombaFumaca = transform.position; bombaFumacaAte = Time.time + dur; OndaChao.Criar(centroBombaFumaca, 4.5f, new Color(.35f, .35f, .35f, .55f), dur); }

    public void MagiaDoVento()
    {
        int qtd = 3 + pontos[4];
        for (int i = 0; i < qtd; i++)
        {
            Vector3 dir = new Vector3(UnityEngine.Random.Range(-1f, 1f), 0, UnityEngine.Random.Range(-1f, 1f)).normalized;
            Jogo.Forma(PrimitiveType.Sphere, transform.position + dir, Vector3.one * .55f, new Color(.7f, .95f, 1f), null)
                .AddComponent<BolaVentoQuicante>().Criar(jogo, this, dir, 20f, 10f + pontos[4] * .9f);
        }
    }

    public void InvocarRaizes(float dur) { raizesAte = Time.time + dur; OndaChao.Criar(transform.position, 4.8f, new Color(.25f, .65f, .2f, .4f), dur); }
    public void AtivarArvoreVida(float dur) { arvoreVidaAte = Time.time + dur; proximoMaca = Time.time + .6f; OndaChao.Criar(transform.position, 2.5f, new Color(.3f, .9f, .35f, .25f), dur, transform); }
    public void AtivarEspiritoAguia(float dur) { espiritoAguiaAte = Time.time + dur; OndaChao.Criar(transform.position, 1.5f, new Color(.8f, .95f, 1f, .3f), dur, transform); }

    public void LancarLancaDeifica()
    {
        float d = 10f + pontos[4];
        var g = Jogo.Forma(PrimitiveType.Cube, transform.position + transform.forward, new Vector3(.2f, .2f, 1.3f), Color.yellow, null);
        g.transform.forward = transform.forward; g.AddComponent<LancaDeificaRetorno>().Criar(jogo, this, transform.forward, 13f, d);
        if (Nota.Letra(pontos[4]) == 'A' || Nota.Letra(pontos[4]) == 'S')
            for (int i = 0; i < 5; i++)
            {
                Vector3 dir = Quaternion.Euler(0, i * 72f, 0) * transform.forward;
                var g2 = Jogo.Forma(PrimitiveType.Cube, transform.position + dir, new Vector3(.2f, .2f, 1.2f), Color.yellow, null);
                g2.transform.forward = dir; g2.AddComponent<LancaDeificaRetorno>().Criar(jogo, this, dir, 11f, d * .8f);
            }
    }

    public void FogareuSagrado()
    {
        Vector3 p = transform.position + transform.forward * 2.5f;
        OndaChao.Criar(p, 3.2f, new Color(1f, .5f, .1f, .55f), .35f);
        foreach (var i in jogo.inimigos.ToArray())
            if (Vector3.Distance(p, i.transform.position) <= 3.2f)
                i.Ferir((2f + pontos[4] + pontos[3]) * (i.mortoVivo ? 1.1f : 1f), RaizesAtivas, false, TipoDano.Fogo);
    }

    public void Criar(Jogo j, Classe classe, Camera camera)
    {
        jogo = j; c = classe; cam = camera;
        DestroyImmediate(GetComponent<Collider>());
        cc = gameObject.AddComponent<CharacterController>();
        cc.height = 2f; cc.radius = .45f; cc.skinWidth = .08f; cc.stepOffset = .35f; cc.center = Vector3.zero;
        for (int i = 0; i < 5; i++) pontos[i] = Nota.Pontos(c.atributos[i]);
        vida = vidaMax = 100 + pontos[2] * 4;
        energiaMax = CalcularEnergiaMax();
        energia = energiaMax;
        armaAtual = new Arma(c.arma, c.escala, c.dano, c.alcance, c.recarga, c.distancia, c.crit, c.sagrado);
        crit = c.crit; cadencia = c.recarga; sagrado = c.sagrado;
        if (c.nome == "Guerreiro") defesa = .85f;
        slots = Habilidade.Iniciais(c.nome);
        var arma = Jogo.Forma(PrimitiveType.Cube, new Vector3(.5f, 0, .5f), new Vector3(.15f, .15f, 1.2f), Color.gray, null);
        DestroyImmediate(arma.GetComponent<Collider>()); arma.transform.SetParent(transform, false);
    }

    public void EquiparArma(Arma a)
    {
        armaAtual = a;
        crit = a.crit;
        cadencia = a.recarga;
        sagrado = sagrado || a.sagrado;
        comboCorpoACorpo = 0;
    }

    public void EquiparArmadura(Armadura ar)
    {
        if (armaduraAtual != null)
        {
            defesa /= armaduraAtual.multDefesa;
            vidaMax -= armaduraAtual.bonusVida;
            velocidade /= armaduraAtual.multVelocidade;
        }
        armaduraAtual = ar;
        float defAjustada = ar.multDefesa;
        bonusVelocidadeDashArmadura = ar.bonusDash;

        if (ar.usaDuplaConDes)
        {
            float duplo = RegrasAtributos.CalcularBonusDuploConDes(this, ar.exigCon, ar.exigDes);
            defAjustada = Mathf.Clamp(defAjustada - duplo * 0.02f, 0.35f, 1.25f);
        }
        else if (ar.leve)
        {
            RegrasAtributos.CalcularBonusDestrezaLeve(this, ar.exigDes, ar.bonusDash, out float bDef, out float bDash);
            defAjustada = Mathf.Clamp(defAjustada - bDef * 0.02f, 0.4f, 1.2f);
            bonusVelocidadeDashArmadura += bDash;
        }
        else
        {
            float bonusForcaVel = RegrasAtributos.CalcularBonusVelocidadeForca(this, ar.exigForca);
            velocidade += bonusForcaVel * 0.25f;
            float protecaoFinal = RegrasAtributos.CalcularBonusDefesaConstituicao(this, ar.exigCon, (1f - defAjustada) * 30f);
            defAjustada = Mathf.Clamp(1f - protecaoFinal / 30f, 0.35f, 1.2f);
        }

        defesa *= defAjustada;
        vidaMax += ar.bonusVida;
        vida = Mathf.Min(vidaMax, vida + ar.bonusVida);
        velocidade *= ar.multVelocidade;
    }

    public void Teleportar(Vector3 p)
    {
        if (!cc) cc = GetComponent<CharacterController>();
        if (!cc) return;
        cc.enabled = false;
        transform.position = new Vector3(p.x, Mathf.Max(p.y, 1.15f), p.z);
        cc.enabled = true;
    }

    public void Curar(float v)
    {
        float mult = 1f + curaExtraPct + pontos[4] * .005f;
        vida = Mathf.Min(vidaMax, vida + v * mult);
        if (EhClerigo && ganhoMagiaPorCura) bonusMagiaRecuperaVida = Mathf.Min(.6f, bonusMagiaRecuperaVida + .02f);
    }

    public void Ferir(float d, bool necrotico = false)
    {
        if (Time.time <= fimDash) return;
        float multEsc = Time.time < escudoAte ? escudoMult : 1f;
        float multUrso = Time.time < auraUrsoAte ? .8f : 1f;
        float danoTomado = d * defesa * multEsc * multUrso * (necrotico ? fraquezaNecro : 1);
        vida -= danoTomado;
        if (c != null && c.nome == "Bruto" && Time.time < furiosoAte) bonusFuriosoAcumulado += .03f + pontos[0] * .01f + danoTomado * .005f;
        (GetComponent<FlashDano>() ?? gameObject.AddComponent<FlashDano>()).Piscar(Color.red, .12f);
    }

    void LateUpdate() { if (cam) cam.transform.position = transform.position - cam.transform.forward * 30; }

    void Update()
    {
        if (!jogo.Ativo) return;
        if (Time.time >= lentidaoAte) multVelocidadeLentidao = 1f;

        float regenTotal = regen;
        if (nivelAmuletoVital > 0)
        {
            int nvAmuleto = Mathf.Min(10, nivelAmuletoVital);
            regenTotal += .25f + .05f * nvAmuleto;
        }
        Curar(regenTotal * Time.deltaTime);

        float taxaEnergia = (Magico ? 3f : 2f) + regenEnergiaExtra;
        energia = Mathf.Min(energiaMax, energia + taxaEnergia * Time.deltaTime);

        if (furiaAtiva && Time.time >= furiaAte)
        {
            furiaAtiva = false;
            bonus = Mathf.Max(0f, bonus - .35f);
            if (multDefesaFuria != 1f) { defesa /= multDefesaFuria; multDefesaFuria = 1f; }
        }

        if (armaduraAtual != null && armaduraAtual.danoEspinhos > 0f && Time.time >= proximoEspinhosArmadura)
        {
            proximoEspinhosArmadura = Time.time + .8f;
            foreach (var ini in jogo.inimigos.ToArray())
            {
                if (!ini) continue;
                var diff = ini.transform.position - transform.position; diff.y = 0;
                if (diff.magnitude <= 3.2f) ini.Ferir(armaduraAtual.danoEspinhos, false, false, TipoDano.Normal);
            }
        }

        if (nivelColarFogoFarduo > 0 && Time.time >= proximoFogoFarduo)
        {
            proximoFogoFarduo = Time.time + 2f;
            int qtd = Mathf.Clamp(nivelColarFogoFarduo, 1, 5);
            for (int i = 0; i < qtd; i++)
            {
                Vector3 dir = new Vector3(UnityEngine.Random.Range(-1f, 1f), 0, UnityEngine.Random.Range(-1f, 1f)).normalized;
                var g = Jogo.Forma(PrimitiveType.Sphere, transform.position + dir * .9f, Vector3.one * .45f, new Color(1f, .35f, .05f), null);
                g.AddComponent<ProjetilMagicoEspecial>().Criar(jogo, this, dir, 14f, 8f + nivelColarFogoFarduo * 2.5f, 19f, false, .9f, 0f, TipoDano.Fogo);
            }
        }

        if (nivelMeteoroSemBencao > 0 && Time.time >= proximoMeteoro)
        {
            proximoMeteoro = Time.time + 5f;
            Vector3 alvoMeteoro = transform.position + new Vector3(UnityEngine.Random.Range(-10f, 10f), 0, UnityEngine.Random.Range(-10f, 10f));
            float raio = 3.2f;
            float danoConcussao = 24f + nivelMeteoroSemBencao * 8f;
            OndaChao.Criar(alvoMeteoro, raio, new Color(.9f, .45f, .15f, .6f), .45f);
            foreach (var ini in jogo.inimigos.ToArray())
            {
                if (!ini) continue;
                var diff = ini.transform.position - alvoMeteoro; diff.y = 0;
                if (diff.magnitude <= raio)
                {
                    ini.Ferir(danoConcussao, true, true, TipoDano.Normal);
                    ini.Paralisar(.8f);
                }
            }
        }

        if (Envenenado && Time.time >= tickVeneno)
        {
            tickVeneno = Time.time + .5f;
            vida -= venenoPorSeg * .5f;
            (GetComponent<FlashDano>() ?? gameObject.AddComponent<FlashDano>()).Piscar(new Color(.4f, 1f, .2f), .08f);
            OndaChao.Criar(transform.position, .95f, new Color(.35f, 1f, .2f, .35f), .22f, transform);
        }
        if (Time.time < furiaArdenteAte && Time.time >= furiaArdenteTick) { furiaArdenteTick = Time.time + .65f; vida -= 2.2f; }

        if (Time.time < arvoreVidaAte && Time.time >= proximoMaca)
        {
            proximoMaca = Time.time + 2.4f;
            Vector3 offset = new Vector3(UnityEngine.Random.Range(-3.2f, 3.2f), 4.2f, UnityEngine.Random.Range(-3.2f, 3.2f));
            var maca = Jogo.Forma(PrimitiveType.Sphere, transform.position + offset, Vector3.one * .48f, new Color(.95f, .18f, .18f), null);
            maca.AddComponent<MacaCurativa>().Criar(this, 16f, 6f);
        }

        if (Input.GetKeyDown(KeyCode.Alpha1)) UsarSlot(0);
        if (Input.GetKeyDown(KeyCode.Alpha2)) UsarSlot(1);
        if (Input.GetKeyDown(KeyCode.Alpha3)) UsarSlot(2);
        if (tentaculo && Input.GetKeyDown(KeyCode.Q) && Time.time > proximoTentaculo)
            foreach (var i in jogo.inimigos.ToArray())
                if (Vector3.Distance(i.transform.position, transform.position) < 5f + bonusAlcanceTentaculo)
                {
                    proximoTentaculo = Time.time + 4f * (1f - reducaoRecargaHabilidades);
                    i.Ferir(20f + bonusDanoTentaculo, false);
                    Curar(12f + bonusCuraTentaculo);
                    break;
                }
        if (veu && Input.GetKeyDown(KeyCode.E) && Time.time > proximoVeu)
        {
            invisivelAte = Time.time + 3f;
            proximoVeu = Time.time + 12f * (1f - reducaoRecargaHabilidades);
        }

        var raioOlhar = cam.ScreenPointToRay(Input.mousePosition);
        if (new Plane(Vector3.up, transform.position).Raycast(raioOlhar, out float d))
        { var olhar = raioOlhar.GetPoint(d) - transform.position; olhar.y = 0; if (olhar.sqrMagnitude > .1f) transform.forward = olhar; }

        var mov = Quaternion.Euler(0, 45, 0) * new Vector3(Input.GetAxisRaw("Horizontal"), 0, Input.GetAxisRaw("Vertical")).normalized;
        bool estaEmDash = Time.time < fimDash;
        if (Input.GetKeyDown(KeyCode.Space) && Time.time > proximoDash)
        {
            fimDash = Time.time + .18f;
            proximoDash = Time.time + recargaDash;
            proximoGolpePosRoll = true;
            estaEmDash = true;
        }
        float velAtual = velocidade * (Time.time < espiritoAguiaAte ? 1.35f : 1f) * multVelocidadeLentidao;
        float multDash = estaEmDash ? (2.1f + bonusVelocidadeDashArmadura * 0.04f) : 1f;
        cc.Move(mov * velAtual * multDash * Time.deltaTime);

        float cad = cadencia * (!armaAtual.distancia ? Mathf.Max(.45f, 1f - bonusVelocidadeCorpo * .03f) : 1f);
        if (Input.GetMouseButton(0) && Time.time > proximoAtaque) { proximoAtaque = Time.time + cad; Atacar(); }
    }

    public void UsarSlot(int idx)
    {
        if (idx < 0 || idx >= 3 || slots[idx] == null || Time.time < recargasSlots[idx]) return;
        if (energia < slots[idx].custoEnergia) return;
        energia -= slots[idx].custoEnergia;
        float cdEfetivo = slots[idx].recarga * Mathf.Max(.2f, 1f - reducaoRecargaHabilidades);
        recargasSlots[idx] = Time.time + cdEfetivo;
        slots[idx].usar?.Invoke(this, jogo);
    }

    public string StatusSlots()
    {
        string s = "";
        for (int i = 0; i < 3; i++)
        {
            if (slots[i] == null) s += $"[{i + 1}] vazio  ";
            else { float cd = Mathf.Max(0, recargasSlots[i] - Time.time); s += cd > 0 ? $"[{i + 1}] {slots[i].nome} ({cd:0.0}s)  " : $"[{i + 1}] {slots[i].nome}({slots[i].custoEnergia:0}E)  "; }
        }
        return s;
    }

    public void AtivarEscudo(float dur, float red) { escudoAte = Time.time + dur; escudoMult = 1f - red; OndaChao.Criar(transform.position, 1.8f, new Color(.3f, .7f, 1f, .4f), dur, transform); }
    public void AtivarAuraUrso(float dur) { auraUrsoAte = Time.time + dur; OndaChao.Criar(transform.position, 2.2f, new Color(.6f, .4f, .1f, .4f), dur, transform); }
    public void AtivarAreaAdoracao(float dur, float r) { adoracaoAte = Time.time + dur; adoracaoRaio = r; }

    public void GolpeEspecial(float al, float ang, float mult)
    {

        OndaChao.Criar(transform.position, al, new Color(1f, .5f, .2f, .35f), .2f);
        foreach (var i in jogo.inimigos.ToArray())
        { var v = i.transform.position - transform.position; if (v.magnitude <= al && Vector3.Angle(transform.forward, v) <= ang * .5f) i.Ferir(armaAtual.dano * mult, mult > 1.2f); }    
    }

    void SpawnProjetilBasico(Vector3 dir, Color cor, float escala = .4f)
    {
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.001f) dir = transform.forward;
        dir.Normalize();
        Vector3 origem = new Vector3(transform.position.x, transform.position.y, transform.position.z) + dir * 0.9f;
        Jogo.Forma(PrimitiveType.Sphere, origem, Vector3.one * escala, cor, null)
            .AddComponent<Projetil>().Criar(jogo, this, dir, Mathf.Max(6f, armaAtual.alcance));
    }

    public void DisparadaRapida()
    {
        for (int k = -1; k <= 1; k++)
            SpawnProjetilBasico(Quaternion.Euler(0, k * 12f, 0) * transform.forward, Color.yellow, .35f);
    }

    public void TiroDuplo()
    {
        for (int k = -1; k <= 1; k += 2)
            SpawnProjetilBasico(Quaternion.Euler(0, k * 6f, 0) * transform.forward, Color.white, .35f);
    }

    void Atacar()
    {
        if (armaAtual.distancia)
        {
            comboCorpoACorpo = 0;

            if (armaAtual.atiraBolasVento)
            {
                float danoVento = 8f + RegrasAtributos.CalcularBonusEscalaArma(this, 4, 'C');
                Vector3 dirVento = transform.forward;
                Jogo.Forma(PrimitiveType.Sphere, transform.position + dirVento * .9f, Vector3.one * .55f, new Color(.7f, .95f, 1f), null)
                    .AddComponent<BolaVentoQuicante>().Criar(jogo, this, dirVento, Mathf.Max(10f, armaAtual.alcance), danoVento);
                return;
            }

            int total = 1 + (Magico ? projeteisExtras : 0);
            for (int k = 0; k < total; k++)
            {
                float ang = total == 1 ? 0f : (k - (total - 1) * .5f) * 9f;
                Vector3 dir = Quaternion.Euler(0, ang, 0) * transform.forward;
                SpawnProjetilBasico(dir, Color.yellow, .4f);
            }
            return;
        }

        OndaChao.Criar(transform.position + transform.forward * (armaAtual.alcance * .4f), armaAtual.alcance * .5f, new Color(1f, 1f, 1f, .18f), .12f);
        foreach (var i in jogo.inimigos.ToArray())
        { var v = i.transform.position - transform.position; if (v.magnitude <= armaAtual.alcance && Vector3.Angle(transform.forward, v) <= angulo) Acertar(i); }
    }

    public void Acertar(Inimigo i)
    {
        float escala = 0;
        for (int k = 0; k < 5; k++) escala += (Nota.Nivel(Nota.Pontos(armaAtual.escala[k])) / 6f) * (pontos[k] / 35f);
        float multUrso = Time.time < auraUrsoAte ? 1.25f : 1f;
        float faltaVida = 1f - Mathf.Clamp01(vida / Mathf.Max(1f, vidaMax));
        float berserk = berserkAtivo ? faltaVida * .8f : 0f;
        float extraArma = (!armaAtual.distancia && armaAtual.nome.ToLower().Contains("espada")) ? bonusEspadaDano : 0f;
        float extraMagia = Magico ? bonusMagiaRecuperaVida + (Nota.Letra(pontos[3]) == 'A' ? 5f : 0f) : 0f;
        float posRoll = proximoGolpePosRoll ? 1.1f : 1f; proximoGolpePosRoll = false;

        float bonusRegraArma = 0f;
        if (armaAtual.atributoExigidoIdx >= 0 && armaAtual.exigenciaAtributo != '-')
            bonusRegraArma = RegrasAtributos.CalcularBonusEscalaArma(this, armaAtual.atributoExigidoIdx, armaAtual.exigenciaAtributo);

        int notaDes = RegrasAtributos.NotaParaIndice(RegrasAtributos.IndiceParaNota(RegrasAtributos.NotaDoJogador(this, 1)));
        bool ehAdagaEnvenenada = armaAtual.nome == "Adaga envenenada";
        float bonusNotaSAdaga = (ehAdagaEnvenenada && notaDes >= 6) ? 6f : 0f;

        float d = (armaAtual.dano + extraArma + extraMagia + bonusRegraArma + bonusNotaSAdaga)
                  * (1 + escala + bonus + berserk + (Time.time < furiosoAte ? bonusFuriosoAcumulado : 0f))
                  * multUrso * posRoll;
        if (i.sangrandoAte > Time.time || i.envenenadoAte > Time.time) d *= 1f + bonusSangueVeneno;

        float critConsecutivo = (!armaAtual.distancia && nivelFocoMarcial > 0) ? comboCorpoACorpo * (.05f * nivelFocoMarcial) : 0f;
        float critEfetivo = crit + critConsecutivo + (!armaAtual.distancia && armaAtual.nome.ToLower().Contains("alabarda") ? bonusCritAlabarda : 0f);
        bool critico = UnityEngine.Random.value < critEfetivo;
        TipoDano tipo = Time.time < furiaArdenteAte ? TipoDano.Fogo : (danoDeificoArma > 0f ? TipoDano.Deifico : (danoNecroticoArma > 0f ? TipoDano.Necrotico : TipoDano.Normal));
        if (tipo == TipoDano.Fogo && RaizesAtivas) critico = true;

        if (critico) d *= Nota.Letra(pontos[4]) == 'S' ? 3f : 2f;
        if (c != null && c.nome == "Ladino" && critico) bonus += .01f;
        if (sagrado) d += i.mortoVivo ? 6 : 2;
        if (Time.time < adoracaoAte && Vector3.Distance(transform.position, i.transform.position) <= adoracaoRaio) d *= 1.2f;
        if (UnityEngine.Random.value < caos)
            switch (UnityEngine.Random.Range(0, 4)) { case 0: d *= 3f * MultVentoCaos; break; case 1: Curar(10); break; case 2: vida -= 5; break; default: d = 1; break; }

        Curar(d * roubo + (critico && EhClerigo && Nota.Letra(pontos[4]) == 'A' ? d * .05f : 0f));

        i.Ferir(d + danoDeificoArma + danoNecroticoArma, critico, false, tipo);
        if (ImbuirGeloAtivo && danoGeloArma > 0f) i.Ferir(danoGeloArma, false, false, TipoDano.Gelo);

        if (!armaAtual.distancia)
        {
            float forcaEmpurraoBase = 10.6f;
            float forcaEmpurrao = Mathf.Max(forcaEmpurraoBase, armaAtual.empurrao);
            if (i.chefe) forcaEmpurrao *= 0.25f;
            i.AplicarEmpurrao(i.transform.position - transform.position, forcaEmpurrao);
            comboCorpoACorpo++;

            if (armaAtual.chanceStagger > 0f && UnityEngine.Random.value < armaAtual.chanceStagger)
                i.AplicarStagger(.55f);

            if (i.chefe) forcaEmpurrao *= 0.25f; // chefes resistem mais ao recuo
            i.AplicarEmpurrao(i.transform.position - transform.position, forcaEmpurrao);

            if (critico && c != null && c.nome == "Ladino") i.AplicarSangramento(3f + pontos[1] * .2f, 3f);
            // ... restante do bloco
        }

        if (critico && EhClerigo && golpeEletricoChance > 0f && UnityEngine.Random.value < golpeEletricoChance)
        { i.Ferir(5f + pontos[4], false, false, TipoDano.Eletrico); i.Paralisar(1.2f); }
    }
}

public class BuracoNegroCaotico : MonoBehaviour
{
    Jogo jogo; Jogador dono; Vector3 centro; float raio, fim, proximoTick; int nivel;
    public void Criar(Jogo j, Jogador d, Vector3 pos, float r, float duracao, int nv)
    { jogo = j; dono = d; centro = pos; raio = r; fim = Time.time + duracao; nivel = nv; }

    void Update()
    {
        if (!jogo || !jogo.Ativo || Time.time >= fim) { Destroy(gameObject); return; }
        foreach (var ini in jogo.inimigos.ToArray())
        {
            if (!ini) continue;
            var dir = centro - ini.transform.position; dir.y = 0;
            float dist = dir.magnitude;
            if (dist <= raio * 1.6f && dist > .2f)
                ini.transform.position += dir.normalized * (6.5f + nivel * .4f) * Time.deltaTime;
        }
        if (Time.time >= proximoTick)
        {
            proximoTick = Time.time + .4f;
            foreach (var ini in jogo.inimigos.ToArray())
            {
                if (!ini) continue;
                var diff = ini.transform.position - centro; diff.y = 0;
                if (diff.magnitude <= raio)
                {
                    float danoCaotico = UnityEngine.Random.Range(10f, 50f);
                    ini.Ferir(danoCaotico, true, true, TipoDano.Normal);
                }
            }
        }
    }
}

public class PedraRicocheteante : MonoBehaviour
{
    Jogo jogo; Jogador dono; Vector3 dir; float vel, dano, fim;
    readonly HashSet<Inimigo> atingidos = new HashSet<Inimigo>();
    public void Criar(Jogo j, Jogador d, Vector3 direcao, float velocidade, float danoBase, float duracao)
    { jogo = j; dono = d; dir = direcao.normalized; vel = velocidade; dano = danoBase; fim = Time.time + duracao; Destroy(GetComponent<Collider>()); }

    float distanciaPercorrida;

    void Update()
    {
        if (!jogo || !jogo.Ativo || Time.time >= fim) { Destroy(gameObject); return; }
        float passo = vel * Time.deltaTime;
        distanciaPercorrida += passo;
        Vector3 prox = transform.position + dir * passo;
        if (distanciaPercorrida > 0.6f && !jogo.Livre(prox))
        {
            dir = Vector3.Reflect(dir, new Vector3(UnityEngine.Random.Range(-1f, 1f), 0, UnityEngine.Random.Range(-1f, 1f)).normalized);
            dir.y = 0f; dir.Normalize();
            atingidos.Clear();
            prox = transform.position + dir * passo;
        }
        transform.position = prox;
        foreach (var ini in jogo.inimigos.ToArray())
        {
            if (!ini || !atingidos.Add(ini)) continue;
            var diff = ini.transform.position - transform.position; diff.y = 0;
            float raio = ini.chefe ? Projetil.RaioAcertoChefe : Projetil.RaioAcerto;
            if (diff.magnitude <= raio) ini.Ferir(dano, false, false, TipoDano.Normal);
        }
    }
}