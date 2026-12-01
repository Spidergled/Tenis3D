using UnityEngine;

/// <summary>
/// Terreno de Unity creado por código (tema "Creación del Terreno"): llano donde está
/// el polideportivo y con colinas alrededor que cierran el mundo. La textura de hierba
/// también se genera por código con ruido de Perlin.
/// </summary>
public static class Terreno
{
    public static GameObject Crear(Transform padre, float xMin, float xMax, float zMin, float zMax)
    {
        const int RES = 257;                 // resolución del mapa de alturas (2^n + 1)
        const float TAM = 460f, ALTO = 40f;
        float xCentro = (xMin + xMax) / 2f, zCentro = (zMin + zMax) / 2f;

        var datos = new TerrainData { heightmapResolution = RES, size = new Vector3(TAM, ALTO, TAM) };
        var alturas = new float[RES, RES];
        for (int iz = 0; iz < RES; iz++)
            for (int ix = 0; ix < RES; ix++)
            {
                float x = xCentro - TAM / 2f + ix * TAM / (RES - 1);
                float z = zCentro - TAM / 2f + iz * TAM / (RES - 1);
                // distancia hasta el rectángulo llano del polideportivo
                float dx = Mathf.Max(0f, Mathf.Max(xMin - 8f - x, x - xMax - 8f));
                float dz = Mathf.Max(0f, Mathf.Max(zMin - 8f - z, z - zMax - 8f));
                float d = Mathf.Sqrt(dx * dx + dz * dz);
                float subida = Mathf.SmoothStep(0f, 1f, d / 60f);
                float ruido = Mathf.PerlinNoise(x * 0.015f + 7f, z * 0.015f + 3f);
                alturas[iz, ix] = subida * (0.35f + 0.55f * ruido);      // en tanto por uno de ALTO
            }
        datos.SetHeights(0, 0, alturas);

        var capa = new TerrainLayer { diffuseTexture = TexturaHierba(), tileSize = new Vector2(5f, 5f) };
        datos.terrainLayers = new[] { capa };

        var go = Terrain.CreateTerrainGameObject(datos);
        go.name = "Terreno";
        go.transform.SetParent(padre, false);
        go.transform.position = new Vector3(xCentro - TAM / 2f, -0.012f, zCentro - TAM / 2f);
        var terreno = go.GetComponent<Terrain>();
        terreno.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;   // las colinas no necesitan sombra
        terreno.heightmapPixelError = 10f;          // menos detalle en las colinas lejanas
        terreno.basemapDistance = 150f;
        var shader = Shader.Find("Universal Render Pipeline/Terrain/Lit");
        if (shader != null) terreno.materialTemplate = new Material(shader);
        return go;
    }

    /// Hierba: verde con manchas de ruido de Perlin a dos escalas.
    static Texture2D TexturaHierba()
    {
        const int N = 256;
        var t = new Texture2D(N, N, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat };
        var px = new Color32[N * N];
        var rnd = new System.Random(2);
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                // ruido que se repite sin costuras (la textura se repite por todo el terreno)
                float a = RuidoRepetible(x, y, N, 8f, 0f);
                float b = RuidoRepetible(x, y, N, 32f, 50f);
                float g = 0.5f * a + 0.35f * b + 0.15f * (float)rnd.NextDouble();
                var c = Color.Lerp(new Color(0.16f, 0.27f, 0.1f), new Color(0.3f, 0.42f, 0.17f), g);
                px[y * N + x] = c;
            }
        t.SetPixels32(px);
        t.Apply(true);
        return t;
    }

    /// Perlin "enrollado": mezcla cuatro copias desplazadas para que los bordes coincidan.
    static float RuidoRepetible(int x, int y, int n, float escala, float semilla)
    {
        float u = x / (float)n, v = y / (float)n;
        return P(u, v, escala, semilla) * (1 - u) * (1 - v) + P(u - 1, v, escala, semilla) * u * (1 - v)
             + P(u, v - 1, escala, semilla) * (1 - u) * v + P(u - 1, v - 1, escala, semilla) * u * v;
    }

    static float P(float x, float y, float escala, float semilla)
    {
        return Mathf.PerlinNoise(x * escala + semilla, y * escala + semilla);
    }
}
