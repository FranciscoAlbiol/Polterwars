using UnityEngine;

[System.Serializable]
public struct PerfilTactico
{
    [Header("Balance Terreno vs Tactica")]
    [Range(0.05f, 1f)]
    public float pesoTerreno; // Cercano a 1 = camino rapido | Cercano a 0.1 = camino seguro

    [Header("Tropas (Unidades)")]
    public float pesoEnemigos;          // + evita enemigos | - busca enemigos
    public float pesoAliados;           // + evita aliados  | - busca aliados
    public float pesoDiferenciaPeligro; // + prefiere zonas seguras (A-E) | - busca zonas enemigas
    public float pesoTension;           // + evita frentes de combate | - busca combate

    [Header("Fabricas")]
    public float pesoFabricasEnemigas;  // + evita fabricas rivales | - ataca fabricas rivales
    public float pesoFabricasAliadas;   // + se aleja de fabricas propias | - se acerca a ellas

    [Header("Refinerias / Recursos")]
    public float pesoRefineriasLibres;    // + las evita | - atrae hacia refinerias sin equipo
    public float pesoRefineriasEnemigas;  // + las evita | - atrae hacia refinerias del rival
    public float pesoRefineriasAliadas;   // + las evita | - atrae hacia refinerias propias

    [Header("Braseros (Objetivos)")]
    public float pesoBraseroEnemigo;    // + lo evita | - atrae hacia el brasero enemigo
    public float pesoBraseroAliado;     // + lo evita | - atrae hacia el brasero propio

    // Perfil neutro por defecto (ignora tactica y usa pesoTerreno = 1)
    public static PerfilTactico Neutro => new PerfilTactico
    {
        pesoTerreno = 1f
    };
}