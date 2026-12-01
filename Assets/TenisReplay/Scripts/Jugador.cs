using UnityEngine;

/// <summary>
/// Una persona del juego: los dos tenistas, el público, los paseantes y el entrenador.
/// Usa uno de los modelos 3D animados (ver Personajes.cs) y, si no encuentra ninguno,
/// un muñeco sencillo hecho con primitivas para que todo siga funcionando.
///
/// La ropa clara (polo, pantalón, camiseta) se puede teñir de un color para que no sean todos iguales.
/// </summary>
public class Jugador : MonoBehaviour
{
    public bool esFondo;                 // el tenista del fondo mira hacia -Z
    public bool mirarAlMoverse;          // paseantes y modo paseo: mira siempre hacia donde camina
    public float velocidad;              // m/s, la calcula Mover()

    AnimadorTenista animador;
    Transform muneco;                    // solo en el muñeco de primitivas
    float fase;
    Vector3 posicionAnterior;
    bool primera = true;
    float rumbo;                         // ángulo (grados) hacia el que mira
    bool esTu;                           // el jugador: lleva la equipación de la tienda
    readonly System.Collections.Generic.List<Renderer> raquetas = new System.Collections.Generic.List<Renderer>();
    // Celebraciones (Partida.cs): pose de trofeo un momento, cabeza gacha al lamentarse, raqueta por los aires
    float tFinPose = -1f, tFinLamento = -1f, tInicioLamento;
    Transform cabeza, espalda;
    GameObject raquetaVolando;
    float tVuelveRaqueta = -1f;

    /// tinte: color de la ropa (blanco = la original). raqueta: si la lleva en la mano.
    /// ahorrar: deja de animarse cuando no se ve (público, paseantes).
    /// modelo: ruta en Resources (Personajes.TU, Personajes.HUGO...); null = el jugador.
    public static Jugador Crear(Transform padre, string nombre, bool esFondo, Color tinte,
                                bool raqueta = true, bool ahorrar = false, string modelo = null)
    {
        var go = new GameObject(nombre);
        go.transform.SetParent(padre, false);
        var j = go.AddComponent<Jugador>();
        j.esFondo = esFondo;
        j.rumbo = esFondo ? 180f : 0f;

        string ruta;
        var prefab = Personajes.Cargar(modelo ?? Personajes.TU, out ruta);
        if (prefab != null)
        {
            var inst = Instantiate(prefab, go.transform);
            inst.name = "Modelo";
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = Quaternion.identity;
            foreach (var c in inst.GetComponentsInChildren<Collider>()) Destroy(c);
            bool esTu = ruta == Personajes.TU && tinte == Color.white;
            j.esTu = esTu;
            foreach (var r in inst.GetComponentsInChildren<Renderer>())
            {
                PrepararMateriales(r);
                if (r.name.Contains("Raqueta"))
                {
                    r.enabled = raqueta;
                    if (raqueta) j.raquetas.Add(r);
                    if (esTu) Equipamiento.PintarRaqueta(r);
                }
                else if (esTu) Equipacion(r);
                else if (tinte != Color.white && SeTine(r.name)) Tenir(r, tinte);
            }
            var anim = inst.GetComponentInChildren<Animator>();
            if (anim == null) anim = inst.AddComponent<Animator>();
            j.animador = new AnimadorTenista(anim, ruta, ahorrar);
        }
        else
        {
            Debug.LogWarning("[Tenis] No encuentro ningún modelo en Resources: uso un muñeco simple.");
            j.ConstruirMuneco(tinte == Color.white ? new Color(0.95f, 0.85f, 0.2f) : tinte, raqueta);
        }
        return j;
    }

    // Piezas de ropa que se tiñen: el polo y el pantalón del tenista de Hugo y las camisetas de Mixamo
    static readonly string[] Tenibles = { "Polo", "Pantalon", "Shirt", "Tops" };
    public static bool SeTine(string nombre)
    {
        foreach (var t in Tenibles) if (nombre.Contains(t)) return true;
        return false;
    }

    /// Equipación del jugador: la que tenga puesta en la tienda (Equipamiento.cs).
    /// Por defecto, polo azul marino y pantalón blanco, como un tenista de verdad.
    static void Equipacion(Renderer r)
    {
        if (r.name.Contains("Shirt")) Tenir(r, Equipamiento.ColorDe(Equipamiento.Parte.Camiseta));
        else if (r.name.Contains("Shorts")) Tenir(r, Equipamiento.ColorDe(Equipamiento.Parte.Pantalon));
        else if (r.name.Contains("Shoes")) Tenir(r, Equipamiento.ColorDe(Equipamiento.Parte.Zapatillas));
        else if (r.name.Contains("Socks")) Tenir(r, Color.white);
    }

    /// Enseña u oculta la raqueta (en la tienda se ve la raqueta aunque se pasee sin ella).
    public void MostrarRaqueta(bool si)
    {
        foreach (var r in GetComponentsInChildren<Renderer>(true))
            if (r.name.Contains("Raqueta")) r.enabled = si;
    }

    /// Vuelve a ponerle la equipación (al comprar o cambiar algo en la tienda).
    public void AplicarEquipacion()
    {
        if (!esTu) return;
        foreach (var r in GetComponentsInChildren<Renderer>(true))
        {
            if (r.name.Contains("Raqueta")) Equipamiento.PintarRaqueta(r);
            else Equipacion(r);
        }
    }

    /// Prepara los materiales de un modelo: pelo con recorte y acabado mate (sin brillo de plástico).
    public static void PrepararMateriales(Renderer r)
    {
        PrepararPelo(r);
        var mats = r.sharedMaterials;
        for (int i = 0; i < mats.Length; i++)
        {
            if (mats[i] == null) continue;
            Material m;
            if (!mates.TryGetValue(mats[i], out m))
            {
                if (mates.ContainsValue(mats[i])) continue;        // ya es una copia nuestra
                m = new Material(mats[i]);
                // Si el FBX se importó con el shader Standard (pipeline clásico), en URP se vería
                // rosa: se pasa a URP/Lit conservando la textura y el color.
                var lit = Shader.Find("Universal Render Pipeline/Lit");
                if (lit != null && !m.shader.name.StartsWith("Universal Render Pipeline"))
                {
                    var tex = m.HasProperty("_MainTex") ? m.GetTexture("_MainTex") : null;
                    var col = m.HasProperty("_Color") ? m.GetColor("_Color") : Color.white;
                    m.shader = lit;
                    if (tex != null) m.SetTexture("_BaseMap", tex);
                    m.SetColor("_BaseColor", col);
                }
                if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", Mathf.Min(m.GetFloat("_Smoothness"), 0.28f));
                if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", Mathf.Min(m.GetFloat("_Glossiness"), 0.28f));
                if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
                if (m.HasProperty("_SpecColor")) m.SetColor("_SpecColor", new Color(0.2f, 0.2f, 0.2f));
                mates[mats[i]] = m;
            }
            mats[i] = m;
        }
        r.sharedMaterials = mats;
    }
    static readonly System.Collections.Generic.Dictionary<Material, Material> mates =
        new System.Collections.Generic.Dictionary<Material, Material>();

    /// El pelo y las pestañas de Mixamo son planos con transparencia: si se importan opacos se ven
    /// como cartones negros. Los materiales que preparar_personaje.py marcó con "_Alpha" se
    /// cambian por una copia con recorte (alpha clip) y visible por las dos caras.
    static readonly System.Collections.Generic.Dictionary<Material, Material> recortes =
        new System.Collections.Generic.Dictionary<Material, Material>();
    public static void PrepararPelo(Renderer r)
    {
        var mats = r.sharedMaterials;
        bool cambiado = false;
        for (int i = 0; i < mats.Length; i++)
        {
            if (mats[i] == null || !mats[i].name.Contains("_Alpha")) continue;
            Material m;
            if (!recortes.TryGetValue(mats[i], out m))
            {
                m = new Material(mats[i]);
                var lit = Shader.Find("Universal Render Pipeline/Lit");
                if (lit != null && m.shader != lit)
                {
                    var tex = mats[i].mainTexture;
                    m.shader = lit;
                    if (tex != null) m.SetTexture("_BaseMap", tex);
                }
                m.SetFloat("_Surface", 0f);            // opaco... (URP)
                m.SetFloat("_Mode", 1f);               // modo "Cutout" (pipeline clásico)
                m.SetFloat("_AlphaClip", 1f);          // ...con recorte
                m.SetFloat("_Cutoff", 0.35f);
                m.SetFloat("_Cull", 0f);               // las dos caras
                m.SetFloat("_ZWrite", 1f);
                m.SetFloat("_SrcBlend", 1f);
                m.SetFloat("_DstBlend", 0f);
                m.EnableKeyword("_ALPHATEST_ON");
                m.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                m.DisableKeyword("_ALPHABLEND_ON");
                m.SetOverrideTag("RenderType", "TransparentCutout");
                m.renderQueue = 2450;
                recortes[mats[i]] = m;
            }
            mats[i] = m;
            cambiado = true;
        }
        if (cambiado) r.sharedMaterials = mats;
    }

    /// Multiplica el color base de los materiales de un renderer (sin crear materiales nuevos).
    public static void Tenir(Renderer r, Color tinte)
    {
        var bloque = new MaterialPropertyBlock();
        for (int m = 0; m < r.sharedMaterials.Length; m++)
        {
            r.GetPropertyBlock(bloque, m);
            bloque.SetColor("_BaseColor", tinte);
            bloque.SetColor("_Color", tinte);
            r.SetPropertyBlock(bloque, m);
        }
    }

    void ConstruirMuneco(Color color, bool raqueta)
    {
        muneco = new GameObject("Muneco").transform;
        muneco.SetParent(transform, false);
        Material camiseta = PistaTenis.MaterialOpaco(color, 0.2f);
        Material piel = PistaTenis.MaterialOpaco(new Color(0.85f, 0.68f, 0.55f));
        Material oscuro = PistaTenis.MaterialOpaco(new Color(0.1f, 0.1f, 0.12f), 0.4f);
        PistaTenis.Primitiva(PrimitiveType.Capsule, muneco, "Torso",
            new Vector3(0f, 0.85f, 0f), new Vector3(0.5f, 0.85f, 0.42f), camiseta);
        PistaTenis.Primitiva(PrimitiveType.Sphere, muneco, "Cabeza",
            new Vector3(0f, 1.86f, 0f), new Vector3(0.26f, 0.28f, 0.26f), piel);
        if (!raqueta) return;
        PistaTenis.Primitiva(PrimitiveType.Cylinder, muneco, "Mango",
            new Vector3(0.38f, 1.0f, 0.12f), new Vector3(0.035f, 0.14f, 0.035f), oscuro);
        PistaTenis.Primitiva(PrimitiveType.Sphere, muneco, "Raqueta",
            new Vector3(0.38f, 1.36f, 0.12f), new Vector3(0.26f, 0.32f, 0.03f), oscuro);
    }

    /// Coloca a la persona (posición en el suelo, coordenadas del mundo) y actualiza la animación.
    public void Mover(Vector3 posicion, float dt)
    {
        Vector3 movimiento = primera ? Vector3.zero : posicion - posicionAnterior;
        posicionAnterior = posicion;
        primera = false;
        transform.position = posicion;
        movimiento.y = 0f;

        float v = dt > 0f ? movimiento.magnitude / dt : 0f;
        velocidad = Mathf.Lerp(velocidad, v, 1f - Mathf.Exp(-12f * dt));

        // Hacia dónde mira: a la red, o hacia donde va (si va deprisa, o siempre al pasear)
        float objetivo = rumbo;
        if (!mirarAlMoverse) objetivo = esFondo ? 180f : 0f;
        bool golpeando = animador != null && animador.Golpeando;
        float umbral = mirarAlMoverse ? 0.3f : 2.6f;
        if (velocidad > umbral && !golpeando && movimiento.sqrMagnitude > 1e-8f)
            objetivo = Mathf.Atan2(movimiento.x, movimiento.z) * Mathf.Rad2Deg;
        rumbo = Mathf.MoveTowardsAngle(rumbo, objetivo, 540f * dt);
        transform.rotation = Quaternion.Euler(0f, rumbo, 0f);

        if (animador != null) animador.Actualizar(velocidad, dt);
        else AnimarMuneco(dt);
    }

    /// Solo anima (sin moverse ni girarse): público sentado, entrenador...
    public void Animar(float dt)
    {
        velocidad = 0f;
        if (animador != null) animador.Actualizar(0f, dt);
    }

    /// Mira hacia un ángulo concreto (grados alrededor del eje vertical).
    public void Mirar(float grados) { rumbo = grados; transform.rotation = Quaternion.Euler(0f, rumbo, 0f); }

    /// Golpe: "Derecha", "Reves" o "Saque".
    public void Golpe(string tipo, float desde = 0f, float ritmo = 1f)
    {
        if (animador != null) animador.Golpe(tipo, desde, ritmo);
        if (!mirarAlMoverse) rumbo = esFondo ? 180f : 0f;     // para golpear se encara a la red
    }

    /// Pose en bucle: "Sentado", "Aplaudir", "Trofeo"... o null para volver a lo normal.
    public void Base(string nombre) { if (animador != null) animador.Base(nombre); }

    // ------------------------------------------------------------------
    // Celebraciones
    // ------------------------------------------------------------------
    /// Puño al aire (la pose del trofeo) durante unos segundos.
    public void Celebrar(float segundos)
    {
        Base("Trofeo");
        tFinPose = Time.time + segundos;
    }

    /// Cabeza gacha y espalda encorvada: se lamenta.
    public void Lamentar(float segundos)
    {
        tInicioLamento = Time.time;
        tFinLamento = Time.time + segundos;
    }

    /// Deja de celebrar o lamentarse (al empezar el punto siguiente).
    public void Calmar()
    {
        if (tFinPose > 0f) { Base(null); tFinPose = -1f; }
        tFinLamento = -1f;
    }

    /// Tira la raqueta al suelo con rabia (vuelve a la mano a los 2 s). false si no lleva raqueta.
    public bool TirarRaqueta()
    {
        if (raquetas.Count == 0 || raquetaVolando != null) return false;
        Transform mano = Hueso("RightHand");
        Vector3 desde = mano != null ? mano.position : transform.position + Vector3.up * 1.1f;
        foreach (var r in raquetas) r.enabled = false;

        // Una raqueta sencilla con física que sale volando hacia delante y cae
        raquetaVolando = new GameObject("Raqueta tirada");
        raquetaVolando.transform.position = desde;
        raquetaVolando.transform.rotation = transform.rotation;
        var oscuro = PistaTenis.MaterialOpaco(new Color(0.12f, 0.12f, 0.14f), 0.5f);
        var marco = PistaTenis.MaterialOpaco(Equipamiento.ColorRaqueta(esTu), 0.5f);
        PistaTenis.Primitiva(PrimitiveType.Cylinder, raquetaVolando.transform, "Mango", new Vector3(0f, 0f, 0f), new Vector3(0.035f, 0.13f, 0.035f), oscuro);
        PistaTenis.Primitiva(PrimitiveType.Sphere, raquetaVolando.transform, "Cabeza", new Vector3(0f, 0.36f, 0f), new Vector3(0.27f, 0.33f, 0.03f), marco);
        var col = raquetaVolando.AddComponent<BoxCollider>();
        col.center = new Vector3(0f, 0.2f, 0f);
        col.size = new Vector3(0.28f, 0.68f, 0.05f);
        var rb = raquetaVolando.AddComponent<Rigidbody>();
        rb.mass = 0.3f;
#if UNITY_6000_0_OR_NEWER
        rb.linearVelocity = transform.forward * 2.5f + Vector3.down * 3f;
#else
        rb.velocity = transform.forward * 2.5f + Vector3.down * 3f;
#endif
        rb.angularVelocity = new Vector3(Random.Range(-14f, 14f), Random.Range(-6f, 6f), Random.Range(-14f, 14f));
        tVuelveRaqueta = Time.time + 2f;
        return true;
    }

    void LateUpdate()
    {
        if (tFinPose > 0f && Time.time > tFinPose) { Base(null); tFinPose = -1f; }
        if (tVuelveRaqueta > 0f && Time.time > tVuelveRaqueta)
        {
            tVuelveRaqueta = -1f;
            if (raquetaVolando != null) Destroy(raquetaVolando);
            raquetaVolando = null;
            foreach (var r in raquetas) if (r != null) r.enabled = true;
        }
        if (tFinLamento > 0f)
        {
            if (Time.time > tFinLamento) { tFinLamento = -1f; return; }
            if (cabeza == null) { cabeza = Hueso("Head"); espalda = Hueso("Spine2") ?? Hueso("Spine1"); }
            // entra y sale suave; se aplica después de la animación (LateUpdate)
            float k = Mathf.Clamp01((Time.time - tInicioLamento) / 0.25f) * Mathf.Clamp01((tFinLamento - Time.time) / 0.3f);
            if (espalda != null) espalda.localRotation *= Quaternion.Euler(22f * k, 0f, 0f);
            if (cabeza != null) cabeza.localRotation *= Quaternion.Euler(30f * k, 0f, 0f);
        }
    }

    /// Busca un hueso del esqueleto por su nombre (por ejemplo "mixamorig:RightHand").
    public Transform Hueso(string nombre)
    {
        foreach (var t in GetComponentsInChildren<Transform>())
            if (t.name == nombre || t.name.EndsWith(":" + nombre)) return t;
        return null;
    }

    /// Al saltar en la línea de tiempo, para que no "corra" de un sitio a otro.
    public void Reiniciar() { primera = true; velocidad = 0f; }

    void AnimarMuneco(float dt)
    {
        float intensidad = Mathf.Clamp01(velocidad / 5f);
        fase += dt * (6f + 6f * intensidad);
        muneco.localPosition = new Vector3(0f, Mathf.Abs(Mathf.Sin(fase)) * 0.07f * intensidad, 0f);
        muneco.localRotation = Quaternion.Euler(10f * intensidad, 0f, 0f);
    }

    void OnDestroy()
    {
        if (raquetaVolando != null) Destroy(raquetaVolando);
        if (animador != null) animador.Destruir();
    }
}
