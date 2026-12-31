using System;
using UnityEngine;

public enum TipoDanoFisico { Cortante, Perfurante, Concussao }
public enum Elemento { Nenhum, Fogo, Eletrico, Gelo, Vento, Deifico, Necrotico }
public enum TipoDano { Normal, Fogo, Eletrico, Gelo, Vento, Deifico, Necrotico, Arcano }

[Serializable]
public class ModificadorElemento
{
    public Elemento elemento = Elemento.Nenhum;
    public float bonusDano = 0f;
    public float chanceEfeito = 0f;
    public float bonusVsMortoVivo = 0f;
    public float empurraoExtra = 0f;
}

[Serializable]
public class ResistenciaAlvo
{
    public float cortante = 1f, perfurante = 1f, concussao = 1f;
    public float fogo = 1f, eletrico = 1f, gelo = 1f, vento = 1f, deifico = 1f, necrotico = 1f;

    public float Mult(TipoDanoFisico t) =>
        t == TipoDanoFisico.Cortante ? cortante :
        t == TipoDanoFisico.Perfurante ? perfurante : concussao;

    public float Mult(Elemento e) =>
        e == Elemento.Fogo ? fogo :
        e == Elemento.Eletrico ? eletrico :
        e == Elemento.Gelo ? gelo :
        e == Elemento.Vento ? vento :
        e == Elemento.Deifico ? deifico :
        e == Elemento.Necrotico ? necrotico : 1f;
}