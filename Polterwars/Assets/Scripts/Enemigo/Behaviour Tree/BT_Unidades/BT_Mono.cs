using UnityEngine;
using System.Collections.Generic;


public class Mono_Behaviour_Tree : Task //raiz
{
    private Mono_ElegirAtacar nodoAtacar; //nuevo
    private Mono_ElegirPrioridad nodoPrioridad; //nuevo

      public override void add_hijos()
    {
        nodoAtacar = new Mono_ElegirAtacar();
        nodoPrioridad = new Mono_ElegirPrioridad();

        hijos.Add(nodoAtacar);
        hijos.Add(nodoPrioridad);
    }

    public override bool EjecutarAtaque()
    {
        if (unidad == null || unidad.haAtacado)
            return false;

        return nodoAtacar.run();
    }

    public override bool EjecutarPrioridad()
    {
        if (unidad == null || unidad.haMovido)
            return false;

        return nodoPrioridad.run();
    }

}

public class Mono_ElegirPrioridad : Task
{
    public override void add_hijos()
    {
        // El orden IMPORTA: de mayor a menor prioridad.
        hijos.Add(new Mono_ElegirHuir());
        hijos.Add(new Mono_EjecutarOrdenIA());
        hijos.Add(new Mono_AvanzarBrasero());
    }

    public override bool run() // SELECTOR
    {
        foreach (Task c in hijos)
        {
            if (c.run())
                return true;
        }

        return false;
    }
}


public class Mono_ElegirHuir : Task //Secuencia de huida.
{
    public override void add_hijos()
    {
        hijos.Add(new Mono_ComprobarVidaBaja());
        hijos.Add(new Mono_Huir());
    }

    public override bool run()
    {
        foreach (Task c in hijos)
        {
            if (!c.run())
                return false;
        }

        return true;
    }
}

public class Mono_ComprobarVidaBaja : Task //Comprueba si su vida es igual o menor al 20% de su vida máxima.
{
    public override bool run()
    {
        if (unidad == null)
            return false;

        int vidaMaxima = unidad.ObtenerVidaMax();

        if (vidaMaxima <= 0)
            return false;

        return unidad.vida_actual <= vidaMaxima * 0.2f;
    }
}

public class Mono_Huir : Task //...Huye.
{
    // Posición del brasero al que quiere huir.
    private readonly Vector2Int posicionBraseroEnemigo = new Vector2Int(40,40); //coordenadas provisionales

    public override bool run()
    {

        if (unidad == null)
            return false;

        if (unidad.Posicion == posicionBraseroEnemigo)
            return true;

        ControladorMovimiento controlador = unidad.controlador;
        GridDatos gridDatos = controlador.ObtenerDatosGrid();

        List<Vector2Int> camino = AStar.CalcularCamino(
            gridDatos,
            unidad.Posicion,
            posicionBraseroEnemigo,
            unidad,
            unidad.ObtenerDatos().perfilHuida,
            controlador.influenceMapManager
        );

        if (camino == null || camino.Count < 2)
            return false;

        List<Vector2Int> caminoMovimiento = new List<Vector2Int>();
        caminoMovimiento.Add(unidad.Posicion);

        int pmRestantes = unidad.PuntosMovimiento;
        UnitData datos = unidad.ObtenerDatos();

        foreach (Vector2Int casilla in camino)
        {
            if (casilla == unidad.Posicion)
                continue;

            NodoGrid nodo = gridDatos.ObtenerNodo(casilla);
            if (nodo == null || nodo.Ocupado)
                break;

            int costePaso = CostesPM.ObtenerCoste(datos, nodo.Terreno);
            if (costePaso < 0 || costePaso > pmRestantes)
                break;

            pmRestantes -= costePaso;
            caminoMovimiento.Add(casilla);
        }

        if (caminoMovimiento.Count <= 1)
            return false;

        Debug.Log("Mono: Huyendo hacia el brasero: " +
            caminoMovimiento[caminoMovimiento.Count - 1]);

        unidad.MoverA(caminoMovimiento);

        return true;
    }
}


//------------------------------
// CUMPLIR ÓRDENES DELA IA GENERAL
//------------------------------

public class Mono_EjecutarOrdenIA : Task //Lee de la Blackboard de la IA General y, si existe, la ejecuta.
{
    public override bool run()
    {
        Task tarea_IA_general;
        Vector2Int pos_IA_general;

        if (Blackboard.TryLeerBlackboard("objetivo_individual", out pos_IA_general))
        {
            if (pos_IA_general != null)
            {
                Blackboard.BorrarBlackboard("objetivo_individual");
                Blackboard.EscribirBlackboard("objetivo_" + unidad.Id, true);
                GoTo(pos_IA_general);
                return true;
            }
        }

        return false;
    }

    private bool GoTo(Vector2Int pos)
    {

        if (unidad == null)
            return false;

        if (unidad.Posicion == pos)
            return true;

        ControladorMovimiento controlador = unidad.controlador;
        GridDatos gridDatos = controlador.ObtenerDatosGrid();

        RadioAccion radioAccion = Dijkstra.CalcularRadio(
            gridDatos,
            unidad.Posicion,
            unidad,
            unidad.PuntosMovimiento
        );

        if (radioAccion == null)
            return false;

        List<Vector2Int> camino = AStar.CalcularCamino(
            gridDatos,
            unidad.Posicion,
            pos,
            unidad,
            CriterioTactico.EvitarEnemigos,
            controlador.influenceMapManager
        );

        if (camino == null || camino.Count < 2)
            return false;

        Vector2Int destino = unidad.Posicion;
        int pmRestantes = unidad.PuntosMovimiento;
        UnitData datos = unidad.ObtenerDatos();

        foreach (Vector2Int casilla in camino)
        {
            if (casilla == unidad.Posicion)
                continue;

            NodoGrid nodo = gridDatos.ObtenerNodo(casilla);
            if (nodo == null || nodo.Ocupado)
                break;

            int costePaso = CostesPM.ObtenerCoste(datos, nodo.Terreno);
            if (costePaso < 0 || costePaso > pmRestantes)
                break;

            pmRestantes -= costePaso;
            destino = casilla;
        }

        if (destino == unidad.Posicion)
            return false;

        Debug.Log(unidad.Id + ": Yendo a posición indicada por IA General: " + destino);

        unidad.MoverA(destino);

        return true;
    }
}


//------------------------------
// AVANZAR HACIA EL BRASERO
//------------------------------

public class Mono_AvanzarBrasero : Task //Por ahora he puesto que el brasero sea 0,0 hasta que tengamos brasero.
{
    private readonly Vector2Int posicionBrasero = new Vector2Int(4, 4);

    public override bool run()
    {
        if (unidad == null)
            return true;

        //Si ya está en el brasero, no se mueve y devuelve true; así el secuenciador no explota. Estar en el brasero directamente será imposible cuando lo creemos, pero por ahora sirve.
        if (unidad.Posicion == posicionBrasero)
            return true;

        ControladorMovimiento controlador = unidad.controlador;
        GridDatos gridDatos = controlador.ObtenerDatosGrid();

        List<Vector2Int> camino = AStar.CalcularCamino(
            gridDatos,
            unidad.Posicion,
            posicionBrasero,
            unidad,
            unidad.ObtenerDatos().perfilAvance,
            controlador.influenceMapManager
        );

        if (camino == null || camino.Count < 2)
            return true;

        List<Vector2Int> caminoMovimiento = new List<Vector2Int>();
        caminoMovimiento.Add(unidad.Posicion);

        int pmRestantes = unidad.PuntosMovimiento;
        UnitData datos = unidad.ObtenerDatos();

        foreach (Vector2Int casilla in camino)
        {
            if (casilla == unidad.Posicion)
                continue;

            NodoGrid nodo = gridDatos.ObtenerNodo(casilla);
            if (nodo == null || nodo.Ocupado)
                break;

            int costePaso = CostesPM.ObtenerCoste(datos, nodo.Terreno);
            if (costePaso < 0 || costePaso > pmRestantes)
                break;

            pmRestantes -= costePaso;
            caminoMovimiento.Add(casilla);
        }

        if (caminoMovimiento.Count <= 1)
            return true;

        unidad.MoverA(caminoMovimiento);

        return true;

        //Está todo puesto a true porque si este bicho devuelve false entonces nunca hará la comprobación de ataque después. Solo da false si unidad es null.
    }
}
//----------------------------------------------------------------------------------
//------------------------------
// ATAQUE DEL MONO
//-----------------------------

//* Si tengo a alguien al lado, le ataco

public class Mono_Atacar : Task
{
    public List<Unidad> unidades_atacadas = new List<Unidad>();
    public Fabrica fabrica_atacada = null;

    public override bool run()
    {
        Debug.Log("MONO: ¡Voy a atacar!");

        if (unidad == null || unidad.haAtacado)
            return false;

        int ataque_unidad = unidad.ObtenerAtaque();
        bool realizoAtaque = false;

        // Atacar todas las unidades del cono.
        foreach (Unidad u in unidades_atacadas)
        {
            if (u == null)
                continue;

            u.PerderVida(ataque_unidad);
            realizoAtaque = true;

            // Represalia si ataca a un Vudú.
            if (u.ObtenerTipo() == UnitType.Vudu && unidad != null)
                unidad.PerderVida(ataque_unidad);
        }

        // Atacar fábrica o brasero.
        if (fabrica_atacada != null)
        {
            fabrica_atacada.PerderVida(ataque_unidad);
            realizoAtaque = true;
        }

        unidades_atacadas.Clear();
        fabrica_atacada = null;

        if (!realizoAtaque)
            return false;

        if (unidad != null)
            unidad.haAtacado = true;

        return true;
    }
}

// public class MonoC_ComprobarEnemigosRango : Task
// {
//     private MonoC_Atacar nodoAtacar;

//     public MonoC_ComprobarEnemigosRango(MonoC_Atacar nodoAtacar)
//     {
//         this.nodoAtacar = nodoAtacar;
//     }

//     public override bool run()
//     {
//         if (unidad == null || GameManager.gameManager == null || GameManager.gameManager.lista_unidades_jugador == null)
//             return false;

//         int alcance_atacante = unidad.ObtenerAlcance();

//         Vector2Int[] direcciones = {
//             Vector2Int.up,
//             Vector2Int.down,
//             Vector2Int.left,
//             Vector2Int.right
//         };

//         List<Unidad> mejoresObjetivos = new List<Unidad>();

//         // Evaluamos las 4 direcciones y nos quedamos con el cono que golpee a más enemigos
//         foreach (Vector2Int dir in direcciones)
//         {
//             HashSet<Vector2Int> radio_ataque = ObtenerRango(unidad.Posicion, alcance_atacante, dir);
//             List<Unidad> objetivosEnDireccion = new List<Unidad>();

//             foreach (Unidad u in GameManager.gameManager.lista_unidades_jugador)
//             {
//                 if (u != null && radio_ataque.Contains(u.Posicion))
//                 {
//                     objetivosEnDireccion.Add(u);
//                 }
//             }

//             if (objetivosEnDireccion.Count > mejoresObjetivos.Count)
//             {
//                 mejoresObjetivos = objetivosEnDireccion;
//             }
//         }

//         if (mejoresObjetivos.Count > 0)
//         {
//             SetUnidadesAtacadas(mejoresObjetivos);
//             return true;
//         }

//         return false; // no habia unidades en rango
//     }

//     private HashSet<Vector2Int> ObtenerRango(Vector2Int origen, int alcance, Vector2Int dir)
//     {
//         HashSet<Vector2Int> casillasValidas = new HashSet<Vector2Int>();
//         Vector2Int perpendicular = new Vector2Int(dir.y, -dir.x);

//         for (int distancia = 1; distancia <= alcance; distancia++)
//         {
//             int amplitud = distancia - 1;
//             Vector2Int centroFila = origen + (dir * distancia);

//             for (int lado = -amplitud; lado <= amplitud; lado++)
//             {
//                 Vector2Int pos = centroFila + (perpendicular * lado);
//                 casillasValidas.Add(pos);
//             }
//         }

//         return casillasValidas;
//     }

//     private void SetUnidadesAtacadas(List<Unidad> objetivos)
//     {
//         if (nodoAtacar != null)
//         {
//             nodoAtacar.unidades_atacadas = objetivos;
//         }
//     }
// }

public class Mono_ComprobarEnemigosRango : Task
{
    private Mono_Atacar nodoAtacar;

    public Mono_ComprobarEnemigosRango(Mono_Atacar nodoAtacar)
    {
        this.nodoAtacar = nodoAtacar;
    }

    public override bool run()
    {
        if (unidad == null)
            return false;

        // Limpiar los objetivos anteriores.
        nodoAtacar.unidades_atacadas.Clear();
        nodoAtacar.fabrica_atacada = null;

        int alcance = unidad.ObtenerAlcance();

        Vector2Int[] direcciones =
        {
            Vector2Int.up,
            Vector2Int.down,
            Vector2Int.left,
            Vector2Int.right
        };

        GridManager gridManager =
            UnityEngine.Object.FindObjectOfType<GridManager>();

        List<Unidad> mejoresObjetivos = new List<Unidad>();
        Fabrica mejorFabrica = null;

        int mejorPuntuacion = 0;

        foreach (Vector2Int dir in direcciones)
        {
            HashSet<Vector2Int> radioAtaque =
                ObtenerRango(unidad.Posicion, alcance, dir);

            List<Unidad> objetivosEnDireccion = new List<Unidad>();

            Fabrica fabricaEnDireccion = null;

            // 1. Buscar unidades enemigas
            if (GameManager.gameManager != null &&
                GameManager.gameManager.lista_unidades_jugador != null)
            {
                foreach (Unidad u in GameManager.gameManager.lista_unidades_jugador)
                {
                    if (u == null || u.owner == unidad.owner)
                        continue;

                    if (radioAtaque.Contains(u.Posicion))
                    {
                        objetivosEnDireccion.Add(u);
                    }
                }
            }

            // 2. Buscar fábricas enemigas
            if (gridManager != null && gridManager.fabricas != null)
            {
                foreach (Fabrica f in gridManager.fabricas)
                {
                    if (f == null || f.owner == unidad.owner)
                        continue;

                    if (radioAtaque.Contains(f.posicion))
                    {
                        fabricaEnDireccion = f;
                        break;
                    }
                }
            }

            // 3. Buscar el brasero enemigo
            if (gridManager != null)
            {
                Brasero braseroEnemigo = unidad.owner == TurnType.AI
                    ? gridManager.brasero_jugador
                    : gridManager.brasero_IA;

                if (braseroEnemigo != null &&
                    braseroEnemigo.FabricaBrasero != null &&
                    radioAtaque.Contains(braseroEnemigo.posicion))
                {
                    fabricaEnDireccion = braseroEnemigo.FabricaBrasero;
                }
            }

            // Elegir la dirección con más objetivos
            int puntuacion = objetivosEnDireccion.Count;

            if (fabricaEnDireccion != null)
                puntuacion++;

            if (puntuacion > mejorPuntuacion)
            {
                mejorPuntuacion = puntuacion;
                mejoresObjetivos = objetivosEnDireccion;
                mejorFabrica = fabricaEnDireccion;
            }
        }

        if (mejorPuntuacion > 0)
        {
            nodoAtacar.unidades_atacadas = mejoresObjetivos;
            nodoAtacar.fabrica_atacada = mejorFabrica;

            return true;
        }

        return false;
    }

    private HashSet<Vector2Int> ObtenerRango(
        Vector2Int origen,
        int alcance,
        Vector2Int dir)
    {
        HashSet<Vector2Int> casillasValidas =
            new HashSet<Vector2Int>();

        Vector2Int perpendicular =
            new Vector2Int(dir.y, -dir.x);

        for (int distancia = 1; distancia <= alcance; distancia++)
        {
            int amplitud = distancia - 1;

            Vector2Int centroFila = origen + (dir * distancia);

            for (int lado = -amplitud; lado <= amplitud; lado++)
            {
                Vector2Int pos =
                    centroFila + (perpendicular * lado);

                casillasValidas.Add(pos);
            }
        }

        return casillasValidas;
    }
}

public class Mono_ElegirAtacar : Task
{
    private Mono_Atacar nodoAtacar;

    public override void add_hijos()
    {
        nodoAtacar = new Mono_Atacar();
        var comprobarEnemigos = new Mono_ComprobarEnemigosRango(nodoAtacar);

        // El orden importa: primero comprobar, luego atacar
        hijos.Add(comprobarEnemigos);
        hijos.Add(nodoAtacar);
    }

    public override bool run() // SECUENCIA
    {
        foreach (Task c in hijos)
        {
            if (!c.run())
                return false; // Si alguna condicion o accion falla, corta la secuencia
        }

        return true;
    }
}