using UnityEngine;

/// <summary>
/// Las tres superficies del polideportivo. Cada una cambia el color y, sobre todo,
/// cómo bota la pelota:
///   - Tierra batida: bota más alta y frena más (más rozamiento) -> puntos largos.
///   - Pista dura: término medio.
///   - Césped: bota baja y casi no frena -> puntos rápidos.
/// </summary>
public enum Superficie { Dura, Tierra, Cesped }

public static class Superficies
{
    public static string Nombre(Superficie s)
    {
        switch (s)
        {
            case Superficie.Tierra: return "tierra batida";
            case Superficie.Cesped: return "césped";
            default: return "pista dura";
        }
    }

    /// Coeficiente de restitución: qué parte de la velocidad vertical conserva al botar.
    public static float Rebote(Superficie s)
    {
        switch (s) { case Superficie.Tierra: return 0.80f; case Superficie.Cesped: return 0.62f; default: return 0.72f; }
    }

    /// Rozamiento de la pelota con el suelo (material físico de Unity).
    public static float Friccion(Superficie s)
    {
        switch (s) { case Superficie.Tierra: return 0.30f; case Superficie.Cesped: return 0.05f; default: return 0.10f; }
    }

    /// Velocidad horizontal que conserva al botar. Es la consecuencia del rozamiento
    /// anterior (Δv ≈ μ·(1+e)·|vy|) para un golpe normal; la usa la predicción del rival.
    public static float Roce(Superficie s)
    {
        switch (s) { case Superficie.Tierra: return 0.80f; case Superficie.Cesped: return 0.96f; default: return 0.92f; }
    }

    /// Cómo se comporta la pelota, explicado para el jugador (sale al empezar cada partido).
    public static string Descripcion(Superficie s)
    {
        switch (s)
        {
            case Superficie.Tierra: return "Tierra batida: bota alta y lenta. Puntos largos: el liftado (J) salta muchísimo aquí.";
            case Superficie.Cesped: return "Césped: bota bajo y casi no frena. El cortado (K) y la dejada (L) apenas levantan: letales.";
            default: return "Pista dura: bote regular. Todos los golpes funcionan; carga el golpe hasta la zona verde.";
        }
    }

    public static void Colores(Superficie s, out Color pista, out Color exterior)
    {
        switch (s)
        {
            case Superficie.Tierra:
                pista = new Color(0.78f, 0.42f, 0.24f); exterior = new Color(0.72f, 0.38f, 0.22f); break;
            case Superficie.Cesped:
                pista = new Color(0.30f, 0.55f, 0.24f); exterior = new Color(0.26f, 0.48f, 0.21f); break;
            default:
                pista = new Color(0.20f, 0.36f, 0.60f); exterior = new Color(0.26f, 0.46f, 0.70f); break;
        }
    }
}
