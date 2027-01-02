using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Colisão (Is Trigger) da alabarda: fere por contato enquanto ela estiver equipada
public class HitboxAlabarda : MonoBehaviour
{
    public float intervalo = .8f;  // tempo mínimo entre dois danos no mesmo inimigo
    public float atraso = .15f;    // ao clicar, quando o novo golpe passa a contar
    public float folga = .25f;     // engrossa a caixa para não atravessar o inimigo sem detectar

    Jogador jogador; BoxCollider caixa;
    readonly Dictionary<Inimigo, float> proximoDano = new Dictionary<Inimigo, float>();

    public void Criar(Jogador j)
    {
        jogador = j;

        var corpo = gameObject.AddComponent<Rigidbody>(); // necessário para o trigger disparar
        corpo.isKinematic = true;
        corpo.useGravity = false;
        corpo.sleepThreshold = 0f; // continua detectando com o jogador parado

        caixa = gameObject.AddComponent<BoxCollider>();
        caixa.isTrigger = true;
        AjustarAoModelo();
        caixa.enabled = false;
    }

    bool Equipada => jogador && jogador.armaAtual != null && jogador.armaAtual.nome.Contains("Alabarda");

    void Update()
    {
        if (caixa) caixa.enabled = Equipada;
    }

    // Calcula o tamanho da caixa a partir das malhas do seu modelo
    void AjustarAoModelo()
    {
        bool primeiro = true;
        var limites = new Bounds();
        foreach (var mf in GetComponentsInChildren<MeshFilter>())
        {
            if (!mf.sharedMesh) continue;
            var b = mf.sharedMesh.bounds;
            for (int i = 0; i < 8; i++)
            {
                var canto = b.center + Vector3.Scale(b.extents,
                    new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                var p = transform.InverseTransformPoint(mf.transform.TransformPoint(canto));
                if (primeiro) { limites = new Bounds(p, Vector3.zero); primeiro = false; }
                else limites.Encapsulate(p);
            }
        }
        if (primeiro) return; // sem malha: ajuste a caixa no Inspector

        var escala = transform.lossyScale;
        caixa.center = limites.center;
        caixa.size = limites.size + new Vector3(
            folga / Mathf.Abs(escala.x), folga / Mathf.Abs(escala.y), folga / Mathf.Abs(escala.z));
    }

    // um clique libera um novo acerto, sem esperar o intervalo do contato
    public void Golpear()
    {
        StopAllCoroutines();
        StartCoroutine(NovoGolpe());
    }

    IEnumerator NovoGolpe()
    {
        yield return new WaitForSeconds(atraso);
        proximoDano.Clear();
    }

    void OnTriggerEnter(Collider outro) => Tocar(outro);
    void OnTriggerStay(Collider outro) => Tocar(outro);

    void Tocar(Collider outro)
    {
        if (!Equipada) return;
        var ini = outro.GetComponentInParent<Inimigo>();
        if (!ini || ini.vida <= 0f) return;
        if (proximoDano.TryGetValue(ini, out float quando) && Time.time < quando) return;
        proximoDano[ini] = Time.time + intervalo;
        jogador.Acertar(ini);
    }
}
