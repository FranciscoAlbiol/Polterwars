using UnityEngine;

[CreateAssetMenu(fileName = "RefineriaData", menuName = "RefineriaData")]
public class RefineriaData : ScriptableObject
{
    public Tipos_Material material;
    public int vida;
    public Sprite sprite;
    public Sprite spriteJugador;  
    public Sprite spriteIA;
}

