using UnityEngine;

[System.Serializable]
public struct PerfilTactico
{
    [Header("Balance Terreno vs Táctica")]
    [Range(0.05f, 1f)]
    public float pesoTerreno; // Cercano a 1 = camino rápido | Cercano a 0.1 = camino seguro

    [Header("Tropas (Unidades)")]
    public float pesoEnemigos;          // + evita enemigos | - busca enemigos
    public float pesoAliados;           // + evita aliados  | - busca aliados
    public float pesoDiferenciaPeligro; // + prefiere zonas seguras (A-E) | - busca zonas enemigas
    public float pesoTension;           // + evita frentes de combate | - busca combate

    [Header("Fábricas")]
    public float pesoFabricasEnemigas;  // + evita fábricas rivales | - ataca fábricas rivales
    public float pesoFabricasAliadas;   // + se aleja de fábricas propias | - se acerca a ellas

    [Header("Refinerías / Recursos")]
    public float pesoRefineriasLibres;    // + las evita | - atrae hacia refinerías sin dueño
    public float pesoRefineriasEnemigas;  // + las evita | - atrae hacia refinerías del rival
    public float pesoRefineriasAliadas;   // + las evita | - atrae hacia refinerías propias

    [Header("Braseros (Objetivos)")]
    public float pesoBraseroEnemigo;    // + lo evita | - atrae hacia el brasero enemigo
    public float pesoBraseroAliado;     // + lo evita | - atrae hacia el brasero propio

    // Perfil neutro por defecto (ignora táctica y usa pesoTerreno = 1)
    public static PerfilTactico Neutro => new PerfilTactico
    {
        pesoTerreno = 1f
    };
}