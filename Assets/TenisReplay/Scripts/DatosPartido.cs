using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

/// <summary>
/// Datos de un punto analizado con el proyecto de OpenCV (fichero posiciones.csv).
///
/// Columnas del CSV:
///   fotograma, segundo, fondo_x_m, fondo_y_m, cerca_x_m, cerca_y_m, pelota_x_px, pelota_y_px
///
/// Las posiciones de los jugadores están en metros sobre la pista real (gracias a la
/// homografía) y ya vienen suavizadas. Aquí se calculan además la distancia recorrida
/// y la velocidad, igual que en metricas.py.
/// </summary>
public class DatosPartido
{
    public const int FONDO = 0, CERCA = 1;
    const float VELOCIDAD_MAX = 9f;          // m/s; por encima se considera ruido (como en OpenCV)

    public string archivo;                   // nombre del CSV sin extensión (p. ej. "video_input2")
    public string titulo;                    // nombre legible del partido
    public float fps;
    public float[] segundos;
    public Vector2[][] posiciones = new Vector2[2][];   // [jugador][fotograma], metros (x, y) de la pista
    public float[][] distancia = new float[2][];        // metros acumulados hasta cada fotograma
    public float[][] velocidad = new float[2][];        // m/s en cada fotograma (suavizada)

    public int Fotogramas { get { return segundos.Length; } }
    public float Duracion { get { return segundos[segundos.Length - 1]; } }

    // ------------------------------------------------------------------
    // Carga
    // ------------------------------------------------------------------
    public static DatosPartido DesdeCsv(string nombre, string texto)
    {
        var d = new DatosPartido { archivo = nombre };
        var t = new List<float>();
        var p0 = new List<Vector2>();
        var p1 = new List<Vector2>();

        string[] lineas = texto.Split('\n');
        for (int i = 1; i < lineas.Length; i++)          // la línea 0 es la cabecera
        {
            string linea = lineas[i].Trim();
            if (linea.Length == 0) continue;
            string[] c = linea.Split(',');
            if (c.Length < 6) continue;
            t.Add(Numero(c[1]));
            p0.Add(new Vector2(Numero(c[2]), Numero(c[3])));
            p1.Add(new Vector2(Numero(c[4]), Numero(c[5])));
        }
        if (t.Count < 2) return null;

        d.segundos = t.ToArray();
        d.posiciones[FONDO] = p0.ToArray();
        d.posiciones[CERCA] = p1.ToArray();
        d.fps = d.Duracion > 0f ? (d.Fotogramas - 1) / d.Duracion : 30f;
        d.CalcularMetricas();
        return d;
    }

    /// Lee un número; si está vacío o es "nan", devuelve NaN (jugador no detectado).
    static float Numero(string s)
    {
        float v;
        if (float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v)) return v;
        return float.NaN;
    }

    // ------------------------------------------------------------------
    // Métricas (mismo cálculo que metricas.py)
    // ------------------------------------------------------------------
    void CalcularMetricas()
    {
        int n = Fotogramas;
        int ventana = Mathf.Max(1, Mathf.RoundToInt(fps / 2f));   // medio segundo
        for (int j = 0; j < 2; j++)
        {
            var pasos = new float[n];
            var vel = new float[n];
            for (int i = 1; i < n; i++)
            {
                Vector2 a = posiciones[j][i - 1], b = posiciones[j][i];
                if (EsValida(a) && EsValida(b))
                {
                    float paso = Vector2.Distance(a, b);
                    float v = paso * fps;
                    if (v <= VELOCIDAD_MAX) { pasos[i] = paso; vel[i] = v; }
                }
            }
            distancia[j] = new float[n];
            for (int i = 1; i < n; i++) distancia[j][i] = distancia[j][i - 1] + pasos[i];

            // media móvil centrada de la velocidad
            velocidad[j] = new float[n];
            for (int i = 0; i < n; i++)
            {
                float suma = 0f; int k = 0;
                for (int w = i - ventana / 2; w <= i + ventana / 2; w++)
                {
                    int idx = Mathf.Clamp(w, 0, n - 1);
                    suma += vel[idx]; k++;
                }
                velocidad[j][i] = suma / k;
            }
        }
    }

    public static bool EsValida(Vector2 p)
    {
        return !float.IsNaN(p.x) && !float.IsNaN(p.y);
    }

    public bool JugadorDetectado(int j)
    {
        foreach (var p in posiciones[j]) if (EsValida(p)) return true;
        return false;
    }

    // ------------------------------------------------------------------
    // Consultas en un instante cualquiera
    // ------------------------------------------------------------------
    public int Indice(float tiempo)
    {
        return Mathf.Clamp(Mathf.FloorToInt(tiempo * fps), 0, Fotogramas - 1);
    }

    /// Posición del jugador j en el segundo 'tiempo', interpolando entre fotogramas.
    public Vector2 PosicionEn(int j, float tiempo)
    {
        float f = Mathf.Clamp(tiempo * fps, 0f, Fotogramas - 1);
        int i0 = Mathf.FloorToInt(f);
        int i1 = Mathf.Min(i0 + 1, Fotogramas - 1);
        Vector2 a = posiciones[j][i0], b = posiciones[j][i1];
        if (!EsValida(a)) return b;
        if (!EsValida(b)) return a;
        return Vector2.Lerp(a, b, f - i0);
    }

    // ------------------------------------------------------------------
    // Nombres legibles de los partidos de prueba
    // ------------------------------------------------------------------
    public static string TituloDe(string archivo)
    {
        switch (archivo)
        {
            case "partido_prueba": return "Djokovic - Sonego (Viena)";
            case "video_input2": return "Djokovic - Sonego (60 fps)";
            case "video_input3": return "Nadal - Dimitrov";
            case "video_input4": return "Monfils - Paire";
            case "video_input6": return "Shapovalov - Tiafoe";
            case "video_input8": return "Tsitsipas - Rublev (tierra batida)";
            default: return archivo;
        }
    }

    /// Colores aproximados de la pista real de cada vídeo: (superficie, exterior).
    public static void ColoresDe(string archivo, out Color pista, out Color exterior)
    {
        switch (archivo)
        {
            case "video_input3":   // pista morada
                pista = new Color(0.33f, 0.26f, 0.50f); exterior = new Color(0.18f, 0.30f, 0.50f); break;
            case "video_input4":   // pista verde con exterior gris
                pista = new Color(0.22f, 0.48f, 0.40f); exterior = new Color(0.30f, 0.31f, 0.34f); break;
            case "video_input6":   // azul con exterior turquesa
                pista = new Color(0.22f, 0.38f, 0.66f); exterior = new Color(0.16f, 0.52f, 0.58f); break;
            case "video_input8":   // tierra batida
                pista = new Color(0.78f, 0.42f, 0.24f); exterior = new Color(0.72f, 0.38f, 0.22f); break;
            default:               // azul (Viena)
                pista = new Color(0.20f, 0.36f, 0.60f); exterior = new Color(0.26f, 0.46f, 0.70f); break;
        }
    }
}
