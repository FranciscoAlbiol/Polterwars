using UnityEngine;
using System.Collections.Generic;
using System.Collections;

public class GridManager : MonoBehaviour
{
    [SerializeField] private int width, height;
    [SerializeField] private Tile tilePrefab;
    [SerializeField] private Transform camera;

    public TerrenosMapa mapa;

    private Dictionary<Vector2, Tile> tiles;

    public List<Refineria> refinerias;
    public List<Fabrica> fabricas = new List<Fabrica>();

    [SerializeField] private GameObject refineria_prefab;

    [HideInInspector]
    public Brasero brasero_jugador;
    [HideInInspector]
    public Brasero brasero_IA;
    

    void Awake() {
        GenerateGrid();
    }

    void GenerateGrid() {
        tiles = new Dictionary<Vector2, Tile>();
        for (int i = 0; i < width; i++) {
            for (int j = 0; j < height; j++) {
                var spawnedTile = Instantiate(tilePrefab, new Vector3(i, j), Quaternion.identity);
                spawnedTile.name = $"Tile {i}{j}";
                //prueba
                TerrainType terreno = mapa.GetTerreno(j,i);

                //NIEBLA COMENTADA MIENTRAS FRAN TRABAJA EN LAS UNIDADES DE LOS ENEMIGOS
                /*if (j >= height / 2)
                {
                    spawnedTile.Tapar(true);
                }*/

                spawnedTile.SetTerrain(terreno);
                //prueba
                bool isOffset = (i + j) % 2 == 1;
                spawnedTile.setTileColor(isOffset);

                tiles[new Vector2(i, j)] = spawnedTile;
            }
        }

        Generar_Refinerias();

        camera.position = new Vector3((float)width/2 - 0.5f, (float)height/2 - 0.5f, -10);
    }

    private void Generar_Refinerias() {
        Tipos_Material[] materialesRefineria =
    {
        Tipos_Material.Madera,
        Tipos_Material.Hojalata,
        Tipos_Material.Algodon
    };

        foreach (Tipos_Material material in materialesRefineria)
        {
            int cantidad = Random.Range(2, 9); // Entre 2 y 8 (el 9 es exclusivo)

            for (int i = 0; i < cantidad; i++)
            {
                Tile tile = get_random_tile();
                while (tile.terrainType != TerrainType.Suelo || tile.taken)
                {
                    tile = get_random_tile();
                }

                Vector2 posicion = new Vector2(
                    tile.transform.position.x,
                    tile.transform.position.y
                );

                tile.taken = true;
                var spawnedRefineria = Instantiate(refineria_prefab, posicion, Quaternion.identity);
                spawnedRefineria.GetComponent<Refineria>().Configurar(material);
            }
        }

    }

    public void Add_Brasero(TurnType player, Brasero brasero) {
        if (player == TurnType.Player){
            brasero_jugador = brasero;
            print("Brasero de jugador asignado !");
        }
        else
            brasero_IA = brasero;
    }

    public void Ocupar_Posicion(Vector2Int posicion) {
        Vector2 posicion_v2 = posicion;
        //print("Posicion ocupada: " + posicion_v2);

        Tile casilla_ocupada = tiles[posicion_v2];
        casilla_ocupada.taken = true;
    }

    public void Liberar_Posicion(Vector2Int posicion)
    {
        Vector2 posicion_v2 = posicion;

        Tile casilla = GetTile(posicion_v2);

        if (casilla == null)
            return;

        casilla.taken = false;
    }

    public bool CasillaDisponible(Vector2Int posicion)
    {
        Tile tile = GetTile(posicion);

        if (tile == null)
            return false;

        return !tile.taken;
    }

    public Tile GetTile(Vector2 pos) {
        if(tiles.TryGetValue(pos, out var tile)) {
            return tile;
        }

        //print("No hay una celda en esa posicion");
        return null;
    }

    public List<Tile> GetAllTiles()
    {
        return new List<Tile>(tiles.Values);
    }

    public Tile get_random_tile() {
        int x = Random.Range(0, width);
        int y = Random.Range(0, height);

        return tiles[new Vector2(x,y)];

    }
}
