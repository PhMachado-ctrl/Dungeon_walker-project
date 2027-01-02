using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class Jogador : MonoBehaviour
{
    public const int MAX_ITENS = 2;
    public const int MAX_PASSIVAS_ENTIDADE = 3;

    public class ItemEquipado
    {
        public Item item;
        public int nivel;
        public ItemEquipado(Item it, int nv = 1) { item = it; nivel = nv; }
    }

    public Jogo jogo;
    public Classe classe;
    Camera cam;

    //ANIMATIONS hash
    Animator anim;
    static readonly int HashVelocidade = Animator.StringToHash("Velocidade");
    static readonly int HashSlashAttack = Animator.StringToHash("SlashAttack");

    public int[] pontos = new int[5]; // FOR, DES, CON, MEN, SAB
    public float vida, vidaMax = 100f;
    public float energia, energiaMax = 100f;
    public float defesa = 1f, multDano = 1f, crit = .1f, cadencia = .5f, regen = 0f;
    public float rouboVida = 0f, armadilha = 0f, caos = 0f, fraquezaNecrotica = 1f;
    public int ouro = 1;
    public bool perfura, sagrado, tentaculo, veu, entidadeAbstrato;
    public bool EhClerigo => classe != null && classe.nome == "Clérigo";
    public bool Magico => classe != null && (classe.nome == "Mago" || classe.nome == "Clérigo" || classe.nome == "Shaman" || classe.nome == "Missionário");

    public Arma armaAtual;
    public Armadura armaduraAtual;
    public readonly List<ItemEquipado> itensEquipados = new List<ItemEquipado>();
    public readonly List<Carta> passivasEntidade = new List<Carta>();
    public readonly Habilidade[] slots = new Habilidade[3];
    public readonly float[] recargasSlot = new float[3];
    public float RecargaSlotRestante(int idx) => (idx >= 0 && idx < recargasSlot.Length) ? Mathf.Max(0f, recargasSlot[idx] - Time.time) : 0f;

    public void AtivarSlotPorUI(int idx)
    {
        if (idx < 0 || idx >= slots.Length || slots[idx] == null || Time.time < recargasSlot[idx] || !jogo || !jogo.Ativo) return;
        float custo = slots[idx].custoEnergia;
        if (energia >= custo)
        {
            energia -= custo;
            recargasSlot[idx] = Time.time + slots[idx].recarga;
            slots[idx].usar?.Invoke(this, jogo);
        }
    }
    readonly Dictionary<string, int> niveisCartas = new Dictionary<string, int>();
    float proximoGato;
    float proximoColarFogo;

    // Poções de cura (tecla F)
    public int pocoesCura = 3;
    public int maxPocoesCura = 5;
    public float curaPocao = 30f;
    public float recargaPocao = 1.5f;
    float proximaPocao;
    public float RecargaPocaoRestante => Mathf.Max(0f, proximaPocao - Time.time);

    // Munição e recarga
    public int municaoAtual;
    public bool recarregando;
    public float fimRecarga;

    // Status e temporizadores
    public float invisivelAte, escudoArcanoAte, auraUrsoAte, adoracaoAte;
    public float furiaAte, furiosoAte, furiaArdenteAte, poseBatalhaAte;
    public float venenoArmasAte, imbuirGeloAte, espiritoAguiaAte, veuRubroAte;
    public float lentidaoAte, lentidaoFator = 1f;
    public float venenoAte, proximoTickVeneno;
    public bool Envenenado => Time.time < venenoAte;
    public float TempoVenenoRestante => Mathf.Max(0f, venenoAte - Time.time);

    public bool bombaFumacaAtiva;
    public Vector3 centroBombaFumaca;
    float bombaFumacaAte;

    // Atirador focado (Pistoleiro)
    public float atiradorFocadoAte, atiradorFocadoRedCd, atiradorFocadoBonusCrit;

    // Bônus de cartas / passivas
    public float bonusDanoEspada, bonusVelocidadeCorpo, chanceGiroExtra, bonusCritAlabarda;
    public float chanceVenenoExtra, bonusDanoFerida, bonusCuraPct;
    public float chanceRaioCritico, bonusNecroticoArma, bonusDeificoArma;
    public float chanceEspiritoBenevolente = 0.25f;
    public int projeteisExtras, fanaticoNv;
    public bool ganhoMagiaPorCura, berserk;

    // Estrela Encoraçada
    public float tentaculoDano = 18f, tentaculoAlcance = 4.5f, tentaculoCura = 8f;
    float proximoTentaculo;

    // Invocações ativas
    public PombaDaVida pombaAtiva;

    float proximoAtaque, proximoDash, dashFim, critConsecutivo, bonusCritPose;
    Vector3 dirDash;
    // Trava da direção: o mouse manda na rotação, não a animação
    Vector3 direcaoOlhar = Vector3.forward, posModelo;
    Quaternion rotModelo;
    float olharMouseAte; // enquanto ataca ou usa habilidade, o corpo vira para o mouse

    public void Criar(Jogo j, Classe c, Camera camera)
    {

        anim = null;
        foreach (var a in GetComponentsInChildren<Animator>(true))
        {
            if (a.runtimeAnimatorController != null && a.avatar != null)
            {
                anim = a;
                break;
            }
        }
        if (anim == null) anim = GetComponentInChildren<Animator>();
        if (anim != null)
        {
            anim.applyRootMotion = false;
            posModelo = anim.transform.localPosition;
            rotModelo = anim.transform.localRotation;
        }

        jogo = j;
        classe = c;
        cam = camera;
        proximoGato = 0f;

        for (int i = 0; i < 5; i++) pontos[i] = c.atributos[i];
        vidaMax = 100f + pontos[2] * 25f;
        vida = vidaMax;
        energiaMax = 100f + pontos[3] * 10f;
        energia = energiaMax;

        armaAtual = c.armaInicial ?? Arma.Todas[0];
        cadencia = armaAtual.cadencia;
        municaoAtual = armaAtual.municaoMax;

        pocoesCura = 3;
        proximaPocao = 0f;

        slots[0] = Habilidade.Inicial(c.nome);
        var col = GetComponent<Collider>();
        if (col) Destroy(col);
    }

    public void Teleportar(Vector3 pos) => transform.position = pos;

    public int NivelCarta(string chave) => niveisCartas.TryGetValue(chave, out int nv) ? nv : 0;

    public void SubirNivelCarta(string chave, int max)
    {
        int atual = NivelCarta(chave);
        if (atual < max) niveisCartas[chave] = atual + 1;
    }

    public void GanharAtributo(int idx, int qtd)
    {
        if (idx < 0 || idx >= 5) return;
        pontos[idx] += qtd;
        if (idx == 2) { vidaMax += qtd * 25f; vida += qtd * 25f; }
        if (idx == 3) { energiaMax += qtd * 10f; energia += qtd * 10f; }
    }

    public void EquiparArma(Arma a)
    {
        if (a == null) return;
        armaAtual = a;
        cadencia = a.cadencia;
        municaoAtual = a.municaoMax;
        recarregando = false;
        if (a.nome == "Lâmina cortante Crepúsculo") PlayerPrefs.SetInt("achou_crepusculo", 1);
    }

    public void EquiparArmadura(Armadura ar)
    {
        if (ar == null) return;
        if (armaduraAtual != null) vidaMax = Mathf.Max(20f, vidaMax - armaduraAtual.bonusVida);
        armaduraAtual = ar;
        vidaMax += ar.bonusVida;
        vida = Mathf.Min(vidaMax, vida + ar.bonusVida);
    }

    public int NivelItem(string id)
    {
        foreach (var it in itensEquipados)
            if (it.item.id == id) return it.nivel;
        return 0;
    }

    public void ColetarItem(Item it)
    {
        foreach (var slot in itensEquipados)
        {
            if (slot.item.id == it.id)
            {
                if (slot.nivel < it.nivelMax) slot.nivel++;
                return;
            }
        }
        if (itensEquipados.Count < MAX_ITENS) itensEquipados.Add(new ItemEquipado(it, 1));
    }

    public void SubstituirItem(int idx, Item novo)
    {
        if (idx < 0 || idx >= itensEquipados.Count) return;
        itensEquipados[idx] = new ItemEquipado(novo, 1);
    }

    public bool AdicionarHabilidade(Habilidade h)
    {
        for (int i = 0; i < slots.Length; i++)
        {
            if (slots[i] == null) { slots[i] = h; recargasSlot[i] = 0f; return true; }
            if (slots[i].nome == h.nome) { slots[i] = h; return true; }
        }
        return false;
    }

    public void SubstituirHabilidade(int idx, Habilidade h)
    {
        if (idx < 0 || idx >= slots.Length) return;
        slots[idx] = h;
        recargasSlot[idx] = 0f;
    }

    public bool AdicionarPassivaEntidade(Carta c)
    {
        if (passivasEntidade.Contains(c)) { c.efeito?.Invoke(this); return true; }
        if (passivasEntidade.Count >= MAX_PASSIVAS_ENTIDADE) return false;
        passivasEntidade.Add(c);
        c.efeito?.Invoke(this);
        return true;
    }

    public void SubstituirPassivaEntidade(int idx, Carta nova)
    {
        if (idx < 0 || idx >= passivasEntidade.Count) return;
        passivasEntidade[idx] = nova;
        nova.efeito?.Invoke(this);
    }

    public string StatusSlots()
    {
        string s = "";
        for (int i = 0; i < slots.Length; i++)
        {
            string nome = slots[i] != null ? slots[i].nome : "Vazio";
            float rest = Mathf.Max(0f, recargasSlot[i] - Time.time);
            s += $"[{i + 1}] {nome}{(rest > 0f ? $" ({rest:0.0}s)" : "")}   ";
        }
        return s.TrimEnd();
    }

    public void Curar(float valor)
    {
        float v = valor * (1f + bonusCuraPct);
        vida = Mathf.Min(vidaMax, vida + v);
        if (ganhoMagiaPorCura) multDano += 0.005f;
    }

    public void UsarPocaoCura()
    {
        if (pocoesCura <= 0 || vida <= 0f || vida >= vidaMax) return;
        if (Time.time < proximaPocao) return;

        pocoesCura--;
        proximaPocao = Time.time + recargaPocao;
        Curar(curaPocao);
        OndaChao.Criar(transform.position, 1.6f, new Color(0.25f, 1f, 0.35f, 0.45f), 0.35f, transform);
    }

    public bool GanharPocaoCura(int qtd = 1)
    {
        if (pocoesCura >= maxPocoesCura) return false;
        pocoesCura = Mathf.Min(maxPocoesCura, pocoesCura + qtd);
        return true;
    }

    public void DrenarEnergia(float min, float max)
    {
        energia = Mathf.Max(0f, energia - UnityEngine.Random.Range(min, max));
    }

    public void AplicarLentidao(float fator, float duracao)
    {
        lentidaoFator = Mathf.Min(lentidaoFator, fator);
        lentidaoAte = Mathf.Max(lentidaoAte, Time.time + duracao);
    }

    public void RegistrarAbateFanatico()
    {
        if (fanaticoNv <= 0) return;
        float bonus = vidaMax * (0.01f * fanaticoNv);
        vidaMax += bonus;
        Curar(bonus);
    }

    public void Ferir(float danoBruto, bool necrótico = false, TipoDano tipo = TipoDano.Normal)
    {
        if (vida <= 0f) return;

        // Esquiva (Ladino)
        int nvEsq = NivelCarta("Esquiva");
        if (nvEsq > 0 && UnityEngine.Random.value < (0.05f + (nvEsq - 1) * 0.02f)) return;

        float multArm = armaduraAtual != null ? (1f - armaduraAtual.reducaoDano) : 1f;
        float multEsc = Time.time < escudoArcanoAte ? 0.60f : 1f;
        // Aura de Urso: -40% dano físico recebido, -20% outros danos
        float multUrso = Time.time < auraUrsoAte ? (tipo == TipoDano.Normal ? 0.60f : 0.80f) : 1f;
        float multFuria = Time.time < furiaAte ? 1.20f : 1f;
        float multPose = Time.time < poseBatalhaAte ? (1f - (0.10f + Mathf.Max(0, NivelCarta("PoseBatalha") - 1) * 0.03f)) : 1f;
        float multNec = necrótico ? fraquezaNecrotica : 1f;

        float final = Mathf.Max(1f, (danoBruto * multArm * multEsc * multUrso * multFuria * multPose * multNec) / Mathf.Max(0.5f, defesa));
        vida -= final;

        if (Time.time < furiosoAte) multDano += 0.03f;
        if (pombaAtiva != null) pombaAtiva.DisparaCura();
        (GetComponent<FlashDano>() ?? gameObject.AddComponent<FlashDano>()).Piscar(Color.red, 0.1f);
    }

    void Update()
    {
        if (!jogo || !jogo.Ativo || vida <= 0f) return;

        int nvColar = NivelItem("colar_fogo");
        if (nvColar > 0 && Time.time >= proximoColarFogo)
        {
            // Escala simples por nível do item (ex.: 2.6s no nv.1, mínimo 1.0s)
            proximoColarFogo = Time.time + Mathf.Max(1.0f, 2.8f - nvColar * 0.2f);
            DispararColarFogo(nvColar);
        }

        // Regeneração
        if (regen > 0f && vida < vidaMax) vida = Mathf.Min(vidaMax, vida + regen * Time.deltaTime);
        energia = Mathf.Min(energiaMax, energia + (6f + pontos[3] * 0.5f) * Time.deltaTime);

        if (Time.time >= lentidaoAte) lentidaoFator = 1f;
        if (Time.time >= bombaFumacaAte) bombaFumacaAtiva = false;
        if (Time.time < furiaArdenteAte) vida = Mathf.Max(1f, vida - 3f * Time.deltaTime);

        if (recarregando && Time.time >= fimRecarga)
        {
            recarregando = false;
            municaoAtual = armaAtual.municaoMax;
        }

        var kb = Keyboard.current;
        var mouse = Mouse.current;

        // Movimento relativo à câmera (isométrica 45°) - Novo Input System
        float h = 0f;
        float v = 0f;
        if (kb != null)
        {
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) h += 1f;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) h -= 1f;
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) v += 1f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) v -= 1f;
        }

        Vector3 camFrente = cam != null ? cam.transform.forward : Vector3.forward;
        Vector3 camDireita = cam != null ? cam.transform.right : Vector3.right;
        camFrente.y = 0f;
        camDireita.y = 0f;
        camFrente.Normalize();
        camDireita.Normalize();

        Vector3 mov = (camFrente * v + camDireita * h);
        if (mov.sqrMagnitude > 1f) mov.Normalize();
        if (anim != null)
        {
            float velAnim = (Time.time < dashFim) ? 18f : (mov.sqrMagnitude > 0.01f ? 7.2f : 0f);
            anim.SetFloat(HashVelocidade, velAnim);
        }

        if (Time.time < dashFim)
        {
            Vector3 pDash = transform.position + dirDash * 18f * Time.deltaTime;
            if (jogo.Livre(pDash)) transform.position = pDash;
        }
        else if (mov.sqrMagnitude > 0.01f)
        {
            float vel = 7.2f * lentidaoFator * (Time.time < espiritoAguiaAte ? 1.25f : 1f);
            Vector3 prox = transform.position + mov * vel * Time.deltaTime;
            if (jogo.Livre(prox)) transform.position = prox;
            else
            {
                // Desliza na parede em vez de travar seco
                Vector3 proxX = transform.position + new Vector3(mov.x, 0f, 0f) * vel * Time.deltaTime;
                Vector3 proxZ = transform.position + new Vector3(0f, 0f, mov.z) * vel * Time.deltaTime;
                if (jogo.Livre(proxX)) transform.position = proxX;
                else if (jogo.Livre(proxZ)) transform.position = proxZ;
            }
        }

        // Dash
        if (kb != null && kb.spaceKey.wasPressedThisFrame && Time.time >= proximoDash)
        {
            dirDash = mov.sqrMagnitude > 0.01f ? mov : transform.forward;
            dashFim = Time.time + 0.18f;
            proximoDash = Time.time + 1.1f;
        }

        // Andando: vira para a direção do WASD. Atacando ou parado: vira para o mouse.
        bool mirando = (mouse != null && mouse.leftButton.isPressed) ||
            (kb != null && (kb.digit1Key.wasPressedThisFrame || kb.digit2Key.wasPressedThisFrame ||
                            kb.digit3Key.wasPressedThisFrame || kb.qKey.wasPressedThisFrame));
        if (mirando) olharMouseAte = Time.time + .4f;

        if (mov.sqrMagnitude > 0.01f && Time.time >= olharMouseAte)
            transform.forward = direcaoOlhar = mov.normalized;
        else if (cam != null && mouse != null)
        {
            Vector2 posMouse = mouse.position.ReadValue();
            Ray ray = cam.ScreenPointToRay(posMouse);
            if (new Plane(Vector3.up, transform.position).Raycast(ray, out float distRay))
            {
                Vector3 alvo = ray.GetPoint(distRay);
                Vector3 dir = alvo - transform.position; dir.y = 0f;
                if (dir.sqrMagnitude > 0.01f) transform.forward = direcaoOlhar = dir.normalized;
            }
        }

        // Câmera
        if (cam != null)
            cam.transform.position = Vector3.Lerp(cam.transform.position, transform.position - cam.transform.forward * 30f, 10f * Time.deltaTime);

        // Uso de habilidades nos slots 1, 2, 3 e poção (F)
        if (kb != null)
        {
            if (kb.fKey.wasPressedThisFrame)
                UsarPocaoCura();

            bool[] teclasSlot = { kb.digit1Key.wasPressedThisFrame, kb.digit2Key.wasPressedThisFrame, kb.digit3Key.wasPressedThisFrame };
            for (int i = 0; i < 3; i++)
            {
                if (teclasSlot[i] && slots[i] != null && Time.time >= recargasSlot[i])
                {
                    if (energia >= slots[i].custoEnergia)
                    {
                        energia -= slots[i].custoEnergia;
                        recargasSlot[i] = Time.time + slots[i].recarga;
                        slots[i].usar?.Invoke(this, jogo);
                    }
                }
            }

            // Atalhos de entidade
            if (tentaculo && kb.qKey.wasPressedThisFrame && Time.time >= proximoTentaculo)
            {
                proximoTentaculo = Time.time + 4.5f;
                UsarTentaculo();
            }
            if (veu && kb.eKey.wasPressedThisFrame) AtivarVeuRubro();
        }

        // Ataque básico
        float multFocado = (armaAtual.distancia && Time.time < atiradorFocadoAte) ? (1f - atiradorFocadoRedCd) : 1f;
        float multVelAtk = Time.time < espiritoAguiaAte ? 0.85f : 1f;
        float cad = cadencia * multVelAtk * multFocado * (!armaAtual.distancia ? Mathf.Max(.45f, 1f - bonusVelocidadeCorpo * .03f) : 1f);

        if (mouse != null && mouse.leftButton.isPressed && Time.time >= proximoAtaque && !recarregando)
        {
            proximoAtaque = Time.time + cad;
            Atacar();
        }
    }

    void DispararColarFogo(int nivel)
    {
        // Mira no inimigo mais próximo; se não houver, usa a frente atual do jogador
        Vector3 dir = transform.forward;
        float menorDist = 14f;

        if (jogo != null)
        {
            foreach (var ini in jogo.inimigos.ToArray())
            {
                if (!ini || ini.vida <= 0f) continue;
                float d = Vector3.Distance(transform.position, ini.transform.position);
                if (d < menorDist)
                {
                    menorDist = d;
                    Vector3 diff = ini.transform.position - transform.position;
                    diff.y = 0f;
                    if (diff.sqrMagnitude > 0.01f) dir = diff.normalized;
                }
            }
        }

        float dano = 12f + pontos[3] * 1.2f + nivel * 5f;
        float raio = 2.4f + (nivel - 1) * 0.25f;

        var g = Jogo.Forma(
            PrimitiveType.Sphere,
            transform.position + dir * 0.9f + Vector3.up * 0.6f,
            Vector3.one * 0.55f,
            new Color(1f, 0.38f, 0.05f),
            null
        );
        g.AddComponent<ProjetilExplosivoPistoleiro>().Criar(jogo, this, dir, dano, raio, 0.35f, false);
    }

    // Roda depois do Animator, então desfaz qualquer giro que o clipe tenha aplicado
    void LateUpdate()
    {
        if (!jogo || !jogo.Ativo || vida <= 0f) return;
        if (anim != null && anim.transform != transform)
        {
            anim.transform.localPosition = posModelo;
            anim.transform.localRotation = rotModelo;
        }
        transform.rotation = Quaternion.LookRotation(direcaoOlhar, Vector3.up);
    }

    void Atacar()
    {
        // Faz a frente do personagem virar para a posição do mouse somente na hora de atacar
        if (cam != null && Mouse.current != null)
        {
            Vector2 posMouse = Mouse.current.position.ReadValue();
            Ray ray = cam.ScreenPointToRay(posMouse);
            if (new Plane(Vector3.up, transform.position).Raycast(ray, out float distRay))
            {
                Vector3 alvo = ray.GetPoint(distRay);
                Vector3 dir = alvo - transform.position;
                dir.y = 0f;
                if (dir.sqrMagnitude > 0.01f)
                    transform.forward = direcaoOlhar = dir.normalized;
            }
        }
        // Varinhas e cajados gastam 1 de energia por ataque
        float custoAtk = armaAtual.custoEnergiaAtaque > 0f
            ? armaAtual.custoEnergiaAtaque
            : (armaAtual.EhCajadoOuVarinha ? 1f : 0f);
        if (custoAtk > 0f)
        {
            if (energia < custoAtk) return;
            energia -= custoAtk;
        }

        // Livro nekonomicoin invoca gato (cooldown fixo de 1.25s)
        if (armaAtual.invocaGatoNekonomicoin)
        {
            if (Time.time < proximoGato) return;
            proximoGato = Time.time + 1.25f;

            bool sabS = Nota.Letra(pontos[4]) == 'S';
            Transform pai = jogo.mundo != null ? jogo.mundo.transform : null;
            var gGato = Jogo.Forma(PrimitiveType.Cube, transform.position + transform.forward * 1.1f, new Vector3(0.6f, 0.5f, 0.9f), new Color(0.95f, 0.7f, 0.2f), pai);
            gGato.AddComponent<GatoNekonomicoin>().Criar(jogo, this, sabS);
            return;
        }
        if (armaAtual.municaoMax > 0)
        {
            municaoAtual--;
            if (municaoAtual <= 0) { recarregando = true; fimRecarga = Time.time + armaAtual.tempoRecarga; }
        }

        if (armaAtual.distancia)
        {
            int qtd = 1 + projeteisExtras;
            for (int i = 0; i < qtd; i++)
            {
                float ang = (i - (qtd - 1) * 0.5f) * 8f;
                Vector3 dir = Quaternion.Euler(0f, ang, 0f) * transform.forward;
                var p = Jogo.Forma(PrimitiveType.Sphere, transform.position + dir * 0.9f, Vector3.one * 0.35f, armaAtual.sagrado ? Color.yellow : Color.cyan, null);
                p.AddComponent<Projetil>().Criar(jogo, this, dir, armaAtual.alcance);
            }
        }
        else
        {
            if (anim != null && !armaAtual.distancia)
                anim.SetTrigger(HashSlashAttack);
            OndaChao.Criar(transform.position + transform.forward * (armaAtual.alcance * 0.45f), armaAtual.alcance * 0.55f, new Color(1f, 1f, 1f, 0.22f), 0.14f);
            // Com a alabarda equipada, o dano vem da colisão; as outras armas usam a área
            var hitbox = GetComponentInChildren<HitboxAlabarda>();
            if (hitbox != null && armaAtual.nome.Contains("Alabarda"))
            {
                hitbox.Golpear();
                return;
            }
            foreach (var ini in jogo.inimigos.ToArray())
            {
                if (!ini || ini.vida <= 0f) continue;
                Vector3 d = ini.transform.position - transform.position; d.y = 0f;
                if (d.magnitude <= armaAtual.alcance && Vector3.Angle(transform.forward, d.normalized) <= 75f)
                    Acertar(ini);
            }
        }
    }

    public void Acertar(Inimigo ini)
    {
        if (!ini || ini.vida <= 0f) return;

        float danoBase = armaAtual.dano + bonusDanoEspada;
        if (berserk && vida < vidaMax * 0.5f) danoBase *= 1.45f;
        if (Time.time < adoracaoAte) danoBase *= 1.20f;
        if (Time.time < auraUrsoAte) danoBase *= 1.25f;
        if (Time.time < furiaAte) danoBase *= 1.35f;

        float critFocado = (armaAtual.distancia && Time.time < atiradorFocadoAte) ? atiradorFocadoBonusCrit : 0f;
        float critEfetivo = crit + armaAtual.crit + critConsecutivo + bonusCritPose + critFocado + (!armaAtual.distancia && armaAtual.nome.ToLower().Contains("alabarda") ? bonusCritAlabarda : 0f);
        if (Time.time < furiaArdenteAte) critEfetivo += 0.25f + Mathf.Max(0, NivelCarta("FuriaArdente") - 1) * 0.05f;

        bool ehCrit = UnityEngine.Random.value < critEfetivo;
        float total = danoBase * multDano * (ehCrit ? 2f : 1f);

        if (Time.time < ini.sangrandoAte || Time.time < ini.envenenadoAte)
            total *= (1f + bonusDanoFerida);

        TipoDano td = Time.time < furiaArdenteAte ? TipoDano.Fogo : (armaAtual.sagrado || sagrado ? TipoDano.Deifico : TipoDano.Normal);
        ini.Ferir(total, ehCrit, false, td);

        if (armaAtual.danoEletricoBonus + armaAtual.bonusDanoEletrico > 0f) ini.Ferir(armaAtual.danoEletricoBonus + armaAtual.bonusDanoEletrico, false, false, TipoDano.Eletrico);
        if (armaAtual.danoFogoBonus + armaAtual.bonusDanoFogo > 0f) ini.Ferir(armaAtual.danoFogoBonus + armaAtual.bonusDanoFogo, false, false, TipoDano.Fogo);
        if (armaAtual.danoNecroticoBonus + bonusNecroticoArma > 0f) ini.Ferir(armaAtual.danoNecroticoBonus + bonusNecroticoArma, false, false, TipoDano.Necrotico);
        if (bonusDeificoArma > 0f) ini.Ferir(bonusDeificoArma, false, false, TipoDano.Deifico);

        if (armaAtual.chanceAtordoar > 0f && UnityEngine.Random.value < armaAtual.chanceAtordoar) ini.AplicarAtordoado(1.2f);
        if (armaAtual.chanceSangramento > 0f && UnityEngine.Random.value < armaAtual.chanceSangramento) ini.AplicarSangramento(4f, armaAtual.duracaoSangramento);
        if (Time.time < venenoArmasAte || (armaAtual.nome.Contains("envenenada") && UnityEngine.Random.value < 0.40f + chanceVenenoExtra)) ini.AplicarVeneno(5f, 3f);
        if (Time.time < imbuirGeloAte) ini.Ferir(5f + Mathf.Max(pontos[3], pontos[4]) + NivelCarta("ImbuirGelo") * 2f, false, false, TipoDano.Gelo);
        if (ehCrit && chanceRaioCritico > 0f && UnityEngine.Random.value < chanceRaioCritico) ini.Ferir(14f, true, false, TipoDano.Eletrico);

        float roubo = rouboVida + armaAtual.rouboVidaArma;
        if (roubo > 0f) Curar(total * roubo);
        // Efeito de impacto para armas brancas: trava por 0.25s e empurra 0.3m para trás
        if (!armaAtual.distancia)
        {
            ini.AplicarHitStunMelee(transform.position, 0.3f, 0.25f);
        }
        else if (armaAtual.empurrao > 0f)
        {
            ini.AplicarEmpurrao(ini.transform.position - transform.position, armaAtual.empurrao);
        }
    }

    // ---- Habilidades de Classe e Entidade ----
    public void AtivarEscudoArcano(float dur) { escudoArcanoAte = Time.time + dur; OndaChao.Criar(transform.position, 1.8f, new Color(0.2f, 0.7f, 1f, 0.35f), dur, transform); }
    public void AtivarAuraUrso(float dur) { auraUrsoAte = Time.time + dur; OndaChao.Criar(transform.position, 2.2f, new Color(0.8f, 0.55f, 0.2f, 0.35f), dur, transform); }
    public void AtivarAdoracao(float dur) { adoracaoAte = Time.time + dur; OndaChao.Criar(transform.position, 6f, new Color(1f, 0.9f, 0.3f, 0.25f), dur, transform); }
    public void AtivarInvisivel(float dur) { invisivelAte = Time.time + dur; }
    public void AtivarFuria(float dur) { furiaAte = Time.time + dur; }
    public void AtivarFurioso(float dur) { furiosoAte = Time.time + dur + Mathf.Max(0, NivelCarta("Furioso") - 1) * 1.5f; }
    public void AtivarFuriaArdente(float dur) { furiaArdenteAte = Time.time + dur + Mathf.Max(0, NivelCarta("FuriaArdente") - 1); }
    public void AtivarVenenoArmas(float dur) { venenoArmasAte = Time.time + dur + Mathf.Max(0, NivelCarta("VenenoLaminas") - 1) * 1.5f; }
    public void AtivarImbuirGelo() { imbuirGeloAte = Time.time + 8f + NivelCarta("ImbuirGelo") * 1.5f; }
    public void AtivarEspiritoAguia(float dur) { espiritoAguiaAte = Time.time + dur + Mathf.Max(0, NivelCarta("EspiritoAguia") - 1) * 1.5f; }

    public void AtivarPoseBatalha()
    {
        int nv = Mathf.Max(1, NivelCarta("PoseBatalha"));
        poseBatalhaAte = Time.time + (nv >= 5 ? 5f : 3f);
        bonusCritPose = 0.20f + (nv - 1) * 0.02f;
    }

    public void AtivarVeuRubro()
    {
        int nv = Mathf.Max(1, NivelCarta("VeuRubro"));
        veuRubroAte = Time.time + 3f + nv * 0.8f;
        OndaChao.Criar(transform.position, 3.2f, new Color(0.85f, 0.1f, 0.2f, 0.35f), 3f + nv * 0.8f, transform);
    }

    public void DispararLeque(int qtd)
    {
        for (int i = 0; i < qtd; i++)
        {
            float ang = (i - (qtd - 1) * 0.5f) * 12f;
            Vector3 dir = Quaternion.Euler(0f, ang, 0f) * transform.forward;
            var p = Jogo.Forma(PrimitiveType.Sphere, transform.position + dir * 0.9f, Vector3.one * 0.35f, Color.yellow, null);
            p.AddComponent<Projetil>().Criar(jogo, this, dir, armaAtual.alcance);
        }
    }

    public void CorteAmplo()
    {
        OndaChao.Criar(transform.position, 4f, new Color(1f, 0.9f, 0.6f, 0.35f), 0.2f);
        foreach (var ini in jogo.inimigos.ToArray())
            if (ini && Vector3.Distance(ini.transform.position, transform.position) <= 4f && Vector3.Angle(transform.forward, (ini.transform.position - transform.position).normalized) <= 90f)
                ini.Ferir(armaAtual.dano * 1.5f * multDano);
    }

    public void Pancada360()
    {
        OndaChao.Criar(transform.position, 3.5f, new Color(1f, 0.45f, 0.2f, 0.4f), 0.25f);
        foreach (var ini in jogo.inimigos.ToArray())
            if (ini && Vector3.Distance(ini.transform.position, transform.position) <= 3.5f)
                ini.Ferir(armaAtual.dano * 2f * multDano);
    }

    public void FintarAtaque()
    {
        int nv = Mathf.Max(1, NivelCarta("Fintar"));
        float alc = armaAtual.alcance + nv * 0.4f;
        float dano = armaAtual.dano * (1.4f + nv * 0.25f) + pontos[0];
        foreach (var ini in jogo.inimigos.ToArray())
            if (ini && Vector3.Distance(ini.transform.position, transform.position) <= alc && Vector3.Angle(transform.forward, (ini.transform.position - transform.position).normalized) <= 45f)
                ini.Ferir(dano, true, true);
    }

    public void UsarExplosaoBelicosa()
    {
        float dano = 40f + RegrasAtributos.CalcularBonusEscalaArma(this, 0, 'B');
        OndaChao.Criar(transform.position, 4.5f, new Color(1f, 0.3f, 0.1f, 0.55f), 0.25f);
        foreach (var ini in jogo.inimigos.ToArray())
            if (ini && Vector3.Distance(ini.transform.position, transform.position) <= 4.5f)
                ini.Ferir(dano, false, true);
    }

    public void ArremessarAdagas()
    {
        int qtd = 3 + NivelCarta("ArremessarAdagas");
        for (int i = 0; i < qtd; i++)
        {
            float ang = (i - (qtd - 1) * 0.5f) * 10f;
            Vector3 dir = Quaternion.Euler(0f, ang, 0f) * transform.forward;
            var p = Jogo.Forma(PrimitiveType.Cube, transform.position + dir * 0.9f, new Vector3(0.2f, 0.2f, 0.7f), Color.white, null);
            p.transform.forward = dir;
            p.AddComponent<Projetil>().Criar(jogo, this, dir, 12f);
        }
    }

    public void LancarBombaFumaca(float dur)
    {
        int nv = Mathf.Max(1, NivelCarta("BombaFumaca"));
        centroBombaFumaca = transform.position;
        bombaFumacaAtiva = true;
        bombaFumacaAte = Time.time + dur + (nv - 1);
        OndaChao.Criar(centroBombaFumaca, 4.5f + (nv - 1) * 0.6f, new Color(0.5f, 0.5f, 0.55f, 0.45f), dur + (nv - 1));
    }

    public void LancarBolaDeFogo()
    {
        int nv = Mathf.Max(1, NivelCarta("BolaDeFogo"));
        float dano = 14f + pontos[3] * 1.4f + nv * 6f;
        var g = Jogo.Forma(PrimitiveType.Sphere, transform.position + transform.forward * 1f, Vector3.one * 0.65f, new Color(1f, 0.4f, 0.05f), null);
        g.AddComponent<ProjetilExplosivoPistoleiro>().Criar(jogo, this, transform.forward, dano, 3.2f, 0.35f, false);
    }

    public void CriarFocoIgneo()
    {
        int nv = Mathf.Max(1, NivelCarta("FocoIgneo"));
        float dano = 16f + pontos[3] * 1.2f + nv * 5f;
        for (int i = 0; i < 3; i++)
        {
            Vector3 pos = transform.position + Quaternion.Euler(0, i * 120f, 0) * transform.forward * 2.8f;
            OndaChao.Criar(pos, 2.4f, new Color(1f, 0.35f, 0.05f, 0.45f), 0.6f);
            foreach (var ini in jogo.inimigos.ToArray())
                if (ini && Vector3.Distance(ini.transform.position, pos) <= 2.4f)
                    ini.Ferir(dano, false, false, TipoDano.Fogo);
        }
    }

    public void LancarDisparoEstelar() => DispararLeque(1 + Mathf.Max(1, NivelCarta("DisparoEstelar")));
    public void LancarOndaChoque()
    {
        int nv = Mathf.Max(1, NivelCarta("OndaChoque"));
        float dano = 11f + pontos[3] + (nv - 1) * 5f;
        foreach (var ini in jogo.inimigos.ToArray())
            if (ini && Vector3.Distance(ini.transform.position, transform.position) <= 6f)
            { ini.Ferir(dano, false, true, TipoDano.Eletrico); if (UnityEngine.Random.value < 0.55f + (nv - 1) * 0.15f) ini.Paralisar(1.4f); }
    }

    public void FogareuSagrado()
    {
        int nv = Mathf.Max(1, NivelCarta("FogareuSagrado"));
        float raio = 3.2f + (nv - 1) * 0.5f;
        Vector3 pos = transform.position + transform.forward * 2.5f;
        OndaChao.Criar(pos, raio, new Color(1f, 0.7f, 0.2f, 0.5f), 0.35f);
        foreach (var ini in jogo.inimigos.ToArray())
            if (ini && Vector3.Distance(ini.transform.position, pos) <= raio)
                ini.Ferir(16f + pontos[4] + pontos[3], false, false, TipoDano.Deifico);
    }

    public void ColocarArmadilhaPrego()
    {
        int nv = Mathf.Max(1, NivelCarta("ArmadilhaPrego"));
        var g = Jogo.Forma(PrimitiveType.Cylinder, transform.position + transform.forward * 1.5f, new Vector3(1.1f, 0.12f, 1.1f), new Color(0.55f, 0.55f, 0.6f), null);
        g.AddComponent<ArmadilhaPregoCacador>().Criar(jogo, 1.8f, 10f + (nv - 1) * 5f, 0.50f + (nv - 1) * 0.15f);
    }

    public void ColocarArameFarpado()
    {
        int nv = Mathf.Max(1, NivelCarta("ArameFarpado"));
        var g = Jogo.Forma(PrimitiveType.Cylinder, transform.position + transform.forward * 1.5f, new Vector3(1.6f, 0.08f, 1.6f), new Color(0.7f, 0.7f, 0.75f), null);
        g.AddComponent<ArameFarpadoCacador>().Criar(jogo, 2.0f, nv);
    }

    public void MagiaDoVento()
    {
        int nv = Mathf.Max(1, NivelCarta("MagiaDoVento"));
        int qtd = 3 + pontos[4] + (nv - 1);
        for (int i = 0; i < qtd; i++)
        {
            Vector3 dir = Quaternion.Euler(0, (360f / qtd) * i, 0) * transform.forward;
            var g = Jogo.Forma(PrimitiveType.Sphere, transform.position + dir * 0.8f, Vector3.one * 0.45f, new Color(0.75f, 1f, 0.9f), null);
            g.AddComponent<BalaRicochetePistoleiro>().Criar(jogo, this, dir, 10f + pontos[4] * 0.9f + (nv - 1) * 3f, 2.5f);
        }
    }

    public void InvocarRaizes(float dur)
    {
        int nv = Mathf.Max(1, NivelCarta("Raizes"));
        OndaChao.Criar(transform.position, 4.8f + (nv - 1) * 0.6f, new Color(0.25f, 0.65f, 0.25f, 0.35f), dur + (nv - 1) * 1.5f);
    }

    public void AtivarArvoreVida(float dur)
    {
        int nv = Mathf.Max(1, NivelCarta("ArvoreVida"));
        Curar(16f + (nv - 1) * 5f);
        OndaChao.Criar(transform.position, 3.5f, new Color(0.3f, 0.9f, 0.3f, 0.35f), dur, transform);
    }

    public void AtivarPombaDaVida()
    {
        int nv = Mathf.Max(1, NivelCarta("PombaDaVida"));
        if (pombaAtiva) Destroy(pombaAtiva.gameObject);
        var g = Jogo.Forma(PrimitiveType.Sphere, transform.position + Vector3.up * 1.9f, Vector3.one * 0.45f, Color.white, null);
        pombaAtiva = g.AddComponent<PombaDaVida>();
        pombaAtiva.Criar(this, 10f + (nv - 1) * 2.5f, nv);
    }

    public void InvocarLoboEspiritual()
    {
        int nv = Mathf.Max(1, NivelCarta("LobosEspirituais"));
        var g = Jogo.Forma(PrimitiveType.Cube, transform.position + transform.forward * 1.5f, new Vector3(0.7f, 0.6f, 1.2f), new Color(0.8f, 0.85f, 0.95f), null);
        g.AddComponent<LoboEspiritual>().Criar(jogo, this, 30f + (nv - 1) * 15f, nv);
    }

    public void LancarLancaDeifica() => DispararLeque(Nota.Letra(pontos[4]) == 'A' || Nota.Letra(pontos[4]) == 'S' ? 6 : 1);

    // ---- Pistoleiro ----
    public void AtirarTiroFulmegante(bool faminto = false)
    {
        int nv = Mathf.Clamp(NivelCarta("TiroFulmegante"), 1, 5);
        float dano = 14f + pontos[1];
        float chanceSang = 0.50f + (nv - 1) * 0.06f + (faminto ? 0.10f : 0f);
        float durSang = 0.45f * (faminto ? 1.0125f : 1f);
        float critEfetivo = crit + (Time.time < atiradorFocadoAte ? atiradorFocadoBonusCrit : 0f);
        bool ehCritico = UnityEngine.Random.value < critEfetivo;
        if (ehCritico) dano *= Nota.Letra(pontos[4]) == 'S' ? 3f : 2f;

        var g = Jogo.Forma(PrimitiveType.Cube, transform.position + transform.forward * 0.9f, new Vector3(0.22f, 0.22f, 1.1f), faminto ? new Color(1f, 0.15f, 0.25f) : Color.yellow, null);
        g.transform.forward = transform.forward;
        g.AddComponent<ProjetilTiroFulmegante>().Criar(jogo, this, transform.forward, dano, ehCritico, chanceSang, durSang, faminto);
    }

    public void AtivarDancaDeBalas()
    {
        int nv = Mathf.Clamp(NivelCarta("DancaBalas"), 1, 5);
        int qtd = UnityEngine.Random.Range(5, 11);
        float dano = 5f + pontos[1] + (nv - 1) * 2f;
        float dur = 1.0f + (nv - 1) * 0.25f;
        for (int i = 0; i < qtd; i++)
        {
            Vector3 dir = Quaternion.Euler(0, (360f / qtd) * i, 0) * transform.forward;
            var g = Jogo.Forma(PrimitiveType.Sphere, transform.position + dir * 0.8f, Vector3.one * 0.35f, new Color(1f, 0.9f, 0.3f), null);
            g.AddComponent<BalaRicochetePistoleiro>().Criar(jogo, this, dir, dano, dur);
        }
    }

    public void AtirarTiroExplosivo()
    {
        int nv = Mathf.Clamp(NivelCarta("TiroExplosivo"), 1, 5);
        float dano = 20f + 6f + (nv - 1) * 5f;
        float multArea = 1f + (nv - 1) * 0.05f;
        bool sinergiaAbstrato = entidadeAbstrato && nv >= 5;
        if (sinergiaAbstrato) multArea += 0.10f;
        var g = Jogo.Forma(PrimitiveType.Sphere, transform.position + transform.forward * 0.9f, Vector3.one * 0.55f, new Color(1f, 0.4f, 0.05f), null);
        g.AddComponent<ProjetilExplosivoPistoleiro>().Criar(jogo, this, transform.forward, dano, 2.6f * multArea, sinergiaAbstrato ? 1.25f : 0f, sinergiaAbstrato);
    }

    public void AtivarAtiradorFocado()
    {
        int nv = Mathf.Clamp(NivelCarta("AtiradorFocado"), 1, 5);
        float dur = 0.50f + (nv - 1) * 0.10f;
        atiradorFocadoAte = Time.time + dur;
        atiradorFocadoRedCd = 0.04f + (nv - 1) * 0.02f;
        atiradorFocadoBonusCrit = 0.10f + (nv - 1) * 0.03f;
        OndaChao.Criar(transform.position, 1.8f, new Color(0.95f, 0.95f, 0.3f, 0.4f), dur, transform);
    }

    // ---- Entidades ----
    public void UsarTentaculo()
    {
        OndaChao.Criar(transform.position, tentaculoAlcance, new Color(0.85f, 0.1f, 0.25f, 0.4f), 0.25f);
        foreach (var ini in jogo.inimigos.ToArray())
            if (ini && Vector3.Distance(ini.transform.position, transform.position) <= tentaculoAlcance)
            { ini.Ferir(tentaculoDano); Curar(tentaculoCura); }
    }

    public void UsarDisparoFortuna()
    {
        if (jogo.ObterMoedas() >= 2) jogo.ConsumirMoedas(2);
        DispararLeque(3);
    }

    public void UsarBuracoNegro()
    {
        Vector3 pos = transform.position + transform.forward * 4f;
        var onda = OndaChao.Criar(pos, 4.5f, new Color(0.25f, 0.05f, 0.45f, 0.65f), 2.5f);
        onda.AddComponent<ZonaAtracaoAbstrato>().Criar(jogo, pos, 4.5f, 2.5f);
    }

    public void UsarPedrasRicocheteantes()
    {
        int nv = Mathf.Max(1, NivelCarta("PedrasRicocheteantes"));
        for (int i = 0; i < 2 + nv; i++)
        {
            Vector3 dir = Quaternion.Euler(0, i * (360f / (2 + nv)), 0) * transform.forward;
            var g = Jogo.Forma(PrimitiveType.Sphere, transform.position + dir * 0.8f, Vector3.one * 0.45f, Color.gray, null);
            g.AddComponent<PedraRicocheteante>().Criar(jogo, this, dir, 18f, 12f + nv * 4f, 2.2f);
        }
    }
}

public class PedraRicocheteante : MonoBehaviour
{
    Jogo jogo; Jogador dono; Vector3 dir; float vel, dano, fim, distanciaPercorrida;
    readonly HashSet<Inimigo> atingidos = new HashSet<Inimigo>();

    public void Criar(Jogo j, Jogador d, Vector3 direcao, float velocidade, float danoBase, float duracao)
    {
        jogo = j; dono = d; dir = new Vector3(direcao.x, 0f, direcao.z).normalized;
        if (dir.sqrMagnitude < 0.001f) dir = Vector3.forward;
        vel = velocidade; dano = danoBase; fim = Time.time + duracao;
        var col = GetComponent<Collider>(); if (col) Destroy(col);
    }

    void Update()
    {
        if (!jogo || !jogo.Ativo || Time.time >= fim) { Destroy(gameObject); return; }
        Vector3 ant = transform.position; float passo = vel * Time.deltaTime;
        distanciaPercorrida += passo; Vector3 prox = ant + dir * passo;

        if (distanciaPercorrida > 0.6f && !jogo.Livre(prox))
        {
            if (!jogo.Livre(new Vector3(prox.x, ant.y, ant.z))) dir.x = -dir.x;
            else dir.z = -dir.z;
            dir.y = 0f; dir.Normalize(); atingidos.Clear(); prox = ant + dir * passo;
        }
        transform.position = prox;

        foreach (var ini in jogo.inimigos.ToArray())
        {
            if (!ini || ini.vida <= 0f || atingidos.Contains(ini)) continue;
            float raio = ini.chefe ? Projetil.RaioAcertoChefe : Projetil.RaioAcerto;
            if (Projetil.DistPontoSegmentoXZ(ini.transform.position, ant, prox) <= raio)
            { atingidos.Add(ini); ini.Ferir(dano, false, false, TipoDano.Normal); }
        }
    }
}

public class GatoNekonomicoin : MonoBehaviour
{
    public float vida = 40f;
    Jogo jogo;
    Jogador dono;
    float fimVida;
    float proxAtaque;
    float proxMudancaDir;
    Vector3 dirRonda;
    float vel = 6f;
    float raioBusca = 12f;

    public void Criar(Jogo j, Jogador d, bool sabS = false)
    {
        jogo = j;
        dono = d;
        if (sabS) vida *= 1.5f;
        fimVida = Time.time + 7f; // desaparece depois de 7 segundos
        EscolherNovaDirecao();
        var col = GetComponent<Collider>();
        if (col) Destroy(col);
    }

    public void Ferir(float dano)
    {
        vida -= dano;
        if (vida <= 0f) Destroy(gameObject);
    }

    void EscolherNovaDirecao()
    {
        dirRonda = new Vector3(UnityEngine.Random.Range(-1f, 1f), 0f, UnityEngine.Random.Range(-1f, 1f)).normalized;
        if (dirRonda.sqrMagnitude < 0.01f) dirRonda = Vector3.forward;
        proxMudancaDir = Time.time + UnityEngine.Random.Range(1.2f, 2.5f);
    }

    void Update()
    {
        if (!jogo || !jogo.Ativo || Time.time >= fimVida || vida <= 0f)
        {
            Destroy(gameObject);
            return;
        }

        Inimigo alvo = null;
        float menorDist = raioBusca;
        foreach (var ini in jogo.inimigos.ToArray())
        {
            if (!ini || ini.vida <= 0f) continue;
            float d = Vector3.Distance(transform.position, ini.transform.position);
            if (d < menorDist)
            {
                menorDist = d;
                alvo = ini;
            }
        }

        if (alvo != null)
        {
            Vector3 diff = alvo.transform.position - transform.position;
            diff.y = 0f;
            if (diff.magnitude > 1.4f)
            {
                Vector3 dir = diff.normalized;
                transform.forward = dir;
                Vector3 prox = transform.position + dir * vel * Time.deltaTime;
                if (jogo.Livre(prox)) transform.position = prox;
            }
            else if (Time.time >= proxAtaque)
            {
                proxAtaque = Time.time + 0.8f;
                alvo.Ferir(12f);
            }
        }
        else
        {
            if (Time.time >= proxMudancaDir)
                EscolherNovaDirecao();

            Vector3 prox = transform.position + dirRonda * (vel * 0.65f) * Time.deltaTime;
            if (jogo.Livre(prox))
            {
                transform.forward = dirRonda;
                transform.position = prox;
            }
            else
            {
                EscolherNovaDirecao();
            }
        }
    }
}