using UnityEngine;

public class Entidade
{
    public string nome, missao, chave;
    public int meta, custo;

    public Entidade(string n, string m, string ch, int me, int cu)
    {
        nome = n; missao = m; chave = ch; meta = me; custo = cu;
    }

    public int Progresso => PlayerPrefs.GetInt(chave, 0);
    public bool Liberada => Progresso >= meta;

    public static void Somar(string ch, int v = 1)
    {
        PlayerPrefs.SetInt(ch, PlayerPrefs.GetInt(ch, 0) + v);
        PlayerPrefs.Save();
    }

    public static readonly Entidade[] Todas = {
        new Entidade("Estrela Encoraçada", "Derrota 1 boss", "bosses", 1, 0),
        new Entidade("O Trapaceiro", "Derrota 30 inimigos", "mortes", 30, 20),
        new Entidade("O Abstrato", "Conclui a Caverna", "caverna", 1, 0),
        new Entidade("Der'lux", "Conclui a Cripta", "cripta", 1, 0),
    };

    public void Aplicar(Jogador j)
    {
        switch (nome)
        {
            case "Estrela Encoraçada":
                j.tentaculo = true;
                j.defesa *= 1.25f;
                if (!j.Magico) j.multDano *= 1.25f;
                break;
            case "O Trapaceiro":
                j.pontos[1] += 2;
                j.crit += .15f;
                j.ouro = 2;
                j.armadilha = .45f;
                break;
            case "O Abstrato":
                j.pontos[3] += 2;
                j.caos = .2f;
                j.entidadeAbstrato = true;
                break;
            case "Der'lux":
                j.pontos[3] += 1;
                j.pontos[4] += 1;
                j.sagrado = true;
                j.regen += .2f;
                j.fraquezaNecrotica = 1.3f;
                break;
        }
    }
}