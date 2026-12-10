using UnityEngine;
using System;

public enum TipoOrdenUnidad {
    Ninguna,
    IrAObjetivo,
    DestruirObjetivo,
    DefenderPosicion,
    ExplorarPosicion
}

[Serializable]
public struct OrdenUnidad {
    public TipoOrdenUnidad tipo;
    public Vector2Int posicion_objetivo;
    public int prioridad;                // Mayor = mas importante
    public bool cancelablePorDefensa;   // Ej: si atacan mi brasero, interrumpe esta orden?
}