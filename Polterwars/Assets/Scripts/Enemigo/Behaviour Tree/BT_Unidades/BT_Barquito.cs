using UnityEngine;
using System.Collections.Generic;
public class Barquito_Behaviour_Tree : Task
{
    public override void add_hijos()
    {
        hijos.Add(new Barquito_ElegirSobrevivir());
       // hijos.Add(new Barquito_ElegirAtacar());
       // hijos.Add(new Barquito_ElegirCumplirObjetivo());
        //hijos.Add(new Barquito_ElegirExplorar());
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

    public class Barquito_ElegirSobrevivir : Task
    {
        public override void add_hijos()
        {
            hijos.Add(new Barquito_ComprobarPeligro());
            hijos.Add(new Barquito_Escapar());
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

    public class Barquito_ComprobarPeligro : Task
    {
        public override bool run()
        {
            ControladorMovimiento controlador = unidad.controlador;

            Vector2Int posicion = unidad.Posicion;

            Tile tileActual = controlador.ObtenerTile(posicion);

            if (tileActual == null)
                return false;

            return controlador.influenceMapManager.GetPlayerInfluence(tileActual) > 0;
        }
    }

    public class Barquito_Escapar : Task
    {
        public override bool run()
        {
            ControladorMovimiento controlador = unidad.controlador;
            GridDatos gridDatos = controlador.ObtenerDatosGrid();

            RadioAccion radio = Dijkstra.CalcularRadio(
                gridDatos,
                unidad.Posicion,
                unidad,
                unidad.PuntosMovimiento
            );

            if (radio == null)
                return false;

            Tile mejorTile = null;
            float menorInfluencia = float.MaxValue;

            foreach (var par in radio.Costes)
            {
                Vector2Int posicion = par.Key;

                if (posicion == unidad.Posicion || par.Value <= 0)
                    continue;

                Tile tile = controlador.ObtenerTile(posicion);

                if (tile == null)
                    continue;

                float influencia =
                    controlador.influenceMapManager.GetPlayerInfluence(tile);

                if (influencia < menorInfluencia)
                {
                    menorInfluencia = influencia;
                    mejorTile = tile;
                }
            }

            if (mejorTile == null)
                return false;

            //unidad.MoverA(mejorTile.);

            return true;
        }
    }
}