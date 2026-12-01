using UnityEngine;

/// <summary>
/// "Ojo de halcón" (Hawk-Eye), el sistema de visión por computador que usan los torneos
/// para las bolas dudosas. Cuando un bote cae a menos de UMBRAL de la línea, la partida
/// pasa a cámara lenta y se muestra un dibujo ampliado de la pelota sobre la línea con la
/// distancia exacta.
///
/// Regla: la bola es buena si TOCA la línea. Las líneas son parte del campo.
/// Margen() devuelve cuánto "pisa" la pelota la línea (positivo) o cuánto le falta para
/// tocarla (negativo), en metros. Coincide con FisicaTenis.Dentro(): Dentro ⇔ Margen ≥ 0.
/// </summary>
public static class OjoDeHalcon
{
    public const float UMBRAL = 0.12f;        // 12 cm: más cerca de esto, se revisa

    /// ladoReceptor: +1 mitad lejana (z > 0), -1 mitad cercana. Solo tiene sentido si el
    /// bote está en el campo del receptor (si no, es "red": no hay línea que mirar).
    public static float Margen(Vector3 bote, int ladoReceptor, bool saque, float xSacador, out string linea)
    {
        float tol = FisicaTenis.TOL_LINEA;
        float zLado = bote.z * ladoReceptor;
        float xMax = PistaTenis.ANCHO / 2f - PistaTenis.PASILLO;

        float margen = xMax + tol - Mathf.Abs(bote.x);
        linea = "lateral";
        float fondo = (saque ? PistaTenis.DIST_SAQUE : PistaTenis.LARGO / 2f) + tol - zLado;
        if (fondo < margen) { margen = fondo; linea = saque ? "de saque" : "de fondo"; }
        if (saque)
        {
            float central = tol - bote.x * Mathf.Sign(xSacador);
            if (central < margen) { margen = central; linea = "central"; }
        }
        return margen;
    }

    /// Texto del veredicto: "FUERA por 3 cm" o "BUENA: pisa la línea 2 cm".
    public static string Veredicto(float margen, string linea)
    {
        float cm = Mathf.Abs(margen) * 100f;
        string cuanto = cm < 1f ? (cm * 10f).ToString("0") + " mm" : cm.ToString("0.0") + " cm";
        return margen >= 0f
            ? "<color=#6dff7a>BUENA</color>: pisa la línea " + linea + " " + cuanto
            : "<color=#ff6050>FUERA</color> por " + cuanto + " (línea " + linea + ")";
    }

    /// Dibujo ampliado: la línea blanca y la pelota a escala (dentro = izquierda).
    public static void Dibujar(Rect r, float margen, Texture disco)
    {
        var antes = GUI.color;
        GUI.color = new Color(0.16f, 0.32f, 0.56f);                   // suelo de la pista
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = new Color(0.1f, 0.42f, 0.22f);                    // fuera del campo
        float escala = r.height * 0.45f / (FisicaTenis.RADIO * 2f);   // la pelota ocupa ~45% del alto
        float bordeExterior = r.x + r.width * 0.55f;
        GUI.DrawTexture(new Rect(bordeExterior, r.y, r.xMax - bordeExterior, r.height), Texture2D.whiteTexture);
        float anchoLinea = PistaTenis.GROSOR_LINEA * escala;
        GUI.color = Color.white;
        GUI.DrawTexture(new Rect(bordeExterior - anchoLinea, r.y, anchoLinea, r.height), Texture2D.whiteTexture);

        // centro de la pelota: con margen 0 su borde toca justo el borde exterior de la línea
        float radio = FisicaTenis.RADIO * escala;
        float cx = bordeExterior + radio - margen * escala;
        cx = Mathf.Clamp(cx, r.x + radio, r.xMax - radio);
        GUI.color = new Color(0.85f, 1f, 0.3f);
        if (disco != null) GUI.DrawTexture(new Rect(cx - radio, r.center.y - radio, 2 * radio, 2 * radio), disco);
        GUI.color = antes;
    }
}
