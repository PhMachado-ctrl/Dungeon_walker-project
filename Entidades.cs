using UnityEngine;

public class Entidade
{
    public string nome, missao, chave;
    public int meta, custo;

    Entidade(string n, string m, string ch, int mt, int c = 0)
    { nome = n; missao = m; chave = ch; meta = mt; custo = c; }

    public static readonly Entidade[] Todas = {
        new Entidade("Estrela Encoraçada", "Derrote 1 boss", "bosses", 1),
        new Entidade("O Trapaceiro", "Derrote 30 inimigos (20 moedas por viagem)", "mortes", 30, 20),
        new Entidade("O Abstrato", "Conclua a Caverna", "caverna", 1),
        new Entidade("Der'lux", "Conclua a Cripta", "cripta", 1),
    };

    public int Progresso => PlayerPrefs.GetInt(chave, 0);
    public bool Liberada => Progresso >= meta;
    public static void Somar(string chave) => PlayerPrefs.SetInt(chave, PlayerPrefs.GetInt(chave, 0) + 1);

    public void Aplicar(Jogador j)
    {
        switch (nome)
        {
            case "Estrela Encoraçada": j.tentaculo = true; j.defesa *= 1.25f; if (!j.Magico) j.bonus += .25f; break;
            case "O Trapaceiro": j.pontos[1] += 2; j.crit += .15f; j.ouro = 2; j.armadilha = .45f; break;
            case "O Abstrato": j.pontos[3] += 2; j.caos = .2f; break;
            case "Der'lux": j.pontos[3] += 1; j.pontos[4] += 1; j.sagrado = true; j.regen = .2f; j.fraquezaNecro = 1.3f; break;
        }
    }
}