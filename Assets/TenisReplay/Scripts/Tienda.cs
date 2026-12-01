using UnityEngine;

/// <summary>
/// Tienda de equipación del polideportivo (se abre con E en el quiosco junto al club).
/// Solo estética: camisetas, pantalones, zapatillas y raquetas. Lo que equipas se ve al
/// momento en tu jugador (y en los partidos). Esc para cerrar.
/// </summary>
public class Tienda : MonoBehaviour
{
    public Jugador avatar;               // para ver los cambios en el momento
    public bool Abierta { get; private set; }
    Equipamiento.Parte pestana = Equipamiento.Parte.Camiseta;
    string aviso = "";
    float tAviso = -10f;

    static readonly string[] NombresPartes = { "Camisetas", "Pantalones", "Zapatillas", "Raquetas" };

    public void Abrir() { Abierta = true; if (avatar != null) avatar.MostrarRaqueta(true); }
    public void Cerrar() { Abierta = false; if (avatar != null) avatar.MostrarRaqueta(false); }

    void OnGUI()
    {
        if (!Abierta) return;
        float E = Interfaz.E, W = Screen.width / E;
        float x = W - 700;                                   // a la derecha: el jugador se ve a la izquierda
        Interfaz.Panel(Interfaz.R(x, 100, 660, 860), 0.9f);
        Interfaz.Texto(Interfaz.R(x + 30, 112, 400, 50), "Tienda del club", 38, TextAnchor.UpperLeft, FontStyle.Bold);
        Interfaz.Texto(Interfaz.R(x + 380, 118, 250, 44), "<color=#ffd23a>●</color> " + Equipamiento.Monedas + " monedas", 28, TextAnchor.UpperRight, FontStyle.Bold);
        Interfaz.Texto(Interfaz.R(x + 30, 164, 600, 30), "Solo estética: no cambia cómo juegas.", 20);

        // Pestañas
        for (int i = 0; i < 4; i++)
        {
            var parte = (Equipamiento.Parte)i;
            string texto = parte == pestana ? "<b>" + NombresPartes[i] + "</b>" : NombresPartes[i];
            if (Interfaz.Boton(Interfaz.R(x + 30 + i * 152, 205, 146, 50), texto, 22)) pestana = parte;
        }

        // Artículos de la pestaña
        int fila = 0;
        var equipado = Equipamiento.Equipado(pestana);
        foreach (var a in Equipamiento.Catalogo)
        {
            if (a.parte != pestana) continue;
            float y = 275 + fila * 72;
            // muestra del color
            var antes = GUI.color;
            GUI.color = Color.black;
            GUI.DrawTexture(Interfaz.R(x + 30, y + 6, 56, 56), Texture2D.whiteTexture);
            GUI.color = a.original ? new Color(0.75f, 0.75f, 0.78f) : a.color;
            GUI.DrawTexture(Interfaz.R(x + 33, y + 9, 50, 50), Texture2D.whiteTexture);
            GUI.color = antes;
            Interfaz.Texto(Interfaz.R(x + 100, y + 14, 260, 44), a.nombre, 26);

            bool tiene = Equipamiento.Tiene(a);
            if (a == equipado)
                Interfaz.Texto(Interfaz.R(x + 400, y + 14, 230, 44), "<color=#6dff7a>✔ Equipado</color>", 24, TextAnchor.MiddleCenter, FontStyle.Bold);
            else if (tiene)
            {
                if (Interfaz.Boton(Interfaz.R(x + 400, y + 8, 230, 54), "Equipar", 24)) Equipar(a);
            }
            else if (Interfaz.Boton(Interfaz.R(x + 400, y + 8, 230, 54), "Comprar · " + a.precio, 24))
            {
                if (Equipamiento.Comprar(a)) { Equipar(a); Aviso("¡Comprado: " + a.nombre + "!"); Sonido.Aplauso(); }
                else Aviso("Te faltan " + (a.precio - Equipamiento.Monedas) + " monedas. ¡Gana partidos y retos!");
            }
            fila++;
        }

        if (Time.time - tAviso < 3f)
            Interfaz.Texto(Interfaz.R(x + 30, 860, 600, 40), aviso, 22, TextAnchor.MiddleCenter, FontStyle.Bold);
        Interfaz.Texto(Interfaz.R(x + 30, 905, 600, 40),
            "Monedas: 1 por punto ganado, 2 por ace, 25 por victoria y los retos del entrenador  ·  Esc: cerrar", 17, TextAnchor.MiddleCenter);
    }

    void Equipar(Equipamiento.Articulo a)
    {
        Equipamiento.Equipar(a);
        if (avatar != null) avatar.AplicarEquipacion();
    }

    void Aviso(string s) { aviso = s; tAviso = Time.time; }
}
