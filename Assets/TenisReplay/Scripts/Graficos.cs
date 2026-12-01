using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Aspecto visual del juego, todo por código: cielo, luz del sol, luz ambiente y
/// postprocesado (como el "etalonaje" de una película).
///
///  - Cielo procedural de Unity con el sol dibujado.
///  - Luz ambiente en tres tonos (cielo azulado, horizonte y suelo cálido).
///  - Tonemapping ACES: los colores se comprimen como en una cámara de cine, sin quemarse.
///  - Bloom suave en las zonas muy iluminadas, algo de contraste y una viñeta ligera.
///
/// Modo noche (Opciones.Noche): luz de luna, cielo oscuro y los focos de todas las pistas
/// y las farolas encendidos (AplicarHora).
///
/// El proyecto usa URP (Universal Render Pipeline); el asset del pipeline lo crea
/// Editor/ConfigurarGraficos.cs la primera vez que se abre el proyecto.
/// </summary>
public static class Graficos
{
    static Volume volumen;
    static Light luzSol;
    static Material cielo;
    static Bloom bloom;
    static ColorAdjustments ajustes;

    public static void Preparar(Camera cam, Light sol)
    {
        luzSol = sol;
        // --- Cielo ---
        var shaderCielo = Shader.Find("Skybox/Procedural");
        if (shaderCielo != null)
        {
            cielo = new Material(shaderCielo);
            cielo.SetFloat("_SunDisk", 2f);                     // sol de alta calidad
            cielo.SetFloat("_SunSize", 0.035f);
            cielo.SetFloat("_SunSizeConvergence", 6f);
            cielo.SetFloat("_AtmosphereThickness", 0.85f);
            cielo.SetColor("_SkyTint", new Color(0.52f, 0.6f, 0.72f));
            cielo.SetColor("_GroundColor", new Color(0.42f, 0.44f, 0.4f));
            cielo.SetFloat("_Exposure", 1.15f);
            RenderSettings.skybox = cielo;
            cam.clearFlags = CameraClearFlags.Skybox;
        }

        // --- Sol: luz cálida de media tarde con sombras suaves ---
        if (sol != null)
        {
            sol.color = new Color(1f, 0.94f, 0.84f);
            sol.intensity = 1.3f;
            sol.shadows = LightShadows.Soft;
            sol.shadowStrength = 0.85f;
            sol.shadowBias = 0.04f;
            sol.shadowNormalBias = 0.3f;
            sol.transform.rotation = Quaternion.Euler(48f, -35f, 0f);
            RenderSettings.sun = sol;
        }

        // --- Luz ambiente: rebote del cielo, del horizonte y del suelo ---
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.56f, 0.66f, 0.82f);
        RenderSettings.ambientEquatorColor = new Color(0.5f, 0.53f, 0.52f);
        RenderSettings.ambientGroundColor = new Color(0.3f, 0.28f, 0.24f);
        RenderSettings.ambientIntensity = 0.85f;

        // --- Cámara ---
        cam.allowHDR = true;
        cam.allowMSAA = true;
        var datos = cam.GetUniversalAdditionalCameraData();
        if (datos != null)
        {
            datos.renderPostProcessing = true;
            datos.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            datos.antialiasingQuality = AntialiasingQuality.High;
        }

        CrearPostprocesado();
        Opciones.Aplicar();             // volumen, sombras, postprocesado y día/noche elegidos en Opciones
    }

    static void CrearPostprocesado()
    {
        if (volumen != null) return;
        var go = new GameObject("Postprocesado");
        Object.DontDestroyOnLoad(go);
        volumen = go.AddComponent<Volume>();
        volumen.isGlobal = true;
        var perfil = ScriptableObject.CreateInstance<VolumeProfile>();
        volumen.profile = perfil;

        var tono = perfil.Add<Tonemapping>(true);
        tono.mode.value = TonemappingMode.ACES;

        var brillo = bloom = perfil.Add<Bloom>(true);
        brillo.threshold.value = 1.05f;
        brillo.intensity.value = 0.35f;
        brillo.scatter.value = 0.65f;

        var color = ajustes = perfil.Add<ColorAdjustments>(true);
        color.postExposure.value = -0.1f;
        color.contrast.value = 15f;
        color.saturation.value = -8f;           // ACES satura mucho los verdes: se compensa

        var blanco = perfil.Add<WhiteBalance>(true);
        blanco.temperature.value = 6f;           // un pelín más cálido

        var vineta = perfil.Add<Vignette>(true);
        vineta.intensity.value = 0.22f;
        vineta.smoothness.value = 0.45f;
    }

    // ------------------------------------------------------------------
    // Día / noche
    // ------------------------------------------------------------------
    class LuzNocturna { public Light luz; public Renderer lampara; public Material dia, noche; }
    static readonly List<LuzNocturna> lucesNoche = new List<LuzNocturna>();
    static readonly Dictionary<Color, Material> emisivos = new Dictionary<Color, Material>();
    public static bool EsDeNoche { get; private set; }
    static float lluvia;                                  // 0 = seco; 1 = tormenta
    static bool nieblaAntes; static FogMode modoNieblaAntes; static float densidadAntes;

    /// Lluvia: oscurece el sol, el cielo y el ambiente y pone niebla gris (Clima.cs).
    public static void Lluvia(bool si, float intensidad)
    {
        if (si && lluvia <= 0f)
        {
            nieblaAntes = RenderSettings.fog; modoNieblaAntes = RenderSettings.fogMode; densidadAntes = RenderSettings.fogDensity;
        }
        if (!si && lluvia > 0f)
        {
            RenderSettings.fog = nieblaAntes; RenderSettings.fogMode = modoNieblaAntes; RenderSettings.fogDensity = densidadAntes;
        }
        lluvia = si ? Mathf.Clamp01(intensidad) : 0f;
        AplicarHora(EsDeNoche);
    }

    /// Registra una luz que solo se enciende de noche (focos, farolas) y la "bombilla" que
    /// brilla cuando está encendida. Se enciende o apaga ya según la hora actual.
    public static void RegistrarLuzNocturna(Light luz, Renderer lampara, Color brillo)
    {
        var l = new LuzNocturna { luz = luz, lampara = lampara, dia = lampara != null ? lampara.sharedMaterial : null };
        if (lampara != null)
        {
            if (!emisivos.TryGetValue(brillo, out l.noche))
            {
                l.noche = PistaTenis.MaterialOpaco(brillo, 0.5f);
                l.noche.EnableKeyword("_EMISSION");
                l.noche.SetColor("_EmissionColor", brillo * 6f);       // con el bloom, la lámpara "deslumbra"
                l.noche.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                emisivos[brillo] = l.noche;
            }
        }
        lucesNoche.Add(l);
        Encender(l, EsDeNoche);
    }

    static void Encender(LuzNocturna l, bool si)
    {
        if (l.luz != null) l.luz.enabled = si;
        if (l.lampara != null) l.lampara.sharedMaterial = si ? l.noche : l.dia;
    }

    /// Pone el juego de día (sol de media tarde) o de noche (luna, cielo oscuro y focos).
    public static void AplicarHora(bool noche)
    {
        EsDeNoche = noche;
        lucesNoche.RemoveAll(l => l.luz == null && l.lampara == null);   // pistas ya destruidas
        foreach (var l in lucesNoche) Encender(l, noche);

        // De noche hay muchas luces a la vez: Forward+ (Renderer.asset) no tiene límite por objeto,
        // pero si alguien vuelve a Forward se suben las 4 luces por objeto al máximo (8).
        var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        if (urp != null && noche && urp.maxAdditionalLightsCount < 8) urp.maxAdditionalLightsCount = 8;

        if (luzSol != null)
        {
            luzSol.color = noche ? new Color(0.62f, 0.72f, 1f) : new Color(1f, 0.94f, 0.84f);
            luzSol.intensity = noche ? 0.2f : 1.3f;                       // la luna apenas ilumina
            luzSol.shadowStrength = noche ? 0.5f : 0.85f;
            luzSol.transform.rotation = noche ? Quaternion.Euler(55f, 150f, 0f) : Quaternion.Euler(48f, -35f, 0f);
        }
        if (cielo != null)
        {
            cielo.SetFloat("_Exposure", noche ? 0.3f : 1.15f);
            cielo.SetColor("_SkyTint", noche ? new Color(0.15f, 0.22f, 0.5f) : new Color(0.52f, 0.6f, 0.72f));
            cielo.SetFloat("_SunSize", noche ? 0.025f : 0.035f);          // de noche el "sol" es la luna
        }
        if (noche)
        {
            RenderSettings.ambientSkyColor = new Color(0.16f, 0.2f, 0.32f);
            RenderSettings.ambientEquatorColor = new Color(0.11f, 0.12f, 0.16f);
            RenderSettings.ambientGroundColor = new Color(0.04f, 0.04f, 0.04f);
            RenderSettings.fogColor = new Color(0.06f, 0.08f, 0.14f);
        }
        else
        {
            RenderSettings.ambientSkyColor = new Color(0.56f, 0.66f, 0.82f);
            RenderSettings.ambientEquatorColor = new Color(0.5f, 0.53f, 0.52f);
            RenderSettings.ambientGroundColor = new Color(0.3f, 0.28f, 0.24f);
            RenderSettings.fogColor = new Color(0.72f, 0.8f, 0.88f);
        }
        if (bloom != null)
        {
            bloom.threshold.value = noche ? 0.9f : 1.05f;
            bloom.intensity.value = noche ? 0.7f : 0.35f;
        }
        if (ajustes != null) ajustes.postExposure.value = noche ? 0.15f : -0.1f;
        if (lluvia > 0f)
        {
            float k = Mathf.Lerp(0.7f, 0.4f, lluvia);
            if (luzSol != null) { luzSol.intensity *= k; luzSol.shadowStrength *= 0.6f; }
            if (cielo != null) { cielo.SetFloat("_Exposure", cielo.GetFloat("_Exposure") * k); cielo.SetColor("_SkyTint", new Color(0.45f, 0.47f, 0.5f)); }
            RenderSettings.ambientSkyColor *= Mathf.Lerp(0.85f, 0.65f, lluvia);
            RenderSettings.ambientEquatorColor *= Mathf.Lerp(0.85f, 0.65f, lluvia);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogDensity = Mathf.Lerp(0.008f, 0.02f, lluvia);
            RenderSettings.fogColor = noche ? new Color(0.06f, 0.07f, 0.09f) : new Color(0.5f, 0.53f, 0.56f);
        }
        DynamicGI.UpdateEnvironment();
    }

    /// Cámara de un segundo jugador (pantalla dividida): igual de bonita que la principal.
    public static void CamaraJugador(Camera cam)
    {
        cam.allowHDR = true;
        cam.allowMSAA = true;
        cam.clearFlags = CameraClearFlags.Skybox;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 600f;
        var datos = cam.GetUniversalAdditionalCameraData();
        if (datos == null) return;
        datos.renderPostProcessing = Opciones.Postprocesado;
        datos.renderShadows = Opciones.Sombras;
        datos.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
    }

    /// Mientras se graba para OpenCV: sin postprocesado ni antialiasing (más fluido, y el
    /// brillo y la viñeta solo meterían ruido en el análisis). Al terminar, se restaura.
    public static void ModoGrabacion(Camera cam, bool grabando)
    {
        var datos = cam.GetUniversalAdditionalCameraData();
        if (datos == null) return;
        if (grabando)
        {
            datos.renderPostProcessing = false;
            datos.antialiasing = AntialiasingMode.None;
        }
        else
        {
            datos.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            Opciones.Aplicar();
        }
    }

    /// Cámaras secundarias (minimapa): sin sombras ni postprocesado, que no hacen falta.
    public static void CamaraSencilla(Camera cam)
    {
        var datos = cam.GetUniversalAdditionalCameraData();
        if (datos == null) return;
        datos.renderShadows = false;
        datos.renderPostProcessing = false;
        datos.antialiasing = AntialiasingMode.None;
    }

    // ------------------------------------------------------------------
    // Texturas generadas por código (ruido de Perlin), para que las superficies
    // no sean de un color plano.
    // ------------------------------------------------------------------

    /// Grano: textura casi blanca con manchas suaves; se multiplica por el color del material.
    /// 'fuerza': cuánto varía (0 = liso). 'escala': tamaño de las manchas.
    public static Texture2D Grano(float fuerza, float escala, int semilla)
    {
        const int N = 256;
        var t = new Texture2D(N, N, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, anisoLevel = 8 };
        var px = new Color32[N * N];
        var rnd = new System.Random(semilla);
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float u = x / (float)N, v = y / (float)N;
                float a = Repetible(u, v, escala, semilla);
                float b = Repetible(u, v, escala * 4f, semilla + 17);
                float n = 0.55f * a + 0.3f * b + 0.15f * (float)rnd.NextDouble();
                byte g = (byte)(255 * Mathf.Clamp01(1f - fuerza + fuerza * n * 1.1f));
                px[y * N + x] = new Color32(g, g, g, 255);
            }
        t.SetPixels32(px);
        t.Apply(true);
        return t;
    }

    /// Adoquines: baldosas de 1 m con juntas oscuras y un poco de variación entre ellas.
    public static Texture2D Adoquines()
    {
        const int N = 256, BALDOSAS = 4, JUNTA = 3;
        var t = new Texture2D(N, N, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, anisoLevel = 8 };
        var px = new Color32[N * N];
        var rnd = new System.Random(5);
        float[] tono = new float[BALDOSAS * BALDOSAS];
        for (int i = 0; i < tono.Length; i++) tono[i] = 0.88f + 0.12f * (float)rnd.NextDouble();
        int lado = N / BALDOSAS;
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                int bx = x / lado, by = y / lado;
                bool junta = x % lado < JUNTA || y % lado < JUNTA;
                float u = x / (float)N, v = y / (float)N;
                float g = junta ? 0.55f : tono[by * BALDOSAS + bx] * (0.92f + 0.08f * Repetible(u, v, 24f, 3));
                byte c = (byte)(255 * Mathf.Clamp01(g));
                px[y * N + x] = new Color32(c, c, c, 255);
            }
        t.SetPixels32(px);
        t.Apply(true);
        return t;
    }

    /// Material opaco con una textura que se repite 'repeticiones' veces.
    public static Material ConTextura(Color color, Texture2D tex, Vector2 repeticiones, float brillo = 0.15f)
    {
        var m = PistaTenis.MaterialOpaco(color, brillo);
        if (m.HasProperty("_BaseMap")) { m.SetTexture("_BaseMap", tex); m.SetTextureScale("_BaseMap", repeticiones); }
        if (m.HasProperty("_MainTex")) { m.SetTexture("_MainTex", tex); m.SetTextureScale("_MainTex", repeticiones); }
        return m;
    }

    /// Perlin que se repite sin costuras (mezcla cuatro copias desplazadas).
    static float Repetible(float u, float v, float escala, int semilla)
    {
        float s = semilla * 13.7f;
        return P(u, v, escala, s) * (1 - u) * (1 - v) + P(u - 1, v, escala, s) * u * (1 - v)
             + P(u, v - 1, escala, s) * (1 - u) * v + P(u - 1, v - 1, escala, s) * u * v;
    }

    static float P(float x, float y, float escala, float s) { return Mathf.PerlinNoise(x * escala + s, y * escala + s); }
}
