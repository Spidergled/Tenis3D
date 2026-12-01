using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Mapa de calor pintado sobre la pista: una textura semitransparente donde cada jugador
/// deja su color (rojo el del fondo, azul el de cerca) en las zonas donde ha estado más tiempo.
/// Mismo concepto que mapa_calor.png del proyecto de OpenCV, pero en 3D y en tiempo real.
/// </summary>
public class MapaCalor
{
    const float RES = 0.15f;                         // metros por píxel
    const float MARGEN_X = 3f, MARGEN_Z = 5.5f;
    static readonly Color[] Colores = { new Color(0.95f, 0.25f, 0.2f), new Color(0.2f, 0.55f, 1f) };

    readonly int ancho, alto;
    readonly float minX, minZ;
    readonly Texture2D textura;
    readonly GameObject plano;
    readonly float[][] densidad = new float[2][];
    readonly float[] temporal;
    readonly Color32[] pixeles;

    public MapaCalor(Transform padre)
    {
        float tamX = PistaTenis.ANCHO + 2 * MARGEN_X, tamZ = PistaTenis.LARGO + 2 * MARGEN_Z;
        ancho = Mathf.CeilToInt(tamX / RES);
        alto = Mathf.CeilToInt(tamZ / RES);
        minX = -tamX / 2f;
        minZ = -tamZ / 2f;
        textura = new Texture2D(ancho, alto, TextureFormat.RGBA32, false)
        { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        pixeles = new Color32[ancho * alto];
        temporal = new float[ancho * alto];
        for (int j = 0; j < 2; j++) densidad[j] = new float[ancho * alto];

        plano = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Object.Destroy(plano.GetComponent<Collider>());
        plano.name = "Mapa de calor";
        plano.transform.SetParent(padre, false);
        plano.transform.localPosition = new Vector3(0f, 0.03f, 0f);
        plano.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);   // tumbado: la textura mira hacia arriba
        plano.transform.localScale = new Vector3(ancho * RES, alto * RES, 1f);
        var mat = PistaTenis.MaterialTransparente(Color.white);
        mat.mainTexture = textura;
        plano.GetComponent<Renderer>().sharedMaterial = mat;
        Visible = false;
    }

    public bool Visible
    {
        get { return plano.activeSelf; }
        set { plano.SetActive(value); }
    }

    /// Recalcula el mapa con las posiciones (en metros de la pista) de cada jugador.
    /// 'hasta' limita cuántas posiciones se usan (por defecto, todas).
    public void Recalcular(IList<Vector2>[] posiciones, int hasta = int.MaxValue)
    {
        for (int j = 0; j < 2; j++)
        {
            var d = densidad[j];
            System.Array.Clear(d, 0, d.Length);
            var lista = posiciones[j];
            if (lista == null) continue;
            int n = Mathf.Min(hasta, lista.Count);
            for (int i = 0; i < n; i++)
            {
                Vector2 p = lista[i];
                if (float.IsNaN(p.x) || float.IsNaN(p.y)) continue;
                Vector3 u = PistaTenis.AUnity(p.x, p.y);
                int px = Mathf.FloorToInt((u.x - minX) / RES);
                int py = Mathf.FloorToInt((u.z - minZ) / RES);
                if (px >= 0 && px < ancho && py >= 0 && py < alto) d[py * ancho + px] += 1f;
            }
            Difuminar(d, 5);
            Difuminar(d, 5);
            float max = 0f;
            for (int i = 0; i < d.Length; i++) max = Mathf.Max(max, d[i]);
            if (max > 0f) for (int i = 0; i < d.Length; i++) d[i] = Mathf.Pow(d[i] / max, 0.6f);
        }
        for (int i = 0; i < pixeles.Length; i++)
        {
            float a = densidad[0][i], b = densidad[1][i];
            float s = a + b;
            Color c = s > 1e-4f ? (Colores[0] * a + Colores[1] * b) / s : Color.clear;
            c.a = Mathf.Clamp01(Mathf.Max(a, b) * 0.85f);
            pixeles[i] = c;
        }
        textura.SetPixels32(pixeles);
        textura.Apply();
    }

    /// Desenfoque de caja separable (horizontal y vertical) de radio r píxeles.
    void Difuminar(float[] d, int r)
    {
        for (int y = 0; y < alto; y++)
        {
            float suma = 0f; int fila = y * ancho;
            for (int x = -r; x <= r; x++) suma += d[fila + Mathf.Clamp(x, 0, ancho - 1)];
            for (int x = 0; x < ancho; x++)
            {
                temporal[fila + x] = suma / (2 * r + 1);
                suma += d[fila + Mathf.Min(x + r + 1, ancho - 1)] - d[fila + Mathf.Max(x - r, 0)];
            }
        }
        for (int x = 0; x < ancho; x++)
        {
            float suma = 0f;
            for (int y = -r; y <= r; y++) suma += temporal[Mathf.Clamp(y, 0, alto - 1) * ancho + x];
            for (int y = 0; y < alto; y++)
            {
                d[y * ancho + x] = suma / (2 * r + 1);
                suma += temporal[Mathf.Min(y + r + 1, alto - 1) * ancho + x] - temporal[Mathf.Max(y - r, 0) * ancho + x];
            }
        }
    }

    public void Destruir() { Object.Destroy(plano); Object.Destroy(textura); }
}
