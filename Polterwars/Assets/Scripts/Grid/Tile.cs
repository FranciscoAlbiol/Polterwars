using UnityEngine;
using System;
using System.Collections.Generic;
using UnityEngine.EventSystems;

public class Tile : MonoBehaviour
{
    [Serializable]
    public struct ListElement {
        public TerrainType tipo;
        public TerrainData data;
    }


    [SerializeField] private Color baseColor, offsetColor;
    [SerializeField] private SpriteRenderer renderer;
    [SerializeField] private GameObject highlight;
    [SerializeField] private SpriteRenderer highlightRenderer;
    [SerializeField] private GameObject mouseHighlight;
    [SerializeField] private GameObject niebla;
    [SerializeField] private SpriteRenderer nieblaRenderer;
    [SerializeField] private GameObject playerInfluenceHighlight;
    [SerializeField] private SpriteRenderer playerInfluenceRenderer;
    [SerializeField] private GameObject aiInfluenceHighlight;
    [SerializeField] private SpriteRenderer aiInfluenceRenderer;


    public event Action<Tile> AlEntrarRaton;
    public event Action<Tile> AlSalirRaton;
    public event Action<Tile> AlHacerClick;

    public TerrainType terrainType;
    public bool taken = false;
    [SerializeField] private ListElement[] database_array;
    private Dictionary<TerrainType, TerrainData> database;
    private bool tapado = false;

    private void Awake()
    {
        //inicializa el diccionario (unity no permite diccionarios en el inspector)
        database = new Dictionary<TerrainType, TerrainData>();
        foreach(ListElement terrain in database_array) {
            TerrainType tipo_a = terrain.tipo;
            TerrainData data_a = terrain.data;

            database.Add(tipo_a, data_a);
        }
    }

    public void SetTerrain(TerrainType terrain)
    {
        terrainType = terrain;
    }

    public void setTileColor(bool isOffset) {
        //print("Tipo de terreno: " + terrainType);
        TerrainData data = database[terrainType];
        renderer.color = isOffset ? data.color_offset : data.color_normal;
        renderer.sortingOrder = -1;
    }

    void OnMouseEnter()
    {
        mouseHighlight.SetActive(true);
        AlEntrarRaton?.Invoke(this);
    }

    void OnMouseExit()
    {
        mouseHighlight.SetActive(false);
        AlSalirRaton?.Invoke(this);
    }

    public void SetHighlight(bool activo)
    {
        highlight.SetActive(activo);
    }

    public void SetHighlightColor(Color color)
    {
        highlightRenderer.color = color;
    }

    private void OnMouseDown()
    {
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            return;

        AlHacerClick?.Invoke(this);
    }

    public void Tapar (bool tapa)
    {
        tapado = tapa;
        niebla.SetActive(tapado);
    }

    public void SetNieblaOpacidad(float alpha)
    {
        alpha = Mathf.Clamp01(alpha);
        tapado = alpha > 0f;
        niebla.SetActive(tapado);

        if (tapado && nieblaRenderer != null)
        {
            Color c = nieblaRenderer.color;
            nieblaRenderer.color = new Color(c.r, c.g, c.b, alpha);
        }
    }

    // SEGURIDAD DEL JUGADOR
    public void SetPlayerInfluence(bool activo)
    {
        playerInfluenceHighlight.SetActive(activo);
    }

    public void SetAIInfluence(bool activo)
    {
        aiInfluenceHighlight.SetActive(activo);
    }

    public void SetPlayerInfluenceColor(Color color)
    {
        playerInfluenceRenderer.color = color;
    }

    // SEGURIDAD DE LA IA
    public void SetAIInfluenceColor(Color color)
    {
        aiInfluenceRenderer.color = color;
    }

    public Color GetPlayerHighlightColor()
    {
        return playerInfluenceRenderer.color;
    }

    public Color GetAIHighlightColor()
    {
        return aiInfluenceRenderer.color;
    }
}
