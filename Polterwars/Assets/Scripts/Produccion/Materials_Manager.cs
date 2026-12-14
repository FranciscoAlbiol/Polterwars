using UnityEngine;
using System.Collections.Generic;
using TMPro;

public class Materials_Manager : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI texto_madera;
    [SerializeField] private TextMeshProUGUI texto_hojalata;
    [SerializeField] private TextMeshProUGUI texto_algodon;
    [SerializeField] private TextMeshProUGUI texto_almas;

    public Dictionary<Tipos_Material, int> materiales_jugador;
    public Dictionary<Tipos_Material, int> materiales_IA;

    private Dictionary<Tipos_Material, TextMeshProUGUI> material_texto;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Awake()
    {
        Inicializar_Listas();
    }

    // Update is called once per frame
    void Update()
    {
            
    }

    private void Inicializar_Listas() {
        //UI
        material_texto = new Dictionary<Tipos_Material, TextMeshProUGUI>();
        material_texto.Add(Tipos_Material.Madera, texto_madera);
        material_texto.Add(Tipos_Material.Hojalata, texto_hojalata);
        material_texto.Add(Tipos_Material.Algodon, texto_algodon);
        material_texto.Add(Tipos_Material.Almas, texto_almas);

        materiales_jugador = new Dictionary<Tipos_Material, int>();
        materiales_jugador.Add(Tipos_Material.Madera, 0);   dar_materiales(1000, Tipos_Material.Madera, TurnType.Player);
        materiales_jugador.Add(Tipos_Material.Hojalata, 0); dar_materiales(1000, Tipos_Material.Hojalata, TurnType.Player);
        materiales_jugador.Add(Tipos_Material.Algodon, 0);  dar_materiales(1000, Tipos_Material.Algodon, TurnType.Player);
        materiales_jugador.Add(Tipos_Material.Almas, 0); dar_materiales(1000, Tipos_Material.Almas, TurnType.Player);

        materiales_IA = new Dictionary<Tipos_Material, int>();
        materiales_IA.Add(Tipos_Material.Madera, 0);   dar_materiales(1000, Tipos_Material.Madera, TurnType.AI);
        materiales_IA.Add(Tipos_Material.Hojalata, 0); dar_materiales(1000, Tipos_Material.Hojalata, TurnType.AI);
        materiales_IA.Add(Tipos_Material.Algodon, 0);  dar_materiales(1000, Tipos_Material.Algodon, TurnType.AI);
        materiales_IA.Add(Tipos_Material.Almas, 0); dar_materiales(1000, Tipos_Material.Almas, TurnType.AI);

        
    }

    public void dar_materiales(int cantidad, Tipos_Material material, TurnType jugador) {
        if(jugador == TurnType.Player) {
            materiales_jugador[material] += cantidad;
            print("Material añadido a jugador. Tiene " + materiales_jugador[material] + material);

            
                material_texto[material].text = materiales_jugador[material].ToString();
            
        }
        else {
            print("Material añadido a IA. Tiene " + materiales_jugador[material] + material);
            materiales_IA[material] += cantidad;
        }
    }

    public int ComprobarCantidadMateriales(Tipos_Material material, TurnType jugador) {
        if (jugador == TurnType.Player)
            return materiales_jugador[material];

        if (jugador == TurnType.AI)
            return materiales_IA[material];
        
        return -1;
    }

    public bool TieneMateriales(int cantidad, Tipos_Material material, TurnType jugador)
    {
        if (jugador == TurnType.Player)
            return materiales_jugador[material] >= cantidad;

        if (jugador == TurnType.AI)
            return materiales_IA[material] >= cantidad;

        return false;
    }

    public void GastarMateriales(int cantidad, Tipos_Material material, TurnType jugador)
    {
        if (!TieneMateriales(cantidad, material, jugador))
            return;

        if (jugador == TurnType.Player){
            materiales_jugador[material] -= cantidad;
            print(material.ToString() + " - Material quitado a jugador. Ahora tiene " + materiales_jugador[material]);
            material_texto[material].text = materiales_jugador[material].ToString();
        }
        else if (jugador == TurnType.AI){
            materiales_IA[material] -= cantidad;
             print(material.ToString() + " - Material quitado a IA. Ahora tiene " + materiales_jugador[material]);
        }
    }
}
