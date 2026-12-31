using System.Collections.Generic;
using UnityEngine;

public class Inimigo : MonoBehaviour
{
    public enum EstadoIA { Patrulha, Perseguicao }

    Jogo jogo; Jogador alvo;
    public float vida, vidaMax, dano, velocidade = 4.2f;
    public bool mortoVivo, atirador, chefe;
    public TipoInimigo tipo = TipoInimigo.Comum;
    public int estagioSlime = 1;
    public TipoDano ultimoTipoDano = TipoDano.Normal;

    public bool ignoraParedes;
    public bool ehMortoVivoCripta;
    public float chanceDesvioProjetil;

    public bool vampiro;
    public ResistenciaAlvo resistencia = new ResistenciaAlvo();
    public float atordoadoAte, lentidaoAte;
    float pausaVampiroAte, recuoVampiroAte, dashVampiroFim, proxDirAleatoria;
    Vector3 dirDashVampiro, dirAtordoado;

    // --- IA: Patrulha, Perseguição e Rota ---
    public EstadoIA estadoIA = EstadoIA.Patrulha;
    public float raioVisao = 13f;
    public float tempoPerderVisao = 4f;
    float tempoForaDeVisao;
    Vector3 ultimaPosicaoVisto;
    Vector3 dirPatrulha;
    float proxMudancaPatrulha;

    readonly List<Vector3> rotaAtual = new List<Vector3>();
    int indiceRota;
    float proxRecalculoRota;
    // ----------------------------------------

    public LoboEspiritual alvoLobo;
    public GatoNekonomicoin alvoGato;

    public float sangrandoAte, envenenadoAte, paralisadoAte, staggerAte;
    float sangramentoDps, venenoDps, proximoTickSangue, proximoTickVeneno, proximoAtaque, proximoEspinhos;
    float proximoPadraoCripta, proximoOrbe, proximoDesvio;

    public bool NoLago => jogo != null && jogo.EstaNoLago(transform.position);
    public bool EstaParalisado => Time.time < paralisadoAte;
    public bool EmStagger => Time.time < staggerAte;

    Vector3 velocidadeKnockback;
    float knockbackAte;

    public class ProjetilInimigo : MonoBehaviour
    {
        public static readonly List<ProjetilInimigo> Ativos = new List<ProjetilInimigo>();
        Jogo jogo; Jogador alvo; Vector3 dir;
        float dano, vel, alcanceRestante, distanciaPercorrida;

        public void Criar(Jogo j, Jogador a, Vector3 direcao, float d, float velocidade, float alcance)
        {
            jogo = j; alvo = a;
            dir = new Vector3(direcao.x, 0f, direcao.z).normalized;
            if (dir.sqrMagnitude < 0.001f) dir = Vector3.forward;
            dano = d; vel = velocidade; alcanceRestante = Mathf.Max(1f, alcance);
            var col = GetComponent<Collider>(); if (col) Destroy(col);
        }

        void OnEnable() { if (!Ativos.Contains(this)) Ativos.Add(this); }
        void OnDisable() { Ativos.Remove(this); }

        void Update()
        {
            if (!jogo || !jogo.Ativo || !alvo) { Destroy(gameObject); return; }
            Vector3 posAnterior = transform.position;
            float passo = vel * Time.deltaTime;
            Vector3 posNova = posAnterior + dir * passo;
            transform.position = posNova;
            alcanceRestante -= passo; distanciaPercorrida += passo;

            if (Projetil.DistPontoSegmentoXZ(alvo.transform.position, posAnterior, posNova) <= 1.25f)
            { alvo.Ferir(dano, false); Destroy(gameObject); return; }

            if (alcanceRestante <= 0f || (distanciaPercorrida > 0.9f && !jogo.Livre(posNova))) Destroy(gameObject);
        }
    }

    public class OrbePerseguidorCripta : MonoBehaviour
    {
        Jogo jogo; Jogador alvo; float fim, vel = 4.2f, proximoDreno;
        public void Criar(Jogo j, Jogador a, float duracao = 5f)
        {
            jogo = j; alvo = a; fim = Time.time + duracao;
            var col = GetComponent<Collider>(); if (col) Destroy(col);
        }

        void Update()
        {
            if (!jogo || !jogo.Ativo || !alvo || Time.time >= fim) { Destroy(gameObject); return; }
            Vector3 dir = alvo.transform.position - transform.position; dir.y = 0f;
            float dist = dir.magnitude;
            if (dist > 0.05f) transform.position += dir.normalized * vel * Time.deltaTime;

            if (dist <= 1.45f && Time.time >= proximoDreno)
            {
                proximoDreno = Time.time + 0.6f;
                alvo.DrenarEnergia(60f, 100f);
                alvo.AplicarLentidao(0.55f, 0.3f);
            }
        }
    }

    public void Criar(Jogo j, Jogador a, float vidaInicial, float danoBase, bool ehMortoVivo = false, bool ehAtirador = false, TipoInimigo tipoInimigo = TipoInimigo.Comum)
    {
        jogo = j; alvo = a;
        vidaMax = vida = Mathf.Max(1f, vidaInicial * 0.4f); // -60% de vida
        dano = danoBase;
        mortoVivo = ehMortoVivo; atirador = ehAtirador; tipo = tipoInimigo;
        if (tipo == TipoInimigo.Lobo) velocidade = 9.2f;
        else if (tipo == TipoInimigo.Slime) velocidade = 4.2f;
        else if (tipo == TipoInimigo.Ourico) velocidade = 4.8f;
        else if (tipo == TipoInimigo.Morcego) velocidade = 8.4f;
        else if (tipo == TipoInimigo.PlantaEspinhos)
        {
            velocidade = 0f;
            raioVisao = 27f; // campo de observação maior
        }

        if (chefe) raioVisao = 18f;
        EscolherNovaDirecaoPatrulha();
    }

    public void Paralisar(float duracao) => paralisadoAte = Mathf.Max(paralisadoAte, Time.time + duracao);
    public void AplicarAtordoado(float duracao) => atordoadoAte = Mathf.Max(atordoadoAte, Time.time + duracao);
    public void AplicarLentidao(float duracao) => lentidaoAte = Mathf.Max(lentidaoAte, Time.time + duracao);
    public void AplicarStagger(float duracao) { staggerAte = Mathf.Max(staggerAte, Time.time + duracao); Paralisar(duracao * 0.65f); }

    public void AplicarEmpurrao(Vector3 direcao, float forca)
    {
        if (forca <= 0f) return;
        Vector3 d = new Vector3(direcao.x, 0f, direcao.z);
        if (d.sqrMagnitude < 0.0001f) return;
        d.Normalize();
        velocidadeKnockback = d * Mathf.Clamp(forca * 3.4f, 2.5f, 17f);
        knockbackAte = Time.time + 0.16f;
    }

    public void AplicarHitStunMelee(Vector3 origemAtaque, float distanciaEmpurrao = 0.3f, float duracaoTrava = 0.25f)
    {
        // Impede andar e atacar por 0.25s (reutiliza paralisadoAte, que já pausa o Update do inimigo)
        Paralisar(duracaoTrava);

        // Empurra exatamente 0.3m para trás na direção oposta ao jogador, respeitando paredes
        Vector3 dir = transform.position - origemAtaque;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.0001f) dir = -transform.forward;
        dir.Normalize();

        Vector3 destino = transform.position + dir * distanciaEmpurrao;
        if (ignoraParedes || jogo.Livre(destino))
            transform.position = destino;
    }

    public void AplicarSangramento(float dps, float duracao) { sangramentoDps = Mathf.Max(sangramentoDps, dps); sangrandoAte = Mathf.Max(sangrandoAte, Time.time + duracao); }
    public void AplicarVeneno(float dps, float duracao) { venenoDps = Mathf.Max(venenoDps, dps); envenenadoAte = Mathf.Max(envenenadoAte, Time.time + duracao); }

    public void ReceberDanoTipo(float danoFis, TipoDanoFisico tf, ModificadorElemento el, Vector3 origem, bool crit = false)
    {
        float total = danoFis * resistencia.Mult(tf);
        if (el != null && el.elemento != Elemento.Nenhum)
        {
            float dEl = el.bonusDano;
            if (el.elemento == Elemento.Deifico && mortoVivo) dEl *= (1f + el.bonusVsMortoVivo);
            total += dEl * resistencia.Mult(el.elemento);

            if (Random.value < el.chanceEfeito)
            {
                if (el.elemento == Elemento.Eletrico) Paralisar(1.4f);
                if (el.elemento == Elemento.Gelo) AplicarLentidao(3f);
            }
            if (el.elemento == Elemento.Vento && el.empurraoExtra > 0f)
                AplicarEmpurrao(transform.position - origem, el.empurraoExtra);
        }
        Ferir(total, crit);
    }

    public void Ferir(float valor, bool critico = false, bool perfurante = false, TipoDano tipoDano = TipoDano.Normal)
    {
        if (!this || vida <= 0f) return;
        ultimoTipoDano = tipoDano;
        float mult = 1f;
        if (tipoDano == TipoDano.Fogo && NoLago) mult *= .65f;
        if (tipoDano == TipoDano.Fogo && ehMortoVivoCripta) mult *= 1.30f;
        if (tipoDano == TipoDano.Eletrico && NoLago) mult *= 1.35f;
        if (tipoDano == TipoDano.Deifico && mortoVivo) mult *= 1.35f;
        if ((tipoDano == TipoDano.Eletrico || tipoDano == TipoDano.Gelo) && AreaAmplificadoraEletricoGelo.EstaEmArea(transform.position))
            mult *= 1.20f;

        float danoFinal = Mathf.Max(1f, valor * mult);
        vida -= danoFinal;

        // Ao tomar dano, o inimigo percebe o jogador e começa a perseguir
        if (alvo != null)
        {
            estadoIA = EstadoIA.Perseguicao;
            tempoForaDeVisao = 0f;
            ultimaPosicaoVisto = alvo.transform.position;
        }

        NumeroDano.Criar(transform.position, danoFinal, critico, perfurante);
        (GetComponent<FlashDano>() ?? gameObject.AddComponent<FlashDano>()).Piscar(critico ? Color.yellow : Color.white, .09f);
        if (vida <= 0f && jogo != null) jogo.Matou(this);
    }

    // --- Métodos de Visão, Patrulha e Pathfinding BFS ---
    bool TemLinhaDeVisao(Vector3 origem, Vector3 destino)
    {
        if (ignoraParedes) return true;
        Vector3 diff = destino - origem;
        diff.y = 0f;
        float dist = diff.magnitude;
        if (dist < 0.1f) return true;
        int passos = Mathf.CeilToInt(dist / (Jogo.T * 0.4f));
        for (int i = 1; i < passos; i++)
        {
            Vector3 ponto = origem + diff * (i / (float)passos);
            if (!jogo.Livre(ponto)) return false;
        }
        return true;
    }

    bool PodeVerJogador(float dist)
    {
        if (alvo == null) return false;
        bool cegoPorFumaca = alvo.bombaFumacaAtiva && Vector3.Distance(transform.position, alvo.centroBombaFumaca) <= 4.5f;
        if (cegoPorFumaca || Time.time < alvo.invisivelAte) return false;
        if (dist > raioVisao) return false;
        return TemLinhaDeVisao(transform.position, alvo.transform.position);
    }

    void EscolherNovaDirecaoPatrulha()
    {
        dirPatrulha = new Vector3(Random.Range(-1f, 1f), 0f, Random.Range(-1f, 1f)).normalized;
        if (dirPatrulha.sqrMagnitude < 0.01f) dirPatrulha = Vector3.forward;
        proxMudancaPatrulha = Time.time + Random.Range(2.0f, 4.5f);
    }

    void CalcularRotaDesviandoParedes(Vector3 destino)
    {
        rotaAtual.Clear();
        indiceRota = 0;

        int sx = Mathf.Clamp(Mathf.RoundToInt(transform.position.x / Jogo.T), 0, Jogo.N - 1);
        int sz = Mathf.Clamp(Mathf.RoundToInt(transform.position.z / Jogo.T), 0, Jogo.N - 1);
        int tx = Mathf.Clamp(Mathf.RoundToInt(destino.x / Jogo.T), 0, Jogo.N - 1);
        int tz = Mathf.Clamp(Mathf.RoundToInt(destino.z / Jogo.T), 0, Jogo.N - 1);

        if (sx == tx && sz == tz) return;

        bool[,] visitado = new bool[Jogo.N, Jogo.N];
        Vector2Int[,] pai = new Vector2Int[Jogo.N, Jogo.N];
        var fila = new Queue<Vector2Int>();

        var inicio = new Vector2Int(sx, sz);
        var alvoGrid = new Vector2Int(tx, tz);
        fila.Enqueue(inicio);
        visitado[sx, sz] = true;

        int[] dx = { 1, -1, 0, 0 };
        int[] dz = { 0, 0, 1, -1 };
        bool encontrou = false;

        while (fila.Count > 0)
        {
            var atual = fila.Dequeue();
            if (atual == alvoGrid) { encontrou = true; break; }

            for (int i = 0; i < 4; i++)
            {
                int nx = atual.x + dx[i];
                int nz = atual.y + dz[i];
                if (nx < 0 || nz < 0 || nx >= Jogo.N || nz >= Jogo.N) continue;
                if (visitado[nx, nz] || !jogo.chao[nx, nz]) continue;

                visitado[nx, nz] = true;
                pai[nx, nz] = atual;
                fila.Enqueue(new Vector2Int(nx, nz));
            }
        }

        if (!encontrou) return;

        Vector2Int passo = alvoGrid;
        while (passo != inicio)
        {
            rotaAtual.Add(new Vector3(passo.x * Jogo.T, transform.position.y, passo.y * Jogo.T));
            passo = pai[passo.x, passo.y];
        }
        rotaAtual.Reverse();
    }

    Vector3 ObterDirecaoMovimentoPerseguicao(Vector3 dirDireta, Vector3 destino)
    {
        if (ignoraParedes) return dirDireta;

        if (Time.time >= proxRecalculoRota)
        {
            proxRecalculoRota = Time.time + 0.35f;
            CalcularRotaDesviandoParedes(destino);
        }

        while (indiceRota < rotaAtual.Count)
        {
            Vector3 wp = rotaAtual[indiceRota];
            Vector3 dWp = wp - transform.position;
            dWp.y = 0f;
            if (dWp.magnitude <= 0.65f) indiceRota++;
            else return dWp.normalized;
        }

        return dirDireta;
    }

    void Update()
    {
        if (!jogo || !jogo.Ativo || !alvo || vida <= 0f) return;
        if (Time.time < knockbackAte && velocidadeKnockback.sqrMagnitude > 0.001f)
        {
            Vector3 proxKb = transform.position + velocidadeKnockback * Time.deltaTime;
            if (ignoraParedes || jogo.Livre(proxKb)) transform.position = proxKb;
            else velocidadeKnockback = Vector3.zero;
            velocidadeKnockback = Vector3.Lerp(velocidadeKnockback, Vector3.zero, 14f * Time.deltaTime);
        }

        if (Time.time < sangrandoAte && Time.time >= proximoTickSangue) { proximoTickSangue = Time.time + .5f; Ferir(sangramentoDps * .5f); }
        if (Time.time < envenenadoAte && Time.time >= proximoTickVeneno) { proximoTickVeneno = Time.time + .5f; Ferir(venenoDps * .5f); }
        if (EstaParalisado) return;

        if (Time.time < atordoadoAte)
        {
            if (Time.time >= proxDirAleatoria)
            {
                proxDirAleatoria = Time.time + 0.5f;
                dirAtordoado = new Vector3(Random.Range(-1f, 1f), 0f, Random.Range(-1f, 1f)).normalized;
            }
            Vector3 pAle = transform.position + dirAtordoado * (velocidade * 0.6f) * Time.deltaTime;
            if (ignoraParedes || jogo.Livre(pAle)) transform.position = pAle;
            return;
        }

        if (alvoLobo != null && alvoLobo.vida > 0f)
        {
            Vector3 dLobo = alvoLobo.transform.position - transform.position; dLobo.y = 0f;
            if (dLobo.magnitude > 1.5f)
            {
                transform.forward = dLobo.normalized;
                Vector3 pLobo = transform.position + dLobo.normalized * velocidade * Time.deltaTime;
                if (ignoraParedes || jogo.Livre(pLobo)) transform.position = pLobo;
            }
            else if (Time.time >= proximoAtaque) { proximoAtaque = Time.time + 1.25f; alvoLobo.Ferir(dano); }
            return;
        }

        if (alvoGato != null && alvoGato.vida > 0f)
        {
            Vector3 dGato = alvoGato.transform.position - transform.position; dGato.y = 0f;
            if (dGato.magnitude > 1.4f)
            {
                transform.forward = dGato.normalized;
                Vector3 pGato = transform.position + dGato.normalized * velocidade * Time.deltaTime;
                if (ignoraParedes || jogo.Livre(pGato)) transform.position = pGato;
            }
            else if (Time.time >= proximoAtaque) { proximoAtaque = Time.time + 1.15f; alvoGato.Ferir(dano); }
            return;
        }

        Vector3 diff = alvo.transform.position - transform.position; diff.y = 0f;
        float dist = diff.magnitude;
        Vector3 dir = dist > .01f ? diff / dist : transform.forward;

        // --- Atualização de Estado (Patrulha <-> Perseguição) ---
        bool vendoJogador = PodeVerJogador(dist);
        if (vendoJogador)
        {
            estadoIA = EstadoIA.Perseguicao;
            tempoForaDeVisao = 0f;
            ultimaPosicaoVisto = alvo.transform.position;
        }
        else if (estadoIA == EstadoIA.Perseguicao)
        {
            tempoForaDeVisao += Time.deltaTime;
            if (tempoForaDeVisao >= tempoPerderVisao)
            {
                estadoIA = EstadoIA.Patrulha;
                rotaAtual.Clear();
                EscolherNovaDirecaoPatrulha();
            }
        }

        // --- Modo Patrulha (ronda aleatória) ---
        if (estadoIA == EstadoIA.Patrulha)
        {
            if (Time.time >= proxMudancaPatrulha)
                EscolherNovaDirecaoPatrulha();

            float velPatrulha = velocidade * 0.6f * (NoLago ? .75f : 1f);
            Vector3 proxPat = transform.position + dirPatrulha * velPatrulha * Time.deltaTime;

            if ((ignoraParedes || jogo.Livre(proxPat)) && (tipo == TipoInimigo.Fantasma || tipo == TipoInimigo.Morcego || !jogo.EstaSobreBuraco(proxPat)))
            {
                transform.forward = dirPatrulha;
                transform.position = proxPat;
            }
            else
            {
                EscolherNovaDirecaoPatrulha();
            }
            return;
        }

        // --- Modo Perseguição ---
        if (vampiro && vendoJogador)
        {
            Vector3 dv = alvo.transform.position - transform.position; dv.y = 0f;
            float distV = dv.magnitude;
            if (Time.time < pausaVampiroAte) return;
            if (Time.time < recuoVampiroAte)
            {
                Vector3 tras = transform.position - dv.normalized * 6f * Time.deltaTime;
                if (ignoraParedes || jogo.Livre(tras)) transform.position = tras;
                return;
            }
            if (Time.time < dashVampiroFim)
            {
                Vector3 pDash = transform.position + dirDashVampiro * 17f * Time.deltaTime;
                if (ignoraParedes || jogo.Livre(pDash)) transform.position = pDash;
                if (distV <= 1.35f)
                {
                    alvo.Ferir(20f, false);
                    vida = Mathf.Min(vidaMax, vida + 10f);
                    dashVampiroFim = 0f;
                    pausaVampiroAte = Time.time + 0.15f;
                    recuoVampiroAte = pausaVampiroAte + 0.45f;
                }
                return;
            }
            if (distV <= 8f && Time.time >= proximoAtaque)
            {
                dirDashVampiro = dv.normalized;
                dashVampiroFim = Time.time + 0.4f;
                proximoAtaque = Time.time + 1.9f;
                return;
            }
        }

        if (tipo == TipoInimigo.Morcego && chanceDesvioProjetil > 0f && Time.time >= proximoDesvio)
        {
            foreach (var p in FindObjectsByType<Projetil>(FindObjectsSortMode.None))
            {
                if (!p) continue;
                Vector3 toBat = transform.position - p.transform.position; toBat.y = 0f;
                if (toBat.magnitude < 3.4f && Random.value < chanceDesvioProjetil)
                {
                    Vector3 lateral = Vector3.Cross(Vector3.up, (p.transform.position - transform.position).normalized);
                    if (Random.value < 0.5f) lateral = -lateral;
                    Vector3 desvio = transform.position + lateral * 2.2f;
                    if (ignoraParedes || jogo.Livre(desvio)) transform.position = desvio;
                    proximoDesvio = Time.time + 0.55f;
                    break;
                }
            }
        }

        Vector3 destinoPerseguicao = vendoJogador ? alvo.transform.position : ultimaPosicaoVisto;
        Vector3 dirMov = ObterDirecaoMovimentoPerseguicao(dir, destinoPerseguicao);
        if (dirMov.sqrMagnitude > 0.01f) transform.forward = dirMov;

        if (tipo != TipoInimigo.Fantasma && tipo != TipoInimigo.Morcego && jogo.EstaSobreBuraco(transform.position + dirMov * 1.6f))
        {
            Vector3 esq = Quaternion.Euler(0, 75, 0) * dirMov;
            Vector3 dirAlt = Quaternion.Euler(0, -75, 0) * dirMov;
            if (!jogo.EstaSobreBuraco(transform.position + esq * 2.0f) && jogo.Livre(transform.position + esq * 2.0f)) dirMov = esq.normalized;
            else if (!jogo.EstaSobreBuraco(transform.position + dirAlt * 2.0f) && jogo.Livre(transform.position + dirAlt * 2.0f)) dirMov = dirAlt.normalized;
        }

        float multLento = Time.time < lentidaoAte ? 0.55f : 1f;
        float alcanceAtaque = atirador ? 11f : (chefe ? 3.2f : 1.8f);
        if (!vendoJogador || dist > alcanceAtaque)
        {
            float velAtual = velocidade * multLento * (NoLago ? .75f : 1f);
            Vector3 prox = transform.position + dirMov * velAtual * Time.deltaTime;
            if (ignoraParedes || jogo.Livre(prox)) transform.position = prox;
        }
        else if (Time.time >= proximoAtaque)
        {
            proximoAtaque = Time.time + (chefe ? 1.1f : 1.35f);
            if (atirador)
            {
                var g = Jogo.Forma(PrimitiveType.Sphere, transform.position + dir * .9f, Vector3.one * .45f, new Color(1f, .35f, .6f), null);
                g.AddComponent<ProjetilInimigo>().Criar(jogo, alvo, dir, dano, 14f, 16f);
            }
            else alvo.Ferir(dano, mortoVivo);
        }

        if (vendoJogador && ehMortoVivoCripta && dist <= 15f && Time.time >= proximoPadraoCripta)
        {
            proximoPadraoCripta = Time.time + 3.4f;
            float[] angulosX = { -135f, -45f, 45f, 135f, 0f };
            for (int k = 0; k < angulosX.Length; k++)
            {
                Vector3 dX = Quaternion.Euler(0, angulosX[k], 0) * Vector3.forward;
                var gX = Jogo.Forma(PrimitiveType.Sphere, transform.position + dX * 0.9f, Vector3.one * 0.45f, new Color(0.55f, 0.1f, 0.85f), null);
                gX.AddComponent<ProjetilInimigo>().Criar(jogo, alvo, dX, dano * 0.85f, 11f, 16f);
            }
            if (Time.time >= proximoOrbe)
            {
                proximoOrbe = Time.time + 9f;
                var gOrbe = Jogo.Forma(PrimitiveType.Sphere, transform.position + Vector3.up * 0.4f, Vector3.one * 1.15f, new Color(0.35f, 0.05f, 0.65f), null);
                gOrbe.AddComponent<OrbePerseguidorCripta>().Criar(jogo, alvo, 5f);
            }
        }

        if (vendoJogador && tipo == TipoInimigo.PlantaEspinhos && dist <= raioVisao && Time.time >= proximoEspinhos)
        {
            proximoEspinhos = Time.time + 2.2f;
            var g = Jogo.Forma(PrimitiveType.Cube, transform.position + dir * .8f, new Vector3(.2f, .2f, .7f), new Color(.25f, .85f, .25f), null);
            g.transform.forward = dir;
            g.AddComponent<ProjetilEspinhoVenenoso>().Criar(jogo, alvo, dir, 12f, dano * .6f, 3.5f);
        }
    }
}

public class Projetil : MonoBehaviour
{
    public const float RaioAcerto = 2.1f;
    public const float RaioAcertoChefe = 3.0f;

    public bool areaFogoEletricoAoAcertar;
    public bool efeitoAleatorioAoAcertar;

    Jogo jogo; Jogador dono; Vector3 dir;
    float alcanceRestante, distanciaPercorrida, vel = 24f;
    readonly HashSet<int> idsAtingidos = new HashSet<int>();

    public void Criar(Jogo j, Jogador d, Vector3 direcao, float alcance)
    {
        jogo = j; dono = d;
        dir = new Vector3(direcao.x, 0f, direcao.z);
        if (dir.sqrMagnitude < 0.0001f) dir = d != null ? new Vector3(d.transform.forward.x, 0f, d.transform.forward.z) : Vector3.forward;
        dir.Normalize();
        alcanceRestante = Mathf.Max(8f, alcance);
        var col = GetComponent<Collider>(); if (col) Destroy(col);
    }

    public static float DistPontoSegmentoXZ(Vector3 p, Vector3 a, Vector3 b)
    {
        p.y = 0f; a.y = 0f; b.y = 0f;
        Vector3 ab = b - a;
        float lenSq = ab.sqrMagnitude;
        if (lenSq < 0.0001f) return Vector3.Distance(p, a);
        float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / lenSq);
        return Vector3.Distance(p, a + ab * t);
    }

    void Update()
    {
        if (jogo == null || dono == null) { Destroy(gameObject); return; }
        Vector3 posAnterior = transform.position;
        float passo = vel * Time.deltaTime;
        Vector3 posNova = posAnterior + dir * passo;
        transform.position = posNova;
        alcanceRestante -= passo; distanciaPercorrida += passo;

        var lista = jogo.inimigos.ToArray();
        for (int idx = 0; idx < lista.Length; idx++)
        {
            var ini = lista[idx];
            if (ini == null || ini.vida <= 0f) continue;
            int id = ini.GetInstanceID();
            if (idsAtingidos.Contains(id)) continue;

            float raio = ini.chefe ? RaioAcertoChefe : RaioAcerto;
            float distSeg = DistPontoSegmentoXZ(ini.transform.position, posAnterior, posNova);
            float distAtual = Vector3.Distance(new Vector3(ini.transform.position.x, 0f, ini.transform.position.z), new Vector3(posNova.x, 0f, posNova.z));

            if (distSeg <= raio || distAtual <= raio * 0.85f)
            {
                idsAtingidos.Add(id);
                dono.Acertar(ini);

                if (areaFogoEletricoAoAcertar)
                {
                    OndaChao.Criar(ini.transform.position, 2.8f, new Color(1f, .45f, .1f, .55f), .25f);
                    foreach (var outro in jogo.inimigos.ToArray())
                    {
                        if (!outro || outro.vida <= 0f) continue;
                        if (Vector3.Distance(outro.transform.position, ini.transform.position) <= 2.8f)
                        {
                            outro.Ferir(8f, false, false, TipoDano.Fogo);
                            outro.Ferir(8f, false, false, TipoDano.Eletrico);
                        }
                    }
                }

                if (efeitoAleatorioAoAcertar)
                {
                    switch (Random.Range(0, 4))
                    {
                        case 0: ini.AplicarSangramento(4f, 3f); break;
                        case 1: ini.AplicarVeneno(4f, 3f); break;
                        case 2: ini.Paralisar(1.2f); break;
                        default: ini.AplicarStagger(.7f); break;
                    }
                }

                if (!dono.perfura) { Destroy(gameObject); return; }
            }
        }

        if (alcanceRestante <= 0f || (distanciaPercorrida > 1.4f && !jogo.Livre(posNova)))
            Destroy(gameObject);
    }
}

public class ProjetilEspinhoVenenoso : MonoBehaviour
{
    Jogo jogo;
    Jogador alvo;
    Vector3 dir;
    float vel, dano, resta, distPercorrida;

    public void Criar(Jogo j, Jogador a, Vector3 direcao, float velocidade, float d, float duracao)
    {
        jogo = j;
        alvo = a;
        dir = new Vector3(direcao.x, 0f, direcao.z).normalized;
        if (dir.sqrMagnitude < 0.001f) dir = Vector3.forward;
        vel = velocidade;
        dano = d;
        resta = Mathf.Max(2f, vel * duracao);
        var col = GetComponent<Collider>();
        if (col) Destroy(col);
    }

    void Update()
    {
        if (!jogo || !jogo.Ativo || !alvo) { Destroy(gameObject); return; }

        Vector3 ant = transform.position;
        float passo = vel * Time.deltaTime;
        Vector3 nova = ant + dir * passo;
        transform.position = nova;
        resta -= passo;
        distPercorrida += passo;

        if (Projetil.DistPontoSegmentoXZ(alvo.transform.position, ant, nova) <= 1.25f)
        {
            alvo.Ferir(dano, false);
            alvo.venenoAte = Mathf.Max(alvo.venenoAte, Time.time + 3f);
            Destroy(gameObject);
            return;
        }

        if (resta <= 0f || (distPercorrida > 0.8f && !jogo.Livre(nova)))
            Destroy(gameObject);
    }
}