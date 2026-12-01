using UnityEngine;
#if UNITY_6000_0_OR_NEWER
using MaterialFisico = UnityEngine.PhysicsMaterial;
using CombinarFisico = UnityEngine.PhysicsMaterialCombine;
#else
using MaterialFisico = UnityEngine.PhysicMaterial;
using CombinarFisico = UnityEngine.PhysicMaterialCombine;
#endif

/// <summary>
/// La pelota: Rigidbody con gravedad, colisionador esférico y un material físico que bota.
/// Avisa a la partida cuando bota en el suelo o toca la red.
/// Lleva una sombra en el suelo (ayuda mucho a calcular la altura) y una estela.
/// </summary>
public class Pelota : MonoBehaviour
{
    public System.Action<Vector3> AlBotar;
    public System.Action AlTocarRed;

    Rigidbody rb;
    Transform sombra;
    TrailRenderer estela;

    public static Pelota Crear(Transform padre)
    {
        var go = new GameObject("Pelota");
        go.transform.SetParent(padre, false);
        var p = go.AddComponent<Pelota>();
        p.Construir();
        return p;
    }

    void Construir()
    {
        float d = FisicaTenis.RADIO * 2f;
        var modelo = Resources.Load<GameObject>("Tenista/Pelota");
        if (modelo != null)
        {
            var vis = Instantiate(modelo, transform);
            vis.name = "Modelo";
            vis.transform.localPosition = Vector3.zero;
            vis.transform.localScale = Vector3.one * (d / 0.067f);      // el modelo mide 6,7 cm
            foreach (var c in vis.GetComponentsInChildren<Collider>()) Destroy(c);
        }
        else
        {
            PistaTenis.Primitiva(PrimitiveType.Sphere, transform, "Modelo", Vector3.zero, Vector3.one * d,
                PistaTenis.MaterialOpaco(new Color(0.85f, 1f, 0.3f), 0.3f));
        }

        var col = gameObject.AddComponent<SphereCollider>();
        col.radius = FisicaTenis.RADIO;
        col.material = new MaterialFisico("Pelota")
        {
            bounciness = FisicaTenis.REBOTE,
            bounceCombine = CombinarFisico.Maximum,
            dynamicFriction = FisicaTenis.FRICCION,
            staticFriction = FisicaTenis.FRICCION,
            frictionCombine = CombinarFisico.Minimum
        };

        rb = gameObject.AddComponent<Rigidbody>();
        rb.mass = 0.057f;
        rb.useGravity = true;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;   // va muy rápida: que no atraviese la red
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.isKinematic = true;

        // Sombra: un disco oscuro y difuminado en el suelo, justo debajo de la pelota
        var s = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Destroy(s.GetComponent<Collider>());
        s.name = "Sombra pelota";
        s.transform.SetParent(transform.parent, false);
        s.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        var mat = PistaTenis.MaterialTransparente(new Color(0f, 0f, 0f, 0.45f));
        mat.mainTexture = TexturaDisco();
        s.GetComponent<Renderer>().sharedMaterial = mat;
        sombra = s.transform;

        estela = gameObject.AddComponent<TrailRenderer>();
        estela.time = 0.18f;
        estela.startWidth = d * 0.9f;
        estela.endWidth = 0f;
        estela.material = PistaTenis.MaterialTransparente(new Color(1f, 1f, 0.6f, 0.5f));
    }

    public Vector3 Posicion { get { return transform.position; } }

    public Vector3 Velocidad
    {
        get
        {
#if UNITY_6000_0_OR_NEWER
            return rb.isKinematic ? Vector3.zero : rb.linearVelocity;
#else
            return rb.isKinematic ? Vector3.zero : rb.velocity;
#endif
        }
    }

    /// La sujeta en un punto (en la mano para sacar): sin física.
    public void Sujetar(Vector3 posicion)
    {
        rb.isKinematic = true;
        transform.position = posicion;
        estela.Clear();
    }

    /// La golpea: a partir de aquí la mueve la física de Unity. 'tipo': efecto del golpe
    /// (FisicaTenis.EfectoDe), que se nota en el aire y en el primer bote.
    public void Lanzar(Vector3 velocidad, TipoGolpe tipo = TipoGolpe.Plano)
    {
        FisicaTenis.NuevoEfecto(tipo);
        // La estela dice qué efecto lleva: rojiza el liftado, azulada el cortado y la dejada
        Color c = tipo == TipoGolpe.Liftado ? new Color(1f, 0.45f, 0.3f, 0.6f)
                : tipo == TipoGolpe.Cortado || tipo == TipoGolpe.Dejada ? new Color(0.45f, 0.75f, 1f, 0.6f)
                : new Color(1f, 1f, 0.6f, 0.5f);
        estela.startColor = c;
        estela.endColor = new Color(c.r, c.g, c.b, 0f);
        rb.isKinematic = false;
#if UNITY_6000_0_OR_NEWER
        rb.linearVelocity = velocidad;
#else
        rb.velocity = velocidad;
#endif
        rb.angularVelocity = Vector3.zero;
    }

    /// Efecto en el aire: la gravedad de más (o de menos) del golpe, hasta el primer bote.
    void FixedUpdate()
    {
        if (rb.isKinematic) return;
        if (FisicaTenis.viento != Vector3.zero)                          // el viento la empuja (Clima.cs)
            rb.AddForce(FisicaTenis.viento * FisicaTenis.K_VIENTO, ForceMode.Acceleration);
        if (FisicaTenis.efectoGastado) return;
        rb.AddForce(Vector3.down * FisicaTenis.efecto.gExtra, ForceMode.Acceleration);
    }

    public void MostrarEstela(bool si) { estela.emitting = si; if (!si) estela.Clear(); }

    void LateUpdate()
    {
        Vector3 p = transform.position;
        sombra.position = new Vector3(p.x, 0.022f, p.z);
        float tam = Mathf.Lerp(0.16f, 0.32f, Mathf.Clamp01(p.y / 3f));     // más grande y tenue cuanto más alta
        sombra.localScale = new Vector3(tam, tam, 1f);
        sombra.gameObject.SetActive(gameObject.activeSelf && p.y < 8f);
    }

    void OnCollisionEnter(Collision c)
    {
        if (c.collider.name == "Red")
        {
            // la red frena la pelota casi del todo
#if UNITY_6000_0_OR_NEWER
            rb.linearVelocity *= 0.15f;
#else
            rb.velocity *= 0.15f;
#endif
            if (AlTocarRed != null) AlTocarRed();
        }
        else if (c.collider.name == "Suelo")
        {
            // Primer bote: el efecto cambia cómo sale la pelota (y luego ya se ha gastado)
            if (!FisicaTenis.efectoGastado && !rb.isKinematic)
            {
#if UNITY_6000_0_OR_NEWER
                Vector3 v = rb.linearVelocity;
#else
                Vector3 v = rb.velocity;
#endif
                if (v.y > 0f) v.y *= FisicaTenis.efecto.fVertical;
                v.x *= FisicaTenis.efecto.fHorizontal;
                v.z *= FisicaTenis.efecto.fHorizontal;
#if UNITY_6000_0_OR_NEWER
                rb.linearVelocity = v;
#else
                rb.velocity = v;
#endif
            }
            FisicaTenis.efectoGastado = true;
            if (AlBotar != null) AlBotar(transform.position);
        }
    }

    void OnDisable() { if (sombra != null) sombra.gameObject.SetActive(false); }
    void OnEnable() { if (sombra != null) sombra.gameObject.SetActive(true); }
    void OnDestroy() { if (sombra != null) Destroy(sombra.gameObject); }

    /// Textura de un disco con el borde difuminado (para sombras y marcas de bote).
    public static Texture2D TexturaDisco()
    {
        const int N = 64;
        var t = new Texture2D(N, N, TextureFormat.RGBA32, false);
        var px = new Color32[N * N];
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float d = new Vector2(x - N / 2f + 0.5f, y - N / 2f + 0.5f).magnitude / (N / 2f);
                byte a = (byte)(255 * Mathf.Clamp01((1f - d) * 2.5f));
                px[y * N + x] = new Color32(255, 255, 255, a);
            }
        t.SetPixels32(px);
        t.Apply();
        t.wrapMode = TextureWrapMode.Clamp;
        return t;
    }
}
