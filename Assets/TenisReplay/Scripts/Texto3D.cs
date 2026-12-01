using UnityEngine;

/// <summary>
/// Texto dentro del mundo 3D (carteles de las pistas, tablero, club) con TextMesh,
/// que no necesita importar TextMeshPro.
/// </summary>
public static class Texto3D
{
    static Font fuente;
    static Material material;      // con el shader propio que respeta la profundidad (Resources/Texto3D.shader)

    /// tam: altura aproximada de las letras en metros / 10. giro: grados alrededor del eje vertical
    /// (0 = se lee mirando hacia +Z, 180 = se lee mirando hacia -Z).
    public static TextMesh Crear(Transform padre, string texto, Vector3 posicion, float tam, Color color, float giro = 0f)
    {
        if (fuente == null)
        {
            fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");     // Unity 2022.2 o posterior
            if (fuente == null) fuente = Resources.GetBuiltinResource<Font>("Arial.ttf");
        }
        if (material == null)
        {
            // El shader de fuentes de Unity pinta el texto POR ENCIMA de todo (se veían los carteles
            // a través de las paredes). El nuestro usa la misma textura pero respeta la profundidad.
            var shader = Shader.Find("TenisReplay/Texto3D");
            if (shader != null)
            {
                material = new Material(shader) { mainTexture = fuente.material.mainTexture };
                // La textura de la fuente se rehace al pedir letras nuevas: hay que seguirla
                Font.textureRebuilt += f => { if (f == fuente && material != null) material.mainTexture = f.material.mainTexture; };
            }
        }
        var go = new GameObject("Texto " + texto.Split('\n')[0]);
        go.transform.SetParent(padre, false);
        // posición RELATIVA al padre: así cada cartel queda en su pista (antes se ponía en
        // coordenadas del mundo y los tres carteles acababan juntos en la pista central)
        go.transform.localPosition = posicion;
        go.transform.localRotation = Quaternion.Euler(0f, giro, 0f);
        var tm = go.AddComponent<TextMesh>();
        tm.font = fuente;
        tm.text = texto;
        tm.fontSize = 64;
        tm.characterSize = tam;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.color = color;
        go.GetComponent<MeshRenderer>().sharedMaterial = material != null ? material : fuente.material;
        return tm;
    }
}
