using UnityEngine;

/// <summary>
/// Lo común de los golpes del jugador, para la partida (Partida.cs) y para los retos del
/// entrenador (Reto.cs):
///  - el golpe cargado: potencia y error según lo cargado (zona verde = perfecto);
///  - a dónde va cada tipo de golpe (plano, liftado, cortado, dejada, globo) según lo que se
///    tenga pulsado al golpear (←/→ a un lado, ↑ profundo, ↓ corto);
///  - la barra de carga que se dibuja junto al jugador.
/// Las coordenadas son las del jugador de ABAJO (apunta hacia +Z); el de arriba las invierte.
/// </summary>
public static class Golpes
{
    public const float TIEMPO_CARGA = 0.9f, OPT_MIN = 0.65f, OPT_MAX = 0.85f;

    /// Potencia según la carga: toque rápido = suave; zona verde y más = fuerte.
    public static float Potencia(float c) { return c >= OPT_MAX ? 1.32f : Mathf.Lerp(0.82f, 1.28f, c / OPT_MAX); }

    /// Error según la carga: en la zona verde es el más preciso; pasado, se dispara.
    public static float Riesgo(float c)
    {
        if (c > OPT_MAX) return 1.2f + (c - OPT_MAX) * 14f;
        if (c >= OPT_MIN) return 0.75f;
        return Mathf.Lerp(0.85f, 1.1f, c / OPT_MIN);
    }

    public static bool Perfecto(float c) { return c >= OPT_MIN && c <= OPT_MAX; }

    /// Cuánto tiene que pasar por encima de la red cada golpe (el liftado y el globo, más).
    public static float MargenRed(TipoGolpe t)
    {
        switch (t)
        {
            case TipoGolpe.Liftado: return 0.9f;
            case TipoGolpe.Cortado: return 0.25f;
            case TipoGolpe.Dejada: return 0.35f;
            case TipoGolpe.Globo: return 3f;
            default: return 0.3f;
        }
    }

    public static string Nombre(TipoGolpe t, bool derecha)
    {
        switch (t)
        {
            case TipoGolpe.Liftado: return derecha ? "Derecha liftada" : "Revés liftado";
            case TipoGolpe.Cortado: return derecha ? "Derecha cortada" : "Revés cortado";
            case TipoGolpe.Dejada: return "Dejada";
            case TipoGolpe.Globo: return "Globo";
            default: return derecha ? "Derecha" : "Revés";
        }
    }

    /// Destino del golpe del jugador de abajo (el campo contrario es z > 0).
    /// 'd': lo que tiene pulsado (x = lado, y = profundidad).
    public static Vector3 Destino(Vector2 d, TipoGolpe tipo, float c, out float velocidad)
    {
        float xMax = PistaTenis.ANCHO / 2f - PistaTenis.PASILLO, L = PistaTenis.LARGO / 2f;
        float lado = Mathf.Abs(d.x) > 0.35f ? Mathf.Sign(d.x) : 0f;
        float prof = Mathf.Abs(d.y) > 0.35f ? Mathf.Sign(d.y) : 0f;
        float x = lado == 0f ? Random.Range(-1.5f, 1.5f) : lado * (xMax - 0.6f);
        float z, error = 0.45f;
        switch (tipo)
        {
            case TipoGolpe.Liftado:
                velocidad = lado == 0f ? 20f : 21.5f;
                z = prof > 0f ? L - 1.1f : prof < 0f ? 5f : L - 3f;
                error = 0.4f;
                break;
            case TipoGolpe.Cortado:
                velocidad = 17f;
                z = prof > 0f ? L - 1f : prof < 0f ? 4.5f : L - 2.6f;
                error = 0.4f;
                break;
            case TipoGolpe.Dejada:
                velocidad = 8.5f;
                x = lado == 0f ? Random.Range(-1f, 1f) : lado * (xMax - 1.3f);
                z = prof > 0f ? 3.2f : prof < 0f ? 1.6f : 2.3f;
                error = 0.35f;
                break;
            case TipoGolpe.Globo:
                velocidad = 9.5f;
                z = prof < 0f ? L - 3f : L - 1.4f;
                error = 0.5f;
                break;
            default:
                velocidad = lado == 0f ? 21f : 23f;              // el golpe cruzado sale más fuerte
                z = prof > 0f ? L - 0.8f : prof < 0f ? 4f : L - 2.8f;
                break;
        }
        // La carga: más potencia; en la zona verde, más precisión; pasado de carga, mucho error.
        // En la dejada y el globo la potencia cuenta menos (son golpes de toque).
        float pot = Potencia(c);
        bool toque = tipo == TipoGolpe.Dejada || tipo == TipoGolpe.Globo;
        velocidad *= toque ? 1f + (pot - 1f) * 0.25f : pot;
        error *= Riesgo(c);
        var destino = new Vector3(x, 0f, z) + Error(error);      // apuntar a las líneas es arriesgado
        if (tipo == TipoGolpe.Dejada) destino.z = Mathf.Max(destino.z, 0.6f);   // que no caiga en tu campo
        return destino;
    }

    /// Ruido normal (Box-Muller) en el suelo.
    public static Vector3 Error(float sigma)
    {
        float u1 = Mathf.Max(1e-6f, Random.value), u2 = Random.value;
        float r = Mathf.Sqrt(-2f * Mathf.Log(u1)) * sigma;
        return new Vector3(r * Mathf.Cos(2f * Mathf.PI * u2), 0f, r * Mathf.Sin(2f * Mathf.PI * u2));
    }

    /// Barra vertical de carga junto al jugador (amarilla, verde en la zona buena, roja si se pasa)
    /// y "¡PERFECTO!" encima si el último golpe fue perfecto ('tPerfecto' = cuándo).
    public static void DibujarBarra(Camera cam, Vector3 jugador, bool mostrar, float c, TipoGolpe t, float tPerfecto)
    {
        if (cam == null) return;
        bool perfecto = Time.time - tPerfecto < 0.9f;
        if (!mostrar && !perfecto) return;
        Vector3 p = cam.WorldToScreenPoint(jugador + new Vector3(0f, 1.2f, 0f));
        if (p.z <= 0f) return;
        float E = Interfaz.E;
        if (mostrar)
        {
            float alto = 120f * E, ancho = 16f * E;
            var r = new Rect(p.x + 55f * E, Screen.height - p.y - alto / 2f, ancho, alto);
            var antes = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.65f);
            GUI.DrawTexture(new Rect(r.x - 3f * E, r.y - 3f * E, r.width + 6f * E, r.height + 6f * E), Texture2D.whiteTexture);
            GUI.color = new Color(0.3f, 1f, 0.4f, 0.35f);                 // zona del golpe perfecto
            GUI.DrawTexture(new Rect(r.x, r.yMax - r.height * OPT_MAX, r.width, r.height * (OPT_MAX - OPT_MIN)), Texture2D.whiteTexture);
            GUI.color = c > OPT_MAX ? new Color(1f, 0.25f, 0.2f) : c >= OPT_MIN ? new Color(0.3f, 1f, 0.4f) : new Color(1f, 0.85f, 0.2f);
            GUI.DrawTexture(new Rect(r.x, r.yMax - r.height * c, r.width, r.height * c), Texture2D.whiteTexture);
            GUI.color = antes;
            string nombre = t == TipoGolpe.Plano ? "PLANO" : t.ToString().ToUpper();
            Interfaz.Texto(new Rect(r.x - 60f * E, r.y - 34f * E, 140f * E, 30f * E), nombre, 18, TextAnchor.MiddleCenter, FontStyle.Bold);
        }
        if (perfecto)
            Interfaz.Texto(new Rect(p.x - 120f * E, Screen.height - p.y - 110f * E, 240f * E, 40f * E),
                           "<color=#6dff7a>¡PERFECTO!</color>", 28, TextAnchor.MiddleCenter, FontStyle.Bold);
    }
}
