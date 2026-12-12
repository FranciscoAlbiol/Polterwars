using UnityEngine;
using System.Collections.Generic;
using static Bailarina_Atacar;


public class Bailarina_Behaviour_Tree : Task //raiz
{
    public override void add_hijos()
    {
        // El orden IMPORTA: Se har� primero la de arriba, �ltimo la de abajo, etc.
        hijos.Add(new Bailarina_ElegirPrioridad());
        hijos.Add(new Bailarina_ElegirAtacar());
    }

    public override bool run() // Lo he cambiado a una secuencia -> Decide a d�nde desplazarse y luego comprueba si hay alguien a quien atacar (y le ataca)
    {                          // Ya veremos si es mejor invertir el orden, igual s� lo es. Una secuencia sigue hasta que uno da false, si se a�aden m�s hijos pues sigue hasta que o se quede sin hijos o uno de false.
        foreach (Task c in hijos)
        {
            if (!c.run())
                return false;
        }

        return true;
    }
}

public class Bailarina_ElegirPrioridad : Task
{
    public override void add_hijos()
    {
        // El orden IMPORTA: de mayor a menor prioridad.
        hijos.Add(new Bailarina_ElegirHuir());
        hijos.Add(new Bailarina_EjecutarOrdenIA());
        hijos.Add(new Bailarina_AvanzarBrasero());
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

//----------------------------------------------------------------------------------

//------------------------------
// HUIDA
//------------------------------

public class Bailarina_ElegirHuir : Task //Secuencia de huida.
{
    public override void add_hijos()
    {
        hijos.Add(new Bailarina_ComprobarVidaBaja());
        hijos.Add(new Bailarina_Huir());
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

public class Bailarina_ComprobarVidaBaja : Task //Comprueba si su vida es igual o menor al 20% de su vida m�xima.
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

public class Bailarina_Huir : Task //...Huye.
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
// CUMPLIR �RDENES DELA IA GENERAL
//------------------------------

public class Bailarina_EjecutarOrdenIA : Task //Devuelve false hasta que tengamos ia general.
{
    public override bool run()
    {
        return false; //grillos
    }
}

//------------------------------
// AVANZAR HACIA EL BRASERO
//------------------------------

public class Bailarina_AvanzarBrasero : Task //Por ahora he puesto que el brasero sea 0,0 hasta que tengamos brasero.
{
    private readonly Vector2Int posicionBrasero = new Vector2Int(0, 0);

    public override bool run()
    {
        if (unidad == null)
            return true;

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

        //Est� todo puesto a true porque si este bicho devuelve false entonces nunca har� la comprobaci�n de ataque despu�s. Solo da false si unidad es null.
    }
}



public class Bailarina_Atacar : Task
{
    public Unidad unidad_atacada = null;

    public override bool run()
    {

        Debug.Log("estoy atacando lmao");
        if (unidad == null || unidad_atacada == null)
        {
            Debug.LogError("No hay unidad para atacar");
            return false;
        }

        Debug.Log(unidad_atacada.ObtenerDatos().tipo);
        int ataque_unidad = unidad.ObtenerAtaque();
        unidad_atacada.PerderVida(ataque_unidad);
        if (unidad_atacada.ObtenerTipo() == UnitType.Vudu) unidad.PerderVida(ataque_unidad);
       

        unidad_atacada = null;
        return true;
    }

    public class Bailarina_ComprobarEnemigosRango : Task
    {
        private Bailarina_Atacar nodoAtacar;

        public Bailarina_ComprobarEnemigosRango(Bailarina_Atacar nodoAtacar)
        {
            this.nodoAtacar = nodoAtacar;
        }

        public override bool run()
        {
            if (unidad == null || GameManager.gameManager == null || GameManager.gameManager.lista_unidades_jugador == null)
                return false;

            int alcance_atacante = unidad.ObtenerAlcance();
            HashSet<Vector2Int> casillasEnRango = ObtenerRango(unidad.Posicion, alcance_atacante);

            if (casillasEnRango.Count == 0)
                return false;

            foreach (Unidad u in GameManager.gameManager.lista_unidades_jugador)
            {
                if (u != null && casillasEnRango.Contains(u.Posicion))
                {
                    SetUnidadAtacada(u);
                    return true;
                }
            }

            return false;
        }


        private HashSet<Vector2Int> ObtenerRango(Vector2Int origen, int alcance)
        {
            HashSet<Vector2Int> casillasValidas = new HashSet<Vector2Int>();

            for (int x = -alcance; x <= alcance; x++)
            {
                for (int y = -alcance; y <= alcance; y++)
                {
                    if (x == 0 && y == 0)
                        continue;

                    casillasValidas.Add(origen + new Vector2Int(x, y));
                }
            }

            return casillasValidas;
        }

        private void SetUnidadAtacada(Unidad u)
        {
            if (nodoAtacar != null)
            {
                nodoAtacar.unidad_atacada = u;
            }
        }
    }

    public class Bailarina_ElegirAtacar : Task
    {
        private Bailarina_Atacar nodoAtacar;

        public override void add_hijos()
        {
            nodoAtacar = new Bailarina_Atacar();
            var comprobarEnemigos = new Bailarina_ComprobarEnemigosRango(nodoAtacar);

            hijos.Add(comprobarEnemigos);
            hijos.Add(nodoAtacar);
        }

        public override bool run() // SECUENCIA
        {
            foreach (Task c in hijos)
            {
                c.unidad = this.unidad;
                if (!c.run())
                    return false;
            }

            return true;
        }
    }
}