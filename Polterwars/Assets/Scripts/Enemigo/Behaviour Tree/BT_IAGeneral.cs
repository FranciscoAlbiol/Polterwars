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
        hijos.Add(new General_ConstruirFabrica());
        hijos.Add(new General_ComprobarMateriales());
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

public class General_ComprobarMateriales : Task //Comprueba si hay algun material que tenga menos de la cantidad minima
{
    //MIN = lo necesario para poder construir una de cada unidad
    public override bool run()
    {
        int minium_mat = 100;

        //for cada tipo de unidad, si en el matmanager(blackboard ???) tenemos menos del minimo, lo metemos en un array de tuplas o algo
        foreach(Tipos_Material tipo in Blackboard.mat_manager.materiales_IA.Keys) {
            if(tipo != Tipos_Material.Almas) {
                if(!Blackboard.mat_manager.TieneMateriales(minium_mat, tipo, TurnType.AI)) {
                    Blackboard.EscribirBlackboard("material_objetivo", tipo);
                    return true; //de momento solo mira uno idc
                }
            }
        }


        // El array luego se puede ordenar (de mayor a menor) y cogemos el primero

        //Si SI que hay alguna menor que minimo, return true
        //Si NO, return false

        return false;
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
        return Blackboard.gestor_fabricas.ConstruirFabrica(TipoFabrica.RelojAveriado, new Vector2Int(7, 5), TurnType.AI);

        //si no tiene los materiales: return false
        //si la consigue construir: return true
        
    }
}

