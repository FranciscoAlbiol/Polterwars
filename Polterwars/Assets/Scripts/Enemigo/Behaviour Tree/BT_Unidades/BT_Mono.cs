using UnityEngine;
using System.Collections.Generic;


public class MonoC_Behaviour_Tree : Task //raiz
{
    public override void add_hijos()
    {
        // El orden IMPORTA: Se hará primero la de arriba, último la de abajo, etc.
        hijos.Add(new MonoC_ElegirPrioridad());
        hijos.Add(new MonoC_ElegirAtacar());
    }

    public override bool run() // Lo he cambiado a una secuencia -> Decide a dónde desplazarse y luego comprueba si hay alguien a quien atacar (y le ataca)
    {                          // Ya veremos si es mejor invertir el orden, igual sí lo es. Una secuencia sigue hasta que uno da false, si se añaden más hijos pues sigue hasta que o se quede sin hijos o uno de false.
        foreach (Task c in hijos)
        {
            if (!c.run())
                return false;
        }

        return true;
    }

}

public class MonoC_ElegirPrioridad : Task
{
    public override void add_hijos()
    {
        // El orden IMPORTA: de mayor a menor prioridad.
        hijos.Add(new MonoC_ElegirHuir());
        hijos.Add(new MonoC_EjecutarOrdenIA());
        hijos.Add(new MonoC_AvanzarBrasero());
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


public class MonoC_ElegirHuir : Task //Secuencia de huida.
{
    public override void add_hijos()
    {
        hijos.Add(new MonoC_ComprobarVidaBaja());
        hijos.Add(new MonoC_Huir());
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

public class MonoC_ComprobarVidaBaja : Task //Comprueba si su vida es igual o menor al 20% de su vida máxima.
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

public class MonoC_Huir : Task //...Huye.
{
    // Posición del brasero al que quiere huir.
    private readonly Vector2Int posicionBraseroEnemigo = new Vector2Int(30, 20); //coordenadas provisionales

    public override bool run()
    {

        if (unidad == null)
            return false;

        if (unidad.Posicion == posicionBraseroEnemigo)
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

public class MonoC_EjecutarOrdenIA : Task //Devuelve false hasta que tengamos ia general.
{
    public override bool run()
    {
        return false; //grillos
    }
}

//------------------------------
// AVANZAR HACIA EL BRASERO
//------------------------------

public class MonoC_AvanzarBrasero : Task //Por ahora he puesto que el brasero sea 0,0 hasta que tengamos brasero.
{
    private readonly Vector2Int posicionBrasero = new Vector2Int(0, 0);

    public override bool run()
    {
        if (unidad == null)
            return true;

        //Si ya está en el brasero, no se mueve y devuelve true; así el secuenciador no explota. Estar en el brasero directamente será imposible cuando lo creemos, pero por ahora sirve.
        if (unidad.Posicion == posicionBrasero)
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
            return true;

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

        Debug.Log("Bailarina avanzando hacia el brasero: " +
            caminoMovimiento[caminoMovimiento.Count - 1]);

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

public class MonoC_Atacar : Task   //literalmente atacar
{

    public Unidad unidad_atacada = null;

    public List<Unidad> unidades_atacadas = new List<Unidad>();

    public override bool run()
    {

        Debug.Log("Voy a atacar lmao");

        if (unidad == null || unidades_atacadas == null || unidades_atacadas.Count == 0)
        {
            Debug.LogError("No hay unidades para atacar");
            return false;
        }

        int ataque_unidad = unidad.ObtenerAtaque();
        unidad_atacada.PerderVida(ataque_unidad);
        if (unidad_atacada.ObtenerTipo() == UnitType.Vudu) unidad.PerderVida(ataque_unidad);
        

        //huh?

        foreach (Unidad u in unidades_atacadas)
        {
            if (u != null)
            {
                Debug.Log(u.ObtenerDatos().tipo);
                u.PerderVida(ataque_unidad);
            }
        }



        unidades_atacadas.Clear();
        return true;
    }
}

public class MonoC_ComprobarEnemigosRango : Task
{
    private MonoC_Atacar nodoAtacar;

    public MonoC_ComprobarEnemigosRango(MonoC_Atacar nodoAtacar)
    {
        this.nodoAtacar = nodoAtacar;
    }

    public override bool run()
    {
        if (unidad == null || GameManager.gameManager == null || GameManager.gameManager.lista_unidades_jugador == null)
            return false;

        int alcance_atacante = unidad.ObtenerAlcance();

        Vector2Int[] direcciones = {
            Vector2Int.up,
            Vector2Int.down,
            Vector2Int.left,
            Vector2Int.right
        };

        List<Unidad> mejoresObjetivos = new List<Unidad>();

        // Evaluamos las 4 direcciones y nos quedamos con el cono que golpee a más enemigos
        foreach (Vector2Int dir in direcciones)
        {
            HashSet<Vector2Int> radio_ataque = ObtenerRango(unidad.Posicion, alcance_atacante, dir);
            List<Unidad> objetivosEnDireccion = new List<Unidad>();

            foreach (Unidad u in GameManager.gameManager.lista_unidades_jugador)
            {
                if (u != null && radio_ataque.Contains(u.Posicion))
                {
                    objetivosEnDireccion.Add(u);
                }
            }

            if (objetivosEnDireccion.Count > mejoresObjetivos.Count)
            {
                mejoresObjetivos = objetivosEnDireccion;
            }
        }

        if (mejoresObjetivos.Count > 0)
        {
            SetUnidadesAtacadas(mejoresObjetivos);
            return true;
        }

        return false; // no habia unidades en rango
    }

    private HashSet<Vector2Int> ObtenerRango(Vector2Int origen, int alcance, Vector2Int dir)
    {
        HashSet<Vector2Int> casillasValidas = new HashSet<Vector2Int>();
        Vector2Int perpendicular = new Vector2Int(dir.y, -dir.x);

        for (int distancia = 1; distancia <= alcance; distancia++)
        {
            int amplitud = distancia - 1;
            Vector2Int centroFila = origen + (dir * distancia);

            for (int lado = -amplitud; lado <= amplitud; lado++)
            {
                Vector2Int pos = centroFila + (perpendicular * lado);
                casillasValidas.Add(pos);
            }
        }

        return casillasValidas;
    }

    private void SetUnidadesAtacadas(List<Unidad> objetivos)
    {
        if (nodoAtacar != null)
        {
            nodoAtacar.unidades_atacadas = objetivos;
        }
    }
}

public class MonoC_ElegirAtacar : Task
{
    private MonoC_Atacar nodoAtacar;

    public override void add_hijos()
    {
        nodoAtacar = new MonoC_Atacar();
        var comprobarEnemigos = new MonoC_ComprobarEnemigosRango(nodoAtacar);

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