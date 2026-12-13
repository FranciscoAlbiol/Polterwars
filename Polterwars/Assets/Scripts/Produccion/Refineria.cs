using UnityEngine;

public class Refineria : MonoBehaviour
{
    [System.Serializable]
    public struct ListElement
    {
        public Tipos_Material tipo;
        public RefineriaData data;
    }

    public Tipos_Material material;
    public Vector2[] radio_toma;
    public TurnType owner = TurnType.None;
    public static event System.Action<Refineria> AlTomarRefineria;

    [SerializeField] private ListElement[] database_array;

    private GridManager grid_manager;
    private Materials_Manager mat_manager;
    private bool tomada = false;
    private RefineriaData datos;

    private SpriteRenderer sprite;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        sprite = GetComponent<SpriteRenderer>();
        print("Sprite" + sprite);

        grid_manager = FindObjectOfType<GridManager>();
        mat_manager = FindObjectOfType<Materials_Manager>();
        definir_radio_toma();

        grid_manager.refinerias.Add(this);
    }

    public void definir_radio_toma() {
        radio_toma = new [] { 
                //arriba abajo izquierda derecha (no en ese orden)
                new Vector2(transform.position.x, transform.position.y + 1),
                new Vector2(transform.position.x, transform.position.y - 1),
                new Vector2(transform.position.x + 1, transform.position.y),
                new Vector2(transform.position.x - 1, transform.position.y),

                //diagonales
                new Vector2(transform.position.x + 1, transform.position.y + 1), // U + R
                new Vector2(transform.position.x + 1, transform.position.y - 1), // D + R
                new Vector2(transform.position.x - 1, transform.position.y - 1), // D + L
                new Vector2(transform.position.x - 1, transform.position.y + 1)  // U + L
            };
    }

    public void Configurar(Tipos_Material material_new) {
        material = material_new;
        if (sprite == null) sprite = GetComponent<SpriteRenderer>();

        if(database_array != null) {
            foreach (ListElement refineria in database_array)
            {
                if (refineria.tipo == material)
                {
                    datos = refineria.data;
                    break;
                }
            }
        }

        if (datos == null)
        {
            Debug.LogError("No hay datos para la fabrica: " + material);
            return;
        }

        sprite.sprite = datos.sprite;
        //vida_actual = datos.vida_max;
    }

    public void tomar_refineria(TurnType new_owner) {
        owner = new_owner;
        tomada = true;
        ActualizarSpriteOwner();
        AlTomarRefineria?.Invoke(this);
    }

    private void ActualizarSpriteOwner()
    {
        if (datos == null) return;
        if (sprite == null) sprite = GetComponent<SpriteRenderer>();

        switch (owner)
        {
            case TurnType.Player: 
                if (datos.spriteJugador != null)
                    sprite.sprite = datos.spriteJugador;
                break;

            case TurnType.AI: 
                if (datos.spriteIA != null)
                    sprite.sprite = datos.spriteIA;
                break;

            default:
                sprite.sprite = datos.sprite;
                break;
        }
    }

    // Update is called once per frame
    void Update()
    {

    }

    public void crear_materiales() {
        if(tomada)
            mat_manager.dar_materiales(100, material, owner);
    }

}
