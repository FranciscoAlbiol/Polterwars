using UnityEngine;
using System.Collections.Generic;
using System.Linq;


public class IAGeneral_Behaviour_Tree : Task // raiz
{
    public override void add_hijos()
    {
        hijos.Add(new General_Defensa());
        hijos.Add(new General_Economia());
        hijos.Add(new General_Ataque());
    }

    public override bool run()
    {
        foreach (Task c in hijos)
        {
            if (c.run())
                return true;
        }

        return false;
    }
}

//----------------------------------------------------------------------------------

//------------------------------
// ECONOMIA
//------------------------------

public class General_Economia : Task //Raiz de ECONOMIA
{
    public override void add_hijos()
    {
        hijos.Add(new General_SeNecesitanMateriales());
        hijos.Add(new General_GestionProduccion());
    }

    public override bool run()
    {
        foreach (Task c in hijos)
        {
            if (c.run())
                return true;
        }

        return false;
    }
}

public class General_SeNecesitanMateriales : Task
{
    public override void add_hijos()
    {
        hijos.Add(new General_ComprobarMateriales());
        hijos.Add(new General_BuscarRefinerias());
    }

    public override bool run() //SECUENCIA
    {
        foreach (Task c in hijos)
        {
            if (!c.run())
                return false;
        }

        return true;
    }
}

public class General_ComprobarMateriales : Task //Comprueba si hay algun material que tenga menos de la cantidad minima
{
    private List<(int cantidad, Tipos_Material tipo)> materialesNecesitados = new List<(int, Tipos_Material)>();

    //MIN = lo necesario para poder construir una de cada unidad (aproximado)
    public override bool run()
    {
        int minium_mat = 400;
        materialesNecesitados.Clear();

        //ANTES DEL FOR: COMPROBAR SI YA HAY UN MINIMO OBJETIVO

        foreach (Tipos_Material tipo in Blackboard.mat_manager.materiales_IA.Keys)
        {
            if (tipo == Tipos_Material.Almas)
                continue;

            if (!Blackboard.mat_manager.TieneMateriales(minium_mat, tipo, TurnType.AI))
            {
                int cantidadActual = Blackboard.mat_manager.ComprobarCantidadMateriales(tipo, TurnType.AI);
                materialesNecesitados.Add((cantidadActual, tipo));
            }
        }

        if (materialesNecesitados.Count == 0)
            return false;

        Tipos_Material materialMenor = SeleccionarMaterialMinimo();
        Blackboard.EscribirBlackboard("material_objetivo", materialMenor);
        Blackboard.PonerEstado(Estados_IAGeneral.Economia);
        return true;
    }

    private Tipos_Material SeleccionarMaterialMinimo()
    {
        // Ordena de menor a mayor cantidad para coger del que menos tiene
        materialesNecesitados.Sort((a, b) => a.cantidad.CompareTo(b.cantidad));
        return materialesNecesitados[0].tipo;
    }
}

public class General_BuscarRefinerias : Task
{
    private const float PESO_DISTANCIA = 1.0f;
    private const float PESO_TACTICO = 0.35f;

    public override bool run()
    {
        if (Blackboard.grid_manager == null || Blackboard.grid_manager.refinerias == null)
            return false;

        bool tieneMaterialObjetivo = Blackboard.TryLeerBlackboard("material_objetivo", out Tipos_Material materialObjetivo);

        PerfilTactico perfilRefineria = new PerfilTactico
        {
            pesoTerreno = 0.5f,
            pesoEnemigos = 0.9f,          // + evita zonas con influencia enemiga
            pesoTension = 0.5f,           // + evita frentes de combate
            pesoRefineriasLibres = -0.3f  // - atrae hacia refinerías sin equipo
        };

        Refineria mejorRefineria = null;
        float mejorPuntuacion = float.NegativeInfinity;

        foreach (var refineria in Blackboard.grid_manager.refinerias)
        {
            if (refineria == null)
                continue;

            if (refineria.owner != TurnType.None)
                continue;

            if (tieneMaterialObjetivo && refineria.material != materialObjetivo)
                continue;

            float distUnidadMasCercana = DistanciaAUnidadIAMasCercana(refineria.transform.position);
            if (float.IsInfinity(distUnidadMasCercana) || distUnidadMasCercana == float.MaxValue)
                continue;

            // 1. Distancia (factor principal): cercano -> ~1, lejano -> tiende a 0
            float puntuacionDistancia = 1f / (1f + distUnidadMasCercana);

            // 2. Influencia enemiga / evaluación táctica en la casilla de la refinería
            float puntuacionTactica = EvaluarTacticaRefineria(refineria, perfilRefineria);

            float puntuacionTotal = (PESO_DISTANCIA * puntuacionDistancia) + (PESO_TACTICO * puntuacionTactica);

            if (puntuacionTotal > mejorPuntuacion)
            {
                mejorPuntuacion = puntuacionTotal;
                mejorRefineria = refineria;
            }
        }

        if (mejorRefineria == null)
            return false;

        Vector2Int objetivoCoords = new Vector2Int(
            Mathf.RoundToInt(mejorRefineria.transform.position.x),
            Mathf.RoundToInt(mejorRefineria.transform.position.y)
        );

        Blackboard.EscribirBlackboard("objetivo_individual", objetivoCoords);
        return true;
    }

    private float EvaluarTacticaRefineria(Refineria refineria, PerfilTactico perfil)
    {
        if (Blackboard.influence_map == null)
            return 0f;

        Vector2Int coords = new Vector2Int(
            Mathf.RoundToInt(refineria.transform.position.x),
            Mathf.RoundToInt(refineria.transform.position.y)
        );

        Tile tile = Blackboard.grid_manager.GetTile(coords);
        if (tile == null)
            return 0f;

        return TacticalEvaluator.EvaluarUtilidadCasilla(
            tile,
            TurnType.AI,
            perfil,
            Blackboard.influence_map
        );
    }

    private float DistanciaAUnidadIAMasCercana(Vector3 posicionRefineria)
    {
        if (Blackboard.lista_unidades_IA == null)
            return float.MaxValue;

        float menorDist = float.MaxValue;

        foreach (Unidad unidad in Blackboard.lista_unidades_IA)
        {
            if (unidad == null)
                continue;

            // Si quieres medir solo desde exploradores, descomenta:
            // if (unidad.ObtenerTipo() != UnitType.Explorador) continue;

            float dist = Vector3.Distance(unidad.transform.position, posicionRefineria);
            if (dist < menorDist)
            {
                menorDist = dist;
            }
        }

        return menorDist;
    }
}

public class General_GestionProduccion : Task
{
    public override void add_hijos()
    {
        hijos.Add(new General_CrearUnidad());
        hijos.Add(new General_ConstruirFabrica());
    }

    public override bool run()
    {
        bool suficiente_economia = Blackboard.lista_unidades_IA.Count > 2 && Blackboard.estado_actual == Estados_IAGeneral.Economia;
        if (Blackboard.lista_unidades_IA != null && suficiente_economia)
            return false;

        foreach (Task c in hijos)
        {
            if (c.run())
                return true;
        }

        return false; // Ninguno pudo ejecutarse
    }
}

public class General_SeNecesitaFabrica : Task
{
    public override void add_hijos()
    {
        hijos.Add(new General_SeNecesitaUnidad());
        hijos.Add(new General_ConstruirFabrica());
    }

    public override bool run()
    {
        foreach (Task c in hijos)
        {
            if (c.run())
                return true;
        }

        return false; // Ninguno pudo ejecutarse
    }
}

public class General_ConstruirFabrica : Task
{
    public override bool run()
    {
        if (Blackboard.gestor_fabricas == null || Blackboard.grid_manager == null)
            return false;

        List<TipoFabrica> fabricasDeseadas = ObtenerPrioridadesFabricas(Blackboard.estado_actual);

        foreach (TipoFabrica tipoFabrica in fabricasDeseadas)
        {
            if (TieneFabricaPropia(tipoFabrica))
                continue;

            if (!TryBuscarTileValidaAlrededorBrasero(out Vector2Int tileObjetivo))
                continue;

            bool construida = Blackboard.gestor_fabricas.ConstruirFabrica(tipoFabrica, tileObjetivo, TurnType.AI);

            if (construida)
            {
                Debug.Log($"IA construyó fábrica: {tipoFabrica} en {tileObjetivo}");
                Blackboard.current_IA_turns--;
                new General_CrearUnidad().run(); // intento crear otra unidad
                return true;
            }
        }

        return false;
    }

    private bool TryBuscarTileValidaAlrededorBrasero(out Vector2Int tileCoords)
    {
        tileCoords = default;

        if (Blackboard.grid_manager == null || Blackboard.influence_map == null)
            return false;

        PerfilTactico perfilConstruccion = new PerfilTactico
        {
            pesoTerreno = 0.5f,
            pesoBraseroAliado = -0.5f,     // Mantiene las fábricas cerca/en tu zona del brasero propio
            pesoRefineriasLibres = -0.4f,  // Prefiere zonas cercanas a recursos libres
            pesoEnemigos = 0.9f,           // Muy lejos de enemigos
            pesoTension = 0.6f,            // Lejos de zonas disputadas
            pesoFabricasAliadas = 0.4f     // Separadas entre sí para no bloquear spawns
        };

        float mejorUtilidad = float.NegativeInfinity;
        bool encontrada = false;

        // Ajusta width / height o GetTile según la API exacta de tu GridManager
        for (int x = 0; x < Blackboard.grid_manager.width; x++)
        {
            for (int y = 0; y < Blackboard.grid_manager.height; y++)
            {
                Vector2Int candidata = new Vector2Int(x, y);
                Tile tile = Blackboard.grid_manager.GetTile(candidata);

                if (!EsTileValidaParaFabrica(tile))
                    continue;

                // Comprobamos también que la casilla derecha (spawn de unidades) esté libre
                Tile tileSpawn = Blackboard.grid_manager.GetTile(candidata + Vector2Int.right);
                if (tileSpawn == null || tileSpawn.taken || tileSpawn.terrainType == TerrainType.Caja)
                    continue;

                float utilidad = TacticalEvaluator.EvaluarUtilidadCasilla(
                    tile,
                    TurnType.AI,
                    perfilConstruccion,
                    Blackboard.influence_map
                );

                if (utilidad > mejorUtilidad)
                {
                    mejorUtilidad = utilidad;
                    tileCoords = candidata;
                    encontrada = true;
                }
            }
        }

        return encontrada;
    }

    private bool EsTileValidaParaFabrica(Tile tile)
    {
        if (tile == null || tile.taken)
            return false;

        if (Blackboard.influence_map != null && Blackboard.influence_map.GetAIVisibility(tile) <= 0f)
            return false;

        if (tile.terrainType == TerrainType.Gotera || tile.terrainType == TerrainType.Caja)
            return false;

        return true;
    }

    private List<TipoFabrica> ObtenerPrioridadesFabricas(Estados_IAGeneral estado)
    {
        switch (estado)
        {
            case Estados_IAGeneral.Economia:
                return new List<TipoFabrica> { TipoFabrica.RelojAveriado };

            case Estados_IAGeneral.Ataque:
                return new List<TipoFabrica> { TipoFabrica.CarpaFeria, TipoFabrica.MaquinaCoser };

            case Estados_IAGeneral.Defensa:
                return new List<TipoFabrica> { TipoFabrica.MaquinaCoser };

            default:
                return new List<TipoFabrica>();
        }
    }

    private bool TieneFabricaPropia(TipoFabrica tipo)
    {
        if (Blackboard.gestor_fabricas.fabricas == null)
            return false;

        foreach (var fabrica in Blackboard.gestor_fabricas.fabricas)
        {
            if (fabrica == null)
                continue;

            if (fabrica.owner == TurnType.AI && fabrica.Tipo == tipo)
                return true;
        }

        return false;
    }
}

public class General_SeNecesitaUnidad : Task
{
    public override bool run()
    {
        if (Blackboard.gestor_fabricas == null ||
            Blackboard.gestor_fabricas.fabricas == null ||
            Blackboard.gestor_unidades == null)
        {
            return false;
        }

        List<UnitType> prioridades = ObtenerPrioridadesUnidades(Blackboard.estado_actual);
        List<UnitType> mezclados = prioridades.OrderBy(_ => Random.value).ToList();

        foreach (UnitType tipoDeseado in mezclados)
        {
            if (SePuedeFabricarUnidad(tipoDeseado))
            {
                Blackboard.EscribirBlackboard("accion_global", tipoDeseado);
                Debug.Log("Escrito en Blackboard (dentro de if)");
                return true;
            }
        }

        /*if (SePuedeFabricarUnidad(UnitType.Peon))
        {
            Blackboard.EscribirBlackboard("accion_global", UnitType.Peon);
            return true;
        }*/

        Debug.Log("Final de funcion. No se ha escrito nada");
        return false;

    }

    private bool SePuedeFabricarUnidad(UnitType tipoUnidad)
    {
        if (!TieneFabricaCompatible(tipoUnidad))
            return false;

        return Blackboard.gestor_unidades.PuedeFabricarUnidad(tipoUnidad, TurnType.AI);
    }

    private bool TieneFabricaCompatible(UnitType tipoUnidad)
    {
        foreach (Fabrica fabrica in Blackboard.gestor_fabricas.fabricas)
        {
            if (fabrica == null || fabrica.owner != TurnType.AI)
                continue;

            FabricaData datos = fabrica.ObtenerDatos();
            if (datos == null || datos.unidades_fabricables == null)
                continue;

            for (int i = 0; i < datos.unidades_fabricables.Length; i++)
            {
                if (datos.unidades_fabricables[i] == tipoUnidad)
                    return true;
            }
        }

        return false;
    }

    private List<UnitType> ObtenerPrioridadesUnidades(Estados_IAGeneral estado)
    {
        switch (estado)
        {
            case Estados_IAGeneral.Economia:
                return new List<UnitType> { UnitType.Aranya, UnitType.Explorador };

            case Estados_IAGeneral.Ataque:
                return new List<UnitType> { UnitType.Vudu, UnitType.Oso, UnitType.Bailarina, UnitType.Mono };

            case Estados_IAGeneral.Defensa:
                return new List<UnitType> { UnitType.Oso, UnitType.Mono, UnitType.Bailarina };

            default:
                return new List<UnitType> { UnitType.Peon };
        }
    }
}

public class General_CrearUnidad : Task
{
    public override bool run()
    {
        if (Blackboard.gestor_fabricas == null ||
            Blackboard.gestor_fabricas.fabricas == null ||
            Blackboard.gestor_unidades == null)
        {
            return false;
        }
        
        if (Blackboard.TryLeerBlackboard("crear_unidad", out UnitType u))
        {
            if (IntentarCrearEnFabricaCompatible(u))
            {
                Blackboard.BorrarBlackboard("crear_unidad");
                Blackboard.current_IA_turns--;
                return true;
            }
        }

        List<UnitType> prioridades = ObtenerPrioridadesUnidades(Blackboard.estado_actual);
        List<UnitType> mezclados = prioridades.OrderBy(_ => Random.value).ToList();

        // 1. Intentar crear según la prioridad del estado actual
        foreach (UnitType tipoDeseado in mezclados)
        {
            if (IntentarCrearEnFabricaCompatible(tipoDeseado)){
                Blackboard.current_IA_turns--;
                return true;
            }
        }

        // 2. Intentar crear un Peon si ninguna de las anteriores pudo hacerse
        //return IntentarCrearEnFabricaCompatible(UnitType.Peon);
        return false;
    }

    private List<UnitType> ObtenerPrioridadesUnidades(Estados_IAGeneral estado)
    {
        switch (estado)
        {
            case Estados_IAGeneral.Economia:
                return new List<UnitType> { UnitType.Aranya, UnitType.Explorador };

            case Estados_IAGeneral.Ataque:
                return new List<UnitType> { UnitType.Vudu, UnitType.Oso, UnitType.Bailarina, UnitType.Mono };

            case Estados_IAGeneral.Defensa:
                return new List<UnitType> { UnitType.Oso, UnitType.Mono, UnitType.Bailarina };

            default:
                return new List<UnitType> { UnitType.Peon };
        }
    }

    private bool IntentarCrearEnFabricaCompatible(UnitType tipoUnidad)
    {
        foreach (Fabrica fabrica in Blackboard.gestor_fabricas.fabricas)
        {
            if (fabrica == null || fabrica.owner != TurnType.AI)
                continue;

            FabricaData datos = fabrica.ObtenerDatos();
            if (datos == null || datos.unidades_fabricables == null)
                continue;

            if (!ContieneUnidad(datos.unidades_fabricables, tipoUnidad))
                continue;


            Vector2Int posicionSpawn = fabrica.posicion + new Vector2Int(1, 0);
            bool puede_crear = Blackboard.gestor_unidades.PuedeFabricarUnidad(tipoUnidad, TurnType.AI);

            if (puede_crear)
            {
                Blackboard.lista_unidades_IA.Add(Blackboard.gestor_unidades.CrearUnidad(tipoUnidad, posicionSpawn, TurnType.AI));
                Debug.Log($"IA creó {tipoUnidad} desde {fabrica.name} en {posicionSpawn}");
                
                return true;
            }
        }

        return false;
    }

    private bool ContieneUnidad(UnitType[] fabricables, UnitType objetivo)
    {
        for (int i = 0; i < fabricables.Length; i++)
        {
            if (fabricables[i] == objetivo)
                return true;
        }
        return false;
    }
}

//----------------------------------------------------------------------------------

//------------------------------
// ATAQUE
//------------------------------

public class General_Ataque : Task //Raiz de ATAQUE
{
    public override void add_hijos()
    {
        hijos.Add(new General_PonerBraseroObjetivo());
    }

    public override bool run()
    {
        foreach (Task c in hijos)
        {
            if (c.run())
                return true;
        }

        return false;
    }
}

public class General_PonerBraseroObjetivo : Task
{

    public override bool run()
    {
        Debug.Log("Atacad brasero");
        Blackboard.PonerEstado(Estados_IAGeneral.Ataque);
        Blackboard.EscribirBlackboard("objetivo_general", Blackboard.brasero_jugador); 
        return true;
    }
}

//----------------------------------------------------------------------------------

//------------------------------
// DEFENSA
//------------------------------

public class General_Defensa : Task //Raiz de DEFENSA
{
    public override void add_hijos()
    {
        hijos.Add(new General_ComprobarEstadoBrasero());
    }

    public override bool run()
    {
        foreach (Task c in hijos)
        {
            if (c.run())
                return true;
        }

        return false;
    }
}

public class General_ComprobarEstadoBrasero : Task //Raiz de DEFENSA
{
    public override void add_hijos()
    {
        hijos.Add(new General_VolverABrasero());
        hijos.Add(new General_SeNecesitaUnidad()); //si nos estan atacando, intentar crear unidades de ataque  
    }

    public override bool run()
    {
        if (!ComprobarBrasero()) {
            Debug.Log("Aqui no hay nadie");
            return false;
        }

        Blackboard.PonerEstado(Estados_IAGeneral.Defensa);

        foreach (Task c in hijos)
        {
            if (!c.run())
                return false;
        }

        return  true;
    }

    private bool ComprobarBrasero() {
        return !(Blackboard.influence_map.GetMaxEnemyProximityToAIBrasero() == 0f); //si es 0, es que no hay nadie -> return false
    }
}

public class General_VolverABrasero : Task
{

    public override bool run()
    {
        Debug.Log("Defended brasero");

        Vector2Int objetivoCoords = new Vector2Int(
            Mathf.RoundToInt(Blackboard.brasero_IA.x + Random.Range(-1, 1)),
            Mathf.RoundToInt(Blackboard.brasero_IA.y + Random.Range(-1, 0))
        );

        while(objetivoCoords == Blackboard.brasero_IA) {
            objetivoCoords = new Vector2Int(
                Mathf.RoundToInt(Blackboard.brasero_IA.x + Random.Range(-1, 1)),
                Mathf.RoundToInt(Blackboard.brasero_IA.y + Random.Range(-1, 0))
            );
        }

        Blackboard.EscribirBlackboard("objetivo_general", Blackboard.brasero_IA); //de momento el brasero enemigo esta en el 30,20, luego habra que cambiarlo a donde toque
        return true;
    }
}