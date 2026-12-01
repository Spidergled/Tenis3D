using System.Collections.Generic;
using UnityEngine;

public enum TipoClima { Despejado, Viento, Lluvia }

/// <summary>
/// El tiempo que hace en un partido:
///  - VIENTO: sopla en una dirección con rachas. Empuja de verdad la pelota (Pelota.FixedUpdate
///    y FisicaTenis.Paso usan FisicaTenis.viento), así que hay que apuntar compensándolo.
///    Cuatro banderas en las esquinas marcan hacia dónde y con qué fuerza sopla.
///  - LLUVIA: llueve (partículas), se oscurece la luz y suena la lluvia. Al cabo de unos puntos
///    arrecia: el juez suspende el partido, los recogepelotas cubren la pista con una lona y,
///    cuando escampa, la retiran y se sigue jugando (lo dirige Partida, estado Lluvia).
/// Todo en coordenadas locales a la pista (origen = centro de la red).
/// </summary>
public class Clima
{
    public readonly TipoClima tipo;
    public bool Lloviendo { get; private set; }
    readonly GameObject raiz;
    readonly Vector3 origen;
    readonly Vector2 direccion;          // hacia dónde sopla (unitario, en el suelo)
    readonly float fuerza;               // m/s del viento medio
    readonly float semilla;
    readonly List<Transform> banderas = new List<Transform>();
    ParticleSystem lluvia;
    Transform lona, rodillo;
    public readonly int puntoTormenta;   // en qué punto arrecia la lluvia y se suspende

    /// Lo que se elige en el menú de la partida rápida (el último es "Aleatorio").
    public static readonly string[] Opciones = { "Despejado", "Viento", "Lluvia", "Aleatorio" };

    /// Tiempo al azar para los partidos del polideportivo (casi siempre bueno).
    public static TipoClima Aleatorio()
    {
        float r = Random.value;
        return r < 0.55f ? TipoClima.Despejado : r < 0.85f ? TipoClima.Viento : TipoClima.Lluvia;
    }

    public static TipoClima DeOpcion(int opcion)
    {
        return opcion >= 3 ? Aleatorio() : (TipoClima)opcion;
    }

    public Clima(Transform padre, Vector3 origen, TipoClima tipo)
    {
        this.tipo = tipo;
        this.origen = origen;
        semilla = Random.value * 100f;
        float ang = Random.value * Mathf.PI * 2f;
        direccion = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
        fuerza = tipo == TipoClima.Viento ? Random.Range(3.5f, 7f) : tipo == TipoClima.Lluvia ? Random.Range(1.5f, 3f) : 0f;
        puntoTormenta = Random.Range(3, 6);

        raiz = new GameObject("Clima");
        raiz.transform.SetParent(padre, true);
        raiz.transform.position = origen;
        ConstruirBanderas();
        if (tipo == TipoClima.Lluvia)
        {
            ConstruirLluvia();
            ConstruirLona();
            Llover(0.35f);                     // empieza con llovizna
        }
    }

    // ------------------------------------------------------------------
    // Viento
    // ------------------------------------------------------------------
    /// Viento de este momento (con rachas), en m/s, en el suelo (x, z).
    public Vector3 VientoActual
    {
        get
        {
            if (fuerza <= 0f) return Vector3.zero;
            float t = Time.time * 0.25f + semilla;
            float racha = 0.7f + 0.6f * Mathf.PerlinNoise(t, 0.3f);
            float giro = (Mathf.PerlinNoise(0.7f, t) - 0.5f) * 0.5f;       // ±15° aprox.
            Vector2 d = new Vector2(direccion.x * Mathf.Cos(giro) - direccion.y * Mathf.Sin(giro),
                                    direccion.x * Mathf.Sin(giro) + direccion.y * Mathf.Cos(giro));
            return new Vector3(d.x, 0f, d.y) * fuerza * racha;
        }
    }

    public void Actualizar(float dt)
    {
        Vector3 v = VientoActual;
        FisicaTenis.viento = v;
        float m = v.magnitude;
        float yaw = m > 0.05f ? Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg : 0f;
        float caida = Mathf.Lerp(80f, 8f, Mathf.Clamp01(m / 6f));             // sin viento cuelga
        int i = 0;
        foreach (var b in banderas)
        {
            float ondea = Mathf.Sin(Time.time * (5f + m * 1.5f) + i * 1.7f) * (4f + m * 2.5f);
            b.localRotation = Quaternion.Euler(0f, yaw - 90f + ondea, -caida);
            i++;
        }
    }

    /// "Viento 18 km/h ↗", con la flecha vista desde el jugador de abajo.
    public string Texto()
    {
        Vector3 v = VientoActual;
        float kmh = v.magnitude * 3.6f;
        if (kmh < 2f) return "Sin viento";
        string[] flechas = { "↑", "↗", "→", "↘", "↓", "↙", "←", "↖" };
        float ang = Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg;               // 0 = hacia el fondo (+Z)
        int k = Mathf.RoundToInt(((ang % 360f) + 360f) % 360f / 45f) % 8;
        return "Viento " + kmh.ToString("0") + " km/h  " + flechas[k];
    }

    void ConstruirBanderas()
    {
        Material asta = PistaTenis.MaterialOpaco(new Color(0.85f, 0.86f, 0.88f), 0.6f);
        Color[] colores = { new Color(0.8f, 0.1f, 0.12f), new Color(0.95f, 0.8f, 0.1f), new Color(0.15f, 0.3f, 0.7f), Color.white };
        float x = PistaTenis.ANCHO / 2f + 4.5f, z = PistaTenis.LARGO / 2f + 7.8f;
        int i = 0;
        foreach (float sx in new[] { -1f, 1f })
            foreach (float sz in new[] { -1f, 1f })
            {
                var pos = new Vector3(sx * x, 0f, sz * z);
                PistaTenis.Caja(raiz.transform, "Asta", pos + new Vector3(0f, 3.5f, 0f), new Vector3(0.08f, 7f, 0.08f), asta);
                var pivote = new GameObject("Bandera").transform;
                pivote.SetParent(raiz.transform, false);
                pivote.localPosition = pos + new Vector3(0f, 6.6f, 0f);
                // la tela sale del asta hacia +X local; Actualizar() la gira hacia donde sopla
                PistaTenis.Caja(pivote, "Tela", new Vector3(0.75f, 0f, 0f), new Vector3(1.5f, 0.9f, 0.03f),
                                PistaTenis.MaterialOpaco(colores[i % colores.Length], 0.2f));
                banderas.Add(pivote);
                i++;
            }
    }

    // ------------------------------------------------------------------
    // Lluvia
    // ------------------------------------------------------------------
    void ConstruirLluvia()
    {
        var go = new GameObject("Lluvia");
        go.transform.SetParent(raiz.transform, false);
        go.transform.localPosition = new Vector3(0f, 16f, 0f);
        go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);      // la caja emite hacia abajo
        lluvia = go.AddComponent<ParticleSystem>();
        lluvia.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = lluvia.main;
        main.loop = true;
        main.startLifetime = 1.1f;
        main.startSpeed = 16f;
        main.startSize = 0.035f;
        main.maxParticles = 6000;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startColor = new Color(0.78f, 0.82f, 0.9f, 0.45f);
        var forma = lluvia.shape;
        forma.shapeType = ParticleSystemShapeType.Box;
        forma.scale = new Vector3(40f, 50f, 1f);
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Stretch;
        r.lengthScale = 6f;
        r.velocityScale = 0.02f;
        var shader = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Particles/Unlit");
        r.sharedMaterial = new Material(shader) { color = new Color(0.8f, 0.85f, 0.95f, 0.5f) };
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
    }

    /// intensidad 0 = no llueve; 0.35 = llovizna; 1 = tormenta.
    public void Llover(float intensidad)
    {
        Lloviendo = intensidad > 0f;
        if (lluvia != null)
        {
            var em = lluvia.emission;
            em.rateOverTime = 4500f * intensidad;
            if (Lloviendo && !lluvia.isPlaying) lluvia.Play();
            if (!Lloviendo) lluvia.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
        Graficos.Lluvia(Lloviendo, intensidad);
        Sonido.Lluvia(intensidad);
    }

    void ConstruirLona()
    {
        var mat = PistaTenis.MaterialOpaco(new Color(0.12f, 0.32f, 0.2f), 0.75f);   // mojada: brilla
        lona = PistaTenis.Caja(raiz.transform, "Lona", Vector3.zero, Vector3.one, mat).transform;
        rodillo = PistaTenis.Primitiva(PrimitiveType.Cylinder, raiz.transform, "Rodillo", Vector3.zero,
                                       new Vector3(0.35f, (PistaTenis.ANCHO + 3f) / 2f, 0.35f), mat).transform;
        rodillo.localRotation = Quaternion.Euler(0f, 0f, 90f);
        Lona(0f);
    }

    /// Dónde empieza la lona (fondo de abajo) y hasta dónde llega desplegada (fondo de arriba).
    public static float InicioLona { get { return -(PistaTenis.LARGO / 2f + 3f); } }
    public static float FinLona { get { return PistaTenis.LARGO / 2f + 3f; } }

    /// 0 = recogida en el fondo de abajo; 1 = cubre toda la pista. Devuelve la z del borde.
    public float Lona(float progreso)
    {
        float z0 = InicioLona, borde = Mathf.Lerp(z0, FinLona, Mathf.Clamp01(progreso));
        if (lona == null) return borde;
        float largo = Mathf.Max(0.01f, borde - z0);
        lona.gameObject.SetActive(progreso > 0.001f);
        lona.localPosition = new Vector3(0f, 0.04f, z0 + largo / 2f);
        lona.localScale = new Vector3(PistaTenis.ANCHO + 3f, 0.04f, largo);
        rodillo.gameObject.SetActive(progreso > 0.001f);
        rodillo.localPosition = new Vector3(0f, 0.22f, borde);
        return borde;
    }

    public void Destruir()
    {
        FisicaTenis.viento = Vector3.zero;
        if (tipo == TipoClima.Lluvia) { Graficos.Lluvia(false, 0f); Sonido.Lluvia(0f); }
        if (raiz != null) Object.Destroy(raiz);
    }
}
