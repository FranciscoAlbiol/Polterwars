using UnityEngine;
using System.Collections.Generic;


public class IAGeneral_Behaviour_Tree : Task // raiz
{
    public override void add_hijos()
    {
        hijos.Add(new General_Economia());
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

//----------------------------------------------------------------------------------

//------------------------------
// ECONOMIA
//------------------------------

public class General_Economia : Task //Raiz de ECONOMIA
{
    public override void add_hijos()
    {
        hijos.Add(new General_SeNecesitanMateriales());
        hijos.Add(new General_ConstruirFabrica());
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
        return true;


        return false;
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
    public override bool run()
    {
        bool tieneMaterialObjetivo = Blackboard.TryLeerBlackboard("material_objetivo", out Tipos_Material materialObjetivo);

        Refineria mejorRefineria = null;
        float mejorDistancia = float.MaxValue;

        foreach (var refineria in Blackboard.grid_manager.refinerias)
        {
            if (refineria == null)
                continue;

            if (refineria.owner != TurnType.None)
                continue;

            if (tieneMaterialObjetivo && refineria.material != materialObjetivo)
                continue;

            float distUnidadMasCercana = DistanciaAUnidadIAMasCercana(refineria.transform.position);
            if (distUnidadMasCercana < mejorDistancia)
            {
                mejorDistancia = distUnidadMasCercana;
                mejorRefineria = refineria;
            }
        }

        if (mejorRefineria == null)
            return false;

        OrdenUnidad orden = new OrdenUnidad
        {
            tipo = TipoOrdenUnidad.IrAObjetivo,
            posicion_objetivo = new Vector2Int((int)mejorRefineria.transform.position.x, (int)mejorRefineria.transform.position.y),
            prioridad = 1,
            cancelablePorDefensa = true
        };

        Blackboard.EscribirBlackboard("objetivo", orden);
        return true;
    }

    private float DistanciaAUnidadIAMasCercana(Vector3 posicionRefineria)
    {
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


public class General_ConstruirFabrica : Task
{
    /*
    public enum TipoFabrica
    {
        RelojAveriado,
        CarpaFeria,
        MaquinaCoser,
        Brasero
    }
    */

    public override bool run()
    {
        //elige una tile (de momento se la voy a dar para como. asegurarme de que funciona lo basico)
        //intenta construir una fabrica
        Debug.Log("IA INTENTANDO CONSTRUIR UNA FABRICA");
        
        //si no tiene los materiales: return false
        //si la consigue construir: return true
        //return Blackboard.gestor_fabricas.ConstruirFabrica(TipoFabrica.RelojAveriado, new Vector2Int(7, 5), TurnType.AI);

        //DEBUG
        Blackboard.gestor_fabricas.ConstruirFabrica(TipoFabrica.RelojAveriado, new Vector2Int(7, 5), TurnType.AI);
        Task prueba = new General_CrearUnidad();
        prueba.run();

        return true;
        
    }
}

public class General_CrearUnidad : Task
{
    public override bool run() {
        FabricaData datos_fabrica = null;
        Fabrica fabrica_actual = null;

        foreach (Fabrica fabrica in Blackboard.gestor_fabricas.fabricas) {
            if(fabrica.owner == TurnType.AI) {
                datos_fabrica = fabrica.ObtenerDatos();
                fabrica_actual = fabrica;
                break;
            }
        }

        UnitType[] lista_unidades_fabrica = datos_fabrica.unidades_fabricables;

        //a la hora de crear las unidades, tendra que mirar si tiene posiciones disponibles alrededor (eso ya lo hace creo la fabrica al crearlas (will check)) 
        Blackboard.gestor_unidades.CrearUnidad(lista_unidades_fabrica[0], fabrica_actual.posicion + new Vector2Int(1,0), TurnType.AI);

        return true;
    }
    
}

