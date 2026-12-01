using UnityEngine;

/// <summary>
/// Pequeñas utilidades para dibujar la interfaz con OnGUI (IMGUI): paneles, textos y botones
/// que se escalan con la resolución de la pantalla (diseñados para 1920x1080).
/// </summary>
public static class Interfaz
{
    static GUIStyle texto, boton;

    public static float E { get { return Screen.height / 1080f; } }

    static void Preparar()
    {
        if (texto != null) return;
        texto = new GUIStyle(GUI.skin.label) { richText = true, wordWrap = true };
        boton = new GUIStyle(GUI.skin.button) { richText = true };
    }

    public static Rect R(float x, float y, float w, float h) { return new Rect(x * E, y * E, w * E, h * E); }

    public static void Panel(Rect r, float opacidad = 0.65f)
    {
        var antes = GUI.color;
        GUI.color = new Color(0.05f, 0.07f, 0.1f, opacidad);
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = antes;
    }

    public static void Texto(Rect r, string s, int tam = 26, TextAnchor alineado = TextAnchor.UpperLeft,
                             FontStyle estilo = FontStyle.Normal)
    {
        Preparar();
        texto.fontSize = Mathf.RoundToInt(tam * E);
        texto.alignment = alineado;
        texto.fontStyle = estilo;
        texto.normal.textColor = Color.white;
        GUI.Label(r, s, texto);
    }

    public static bool Boton(Rect r, string s, int tam = 26)
    {
        Preparar();
        boton.fontSize = Mathf.RoundToInt(tam * E);
        return GUI.Button(r, s, boton);
    }

    public static void Barra(Rect r, float valor, Color color)
    {
        var antes = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, 0.6f);
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = color;
        GUI.DrawTexture(new Rect(r.x, r.y, r.width * Mathf.Clamp01(valor), r.height), Texture2D.whiteTexture);
        GUI.color = antes;
    }

    /// Texto sobre un punto 3D (por ejemplo, el nombre encima de un jugador).
    public static void TextoEn(Camera cam, Vector3 mundo, string s, int tam = 22)
    {
        if (cam == null) return;
        Vector3 p = cam.WorldToScreenPoint(mundo);
        if (p.z <= 0f) return;
        var r = new Rect(p.x - 150 * E, Screen.height - p.y - 20 * E, 300 * E, 40 * E);
        Texto(r, s, tam, TextAnchor.MiddleCenter, FontStyle.Bold);
    }

    public static string Hex(Color c) { return ColorUtility.ToHtmlStringRGB(c); }
}
