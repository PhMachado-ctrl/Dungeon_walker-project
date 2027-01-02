using UnityEngine;
using UnityEngine.InputSystem;

public class ControladorAnimacaoGuerreiro : MonoBehaviour
{
    [Header("Referências")]
    public Animator animator;
    public Jogador jogador;

    [Header("Arma na Mão (Alabarda)")]
    [Tooltip("Arraste o prefab/modelo da Alabarda de Assets/Models para cá")]
    public GameObject prefabAlabarda;
    [Tooltip("Deixe vazio para buscar automaticamente o osso da mão direita (Humanoid / Mixamo)")]
    public Transform ossoMaoDireita;
    public Vector3 offsetPosicao = new Vector3(0f, 0.05f, 0.02f);
    public Vector3 offsetRotacao = new Vector3(0f, 0f, 90f);

    [Header("Configuração de Movimento")]
    public float limiteParado = 0.01f;
    Vector3 posAnterior;
    GameObject alabardaInstanciada;

    static readonly int HashVelocidade = Animator.StringToHash("Velocidade");
    static readonly int HashSlashAttack = Animator.StringToHash("SlashAttack");

    void Start()
    {
        if (!animator) animator = GetComponentInChildren<Animator>();
        if (!jogador) jogador = GetComponent<Jogador>();
        posAnterior = transform.position;

        EquiparAlabardaNaMao();
    }

    public void EquiparAlabardaNaMao()
    {
        if (prefabAlabarda == null) return;

        // 1. Tenta pegar a mão direita pelo Avatar Humanoid
        if (ossoMaoDireita == null && animator != null && animator.isHuman)
        {
            ossoMaoDireita = animator.GetBoneTransform(HumanBodyBones.RightHand);
        }

        // 2. Fallback: busca pelo nome padrão do rig Mixamo
        if (ossoMaoDireita == null)
        {
            ossoMaoDireita = BuscarOssoPorNome(transform, "mixamorig:RightHand");
        }

        if (ossoMaoDireita == null)
        {
            Debug.LogWarning("Osso da mão direita (RightHand) não encontrado no modelo do Guerreiro.");
            return;
        }

        if (alabardaInstanciada != null)
            Destroy(alabardaInstanciada);

        alabardaInstanciada = Instantiate(prefabAlabarda, ossoMaoDireita);
        alabardaInstanciada.transform.localPosition = offsetPosicao;
        alabardaInstanciada.transform.localRotation = Quaternion.Euler(offsetRotacao);

        foreach (var col in alabardaInstanciada.GetComponentsInChildren<Collider>())
            Destroy(col);

        alabardaInstanciada.AddComponent<HitboxAlabarda>().Criar(jogador);
    }

    Transform BuscarOssoPorNome(Transform raiz, string nomeOsso)
    {
        if (raiz.name == nomeOsso) return raiz;
        foreach (Transform filho in raiz)
        {
            var achado = BuscarOssoPorNome(filho, nomeOsso);
            if (achado != null) return achado;
        }
        return null;
    }

    void Update()
    {
        if (!animator) return;

        // 1. Calcula a velocidade real no plano XZ
        Vector3 deslocamento = transform.position - posAnterior;
        deslocamento.y = 0f;
        float velocidade = deslocamento.magnitude / Mathf.Max(Time.deltaTime, 0.0001f);
        posAnterior = transform.position;

        if (velocidade <= limiteParado) velocidade = 0f;

        animator.SetFloat(HashVelocidade, velocidade);

        // 2. Dispara SlashAttack ao clicar com botão esquerdo se a arma for tipo Slash/Cortante
        var mouse = Mouse.current;
        if (mouse != null && mouse.leftButton.wasPressedThisFrame && ArmaEhSlash())
        {
            animator.SetTrigger(HashSlashAttack);
        }
    }

    bool ArmaEhSlash()
    {
        if (jogador == null || jogador.armaAtual == null) return true;
        string nome = jogador.armaAtual.nome.ToLowerInvariant();
        return nome.Contains("alabarda")
            || nome.Contains("espada")
            || nome.Contains("lâmina")
            || nome.Contains("lamina")
            || nome.Contains("machad")
            || nome.Contains("foice")
            || nome.Contains("adaga");
    }

    public void TocarSlashAttack()
    {
        if (animator) animator.SetTrigger(HashSlashAttack);
    }
}