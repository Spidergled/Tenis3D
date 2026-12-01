using UnityEngine;

/// <summary>
/// Monedas y equipación del jugador (solo estética). Todo se guarda con PlayerPrefs, así que
/// se conserva al cerrar el juego.
///  - Se ganan monedas jugando: cada punto ganado, cada ace, ganar el partido y los retos del
///    entrenador (ver Partida.FinPartida y Reto.cs).
///  - En la tienda del polideportivo (Tienda.cs) se compran y se equipan camisetas, pantalones,
///    zapatillas y raquetas. Lo equipado se ve en el jugador (Jugador.Equipacion).
/// </summary>
public static class Equipamiento
{
    public enum Parte { Camiseta, Pantalon, Zapatillas, Raqueta }

    public class Articulo
    {
        public Parte parte;
        public string nombre;
        public int precio;
        public Color color;
        public bool original;        // la de serie (raqueta y zapatillas sin teñir)
        public string Id { get { return parte + "_" + nombre; } }
    }

    static Articulo A(Parte p, string n, int precio, Color c, bool original = false)
    {
        return new Articulo { parte = p, nombre = n, precio = precio, color = c, original = original };
    }

    /// Catálogo de la tienda. El primero de cada parte es el que se lleva de serie (gratis).
    public static readonly Articulo[] Catalogo =
    {
        A(Parte.Camiseta, "Azul marino", 0, new Color(0.16f, 0.26f, 0.52f)),
        A(Parte.Camiseta, "Blanca", 30, new Color(0.97f, 0.97f, 0.97f)),
        A(Parte.Camiseta, "Roja", 40, new Color(0.8f, 0.12f, 0.12f)),
        A(Parte.Camiseta, "Verde", 40, new Color(0.15f, 0.55f, 0.25f)),
        A(Parte.Camiseta, "Negra", 60, new Color(0.1f, 0.1f, 0.11f)),
        A(Parte.Camiseta, "Amarilla", 60, new Color(0.98f, 0.82f, 0.15f)),
        A(Parte.Camiseta, "Rosa", 80, new Color(0.95f, 0.45f, 0.65f)),
        A(Parte.Camiseta, "Morada", 80, new Color(0.45f, 0.22f, 0.65f)),

        A(Parte.Pantalon, "Blanco", 0, new Color(0.97f, 0.97f, 0.97f)),
        A(Parte.Pantalon, "Negro", 30, new Color(0.1f, 0.1f, 0.11f)),
        A(Parte.Pantalon, "Azul marino", 30, new Color(0.12f, 0.18f, 0.38f)),
        A(Parte.Pantalon, "Rojo", 50, new Color(0.7f, 0.1f, 0.1f)),

        A(Parte.Zapatillas, "Blancas", 0, Color.white, true),
        A(Parte.Zapatillas, "Negras", 40, new Color(0.15f, 0.15f, 0.16f)),
        A(Parte.Zapatillas, "Rojas", 50, new Color(0.9f, 0.15f, 0.12f)),
        A(Parte.Zapatillas, "Azules", 50, new Color(0.2f, 0.45f, 0.95f)),
        A(Parte.Zapatillas, "Flúor", 80, new Color(0.75f, 1f, 0.15f)),
        A(Parte.Zapatillas, "Doradas", 150, new Color(1f, 0.78f, 0.25f)),

        A(Parte.Raqueta, "Clásica", 0, new Color(0.2f, 0.2f, 0.22f), true),
        A(Parte.Raqueta, "Roja", 60, new Color(0.85f, 0.12f, 0.12f)),
        A(Parte.Raqueta, "Azul", 60, new Color(0.15f, 0.4f, 0.9f)),
        A(Parte.Raqueta, "Blanca", 60, new Color(0.95f, 0.95f, 0.95f)),
        A(Parte.Raqueta, "Rosa", 80, new Color(0.95f, 0.4f, 0.7f)),
        A(Parte.Raqueta, "Dorada", 200, new Color(1f, 0.78f, 0.2f)),
    };

    const string P = "tenis_tienda_";

    /// Monedas: se empieza con 50 para poder estrenar algo.
    public static int Monedas
    {
        get { return PlayerPrefs.GetInt(P + "monedas", 50); }
        private set { PlayerPrefs.SetInt(P + "monedas", Mathf.Max(0, value)); PlayerPrefs.Save(); }
    }

    public static void Ganar(int monedas) { if (monedas > 0) Monedas = Monedas + monedas; }

    public static bool Tiene(Articulo a) { return a.precio == 0 || PlayerPrefs.GetInt(P + "comprado_" + a.Id, 0) == 1; }

    public static bool Comprar(Articulo a)
    {
        if (Tiene(a)) return true;
        if (Monedas < a.precio) return false;
        Monedas = Monedas - a.precio;
        PlayerPrefs.SetInt(P + "comprado_" + a.Id, 1);
        PlayerPrefs.Save();
        return true;
    }

    public static void Equipar(Articulo a)
    {
        if (!Tiene(a)) return;
        PlayerPrefs.SetString(P + "equipado_" + a.parte, a.nombre);
        PlayerPrefs.Save();
    }

    public static Articulo Equipado(Parte parte)
    {
        string nombre = PlayerPrefs.GetString(P + "equipado_" + parte, "");
        Articulo primero = null;
        foreach (var a in Catalogo)
        {
            if (a.parte != parte) continue;
            if (primero == null) primero = a;
            if (a.nombre == nombre && Tiene(a)) return a;
        }
        return primero;
    }

    public static Color ColorDe(Parte parte) { return Equipado(parte).color; }

    /// Color del marco de la raqueta tirada (Jugador.TirarRaqueta).
    public static Color ColorRaqueta(bool esTu) { return esTu ? Equipado(Parte.Raqueta).color : new Color(0.2f, 0.2f, 0.22f); }

    /// Pinta el marco de la raqueta del color equipado (las cuerdas y el grip no cambian).
    public static void PintarRaqueta(Renderer r)
    {
        var a = Equipado(Parte.Raqueta);
        var mats = r.sharedMaterials;
        for (int m = 0; m < mats.Length; m++)
        {
            if (mats[m] == null) continue;
            string n = mats[m].name;
            bool marco = n.Contains("Marco") || (mats.Length == 1 && !n.Contains("Cuerdas") && !n.Contains("Grip"));
            if (!marco) continue;
            var bloque = new MaterialPropertyBlock();
            if (!a.original)
            {
                bloque.SetColor("_BaseColor", a.color);
                bloque.SetColor("_Color", a.color);
                bloque.SetTexture("_BaseMap", Texture2D.whiteTexture);    // color liso
                bloque.SetTexture("_MainTex", Texture2D.whiteTexture);
            }
            r.SetPropertyBlock(bloque, m);
        }
    }
}
