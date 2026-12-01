using UnityEngine;

/// <summary>
/// Medidas oficiales de la pista (reglamento ITF) y construcción de la pista 3D.
///
/// Coordenadas de la pista (las mismas que el proyecto de OpenCV, en metros):
///   x: 0 -> 10.97 a lo ancho (de izquierda a derecha vista desde la cámara)
///   y: 0 -> 23.77 a lo largo (0 = línea de fondo LEJANA, 23.77 = la cercana)
///
/// Coordenadas de Unity: el centro de la pista (la red) está en el origen.
///   X = x - 10.97/2    (izquierda/derecha)
///   Z = 23.77/2 - y    (+Z = fondo lejano, -Z = fondo cercano)
///   Y = altura
/// </summary>
public static class PistaTenis
{
    public const float ANCHO = 10.97f;              // pista de dobles
    public const float LARGO = 23.77f;
    public const float PASILLO = 1.37f;             // (dobles - individual) / 2
    public const float DIST_SAQUE = 6.40f;          // de la red a la línea de saque
    public const float GROSOR_LINEA = 0.10f;        // las líneas de fondo reales miden hasta 10 cm

    /// Convierte coordenadas de la pista (metros, como en posiciones.csv) a Unity.
    public static Vector3 AUnity(float x, float y, float altura = 0f)
    {
        return new Vector3(x - ANCHO / 2f, altura, LARGO / 2f - y);
    }

    // ------------------------------------------------------------------
    // Materiales
    // ------------------------------------------------------------------
    /// Material opaco que funciona en URP (Lit) y, si no, en el pipeline clásico.
    public static Material MaterialOpaco(Color color, float brillo = 0.15f)
    {
        Shader s = Shader.Find("Universal Render Pipeline/Lit");
        if (s == null) s = Shader.Find("Standard");
        var m = new Material(s);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
        if (m.HasProperty("_Color")) m.SetColor("_Color", color);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", brillo);
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", brillo);
        return m;
    }

    /// Material sin iluminación y con transparencia (mapa de calor, red, estelas, pantalla).
    public static Material MaterialTransparente(Color color)
    {
        var m = new Material(Shader.Find("Sprites/Default"));
        m.color = color;
        return m;
    }

    // ------------------------------------------------------------------
    // Construcción
    // ------------------------------------------------------------------
    /// Crea la pista completa (suelo, superficie, líneas, red y gradas) bajo 'padre'.
    static Texture2D grano;

    public static void Construir(Transform padre, Color colorPista, Color colorExterior)
    {
        // Suelo exterior (zona alrededor de la pista)
        // Las superficies llevan un "grano" de ruido (Graficos.cs) para que no parezcan plástico
        if (grano == null) grano = Graficos.Grano(0.22f, 5f, 1);
        Caja(padre, "Exterior", new Vector3(0f, -0.05f, 0f),
             new Vector3(ANCHO + 14f, 0.1f, LARGO + 18f),
             Graficos.ConTextura(colorExterior, grano, new Vector2((ANCHO + 14f) / 4f, (LARGO + 18f) / 4f), 0.1f));

        // Superficie de la pista de dobles
        Caja(padre, "Superficie", new Vector3(0f, 0f, 0f),
             new Vector3(ANCHO, 0.02f, LARGO),
             Graficos.ConTextura(colorPista, grano, new Vector2(ANCHO / 4f, LARGO / 4f), 0.12f));

        // Líneas blancas
        Material blanco = MaterialOpaco(new Color(0.96f, 0.96f, 0.94f), 0.3f);
        float xi0 = PASILLO, xi1 = ANCHO - PASILLO;
        float ySaqueLejana = LARGO / 2f - DIST_SAQUE, ySaqueCercana = LARGO / 2f + DIST_SAQUE;
        Linea(padre, blanco, 0, 0, ANCHO, 0);                             // fondo lejano
        Linea(padre, blanco, 0, LARGO, ANCHO, LARGO);                     // fondo cercano
        Linea(padre, blanco, 0, 0, 0, LARGO);                             // lateral dobles izq.
        Linea(padre, blanco, ANCHO, 0, ANCHO, LARGO);                     // lateral dobles der.
        Linea(padre, blanco, xi0, 0, xi0, LARGO);                         // lateral individual izq.
        Linea(padre, blanco, xi1, 0, xi1, LARGO);                         // lateral individual der.
        Linea(padre, blanco, xi0, ySaqueLejana, xi1, ySaqueLejana);       // saque lejana
        Linea(padre, blanco, xi0, ySaqueCercana, xi1, ySaqueCercana);     // saque cercana
        Linea(padre, blanco, ANCHO / 2f, ySaqueLejana, ANCHO / 2f, ySaqueCercana); // central
        Linea(padre, blanco, ANCHO / 2f, 0, ANCHO / 2f, 0.15f);           // marca central lejana
        Linea(padre, blanco, ANCHO / 2f, LARGO - 0.15f, ANCHO / 2f, LARGO); // marca central cercana

        // Red: postes 0.914 m fuera de la pista de dobles, 1.07 m de alto
        float xPoste = ANCHO / 2f + 0.914f;
        Material postes = MaterialOpaco(new Color(0.15f, 0.17f, 0.2f));
        Caja(padre, "Poste izq", new Vector3(-xPoste, 0.535f, 0f), new Vector3(0.08f, 1.07f, 0.08f), postes);
        Caja(padre, "Poste der", new Vector3(xPoste, 0.535f, 0f), new Vector3(0.08f, 1.07f, 0.08f), postes);
        Caja(padre, "Red", new Vector3(0f, 0.5f, 0f), new Vector3(2f * xPoste, 0.96f, 0.02f),
             MaterialTransparente(new Color(0.08f, 0.08f, 0.1f, 0.55f)));
        Caja(padre, "Cinta", new Vector3(0f, 1.0f, 0f), new Vector3(2f * xPoste, 0.06f, 0.03f), blanco);

        // Muros de fondo (dan profundidad y sujetan el videomarcador)
        Material muro = MaterialOpaco(new Color(0.12f, 0.14f, 0.18f));
        Caja(padre, "Muro lejano", new Vector3(0f, 1.25f, LARGO / 2f + 8.5f), new Vector3(ANCHO + 14f, 2.5f, 0.3f), muro);
        Caja(padre, "Muro cercano", new Vector3(0f, 0.5f, -(LARGO / 2f + 8.5f)), new Vector3(ANCHO + 14f, 1f, 0.3f), muro);
        Caja(padre, "Muro izq", new Vector3(-(ANCHO / 2f + 7f), 0.5f, 0f), new Vector3(0.3f, 1f, LARGO + 17f), muro);
        Caja(padre, "Muro der", new Vector3(ANCHO / 2f + 7f, 0.5f, 0f), new Vector3(0.3f, 1f, LARGO + 17f), muro);

        SillaDelJuez(padre);
        Focos(padre);
    }

    // ------------------------------------------------------------------
    // Juez de silla y focos
    // ------------------------------------------------------------------
    public const float X_SILLA = ANCHO / 2f + 2.2f;      // a la altura de la red, fuera de la pista
    const float ALTURA_ASIENTO = 1.9f;

    /// Silla alta del juez junto al poste derecho de la red, con el juez sentado mirando a la pista.
    static void SillaDelJuez(Transform padre)
    {
        var silla = new GameObject("Juez de silla").transform;
        silla.SetParent(padre, false);
        silla.localPosition = new Vector3(X_SILLA, 0f, 0f);
        Material metal = MaterialOpaco(new Color(0.2f, 0.32f, 0.26f), 0.5f);
        Material madera = MaterialOpaco(new Color(0.42f, 0.3f, 0.2f), 0.3f);
        float h = ALTURA_ASIENTO, a = 0.38f;
        // Patas, travesaños y escalera (por detrás, en el lado de fuera)
        foreach (float px in new[] { -a, a })
            foreach (float pz in new[] { -a, a })
                Caja(silla, "Pata", new Vector3(px, h / 2f, pz), new Vector3(0.07f, h, 0.07f), metal);
        foreach (float y in new[] { 0.6f, 1.25f })
        {
            Caja(silla, "Travesaño", new Vector3(0f, y, -a), new Vector3(2 * a, 0.05f, 0.05f), metal);
            Caja(silla, "Travesaño", new Vector3(0f, y, a), new Vector3(2 * a, 0.05f, 0.05f), metal);
        }
        for (float y = 0.35f; y < h; y += 0.38f)
            Caja(silla, "Peldaño", new Vector3(a + 0.04f, y, 0f), new Vector3(0.06f, 0.05f, 2 * a), metal);
        // Asiento, respaldo, reposapiés y la mesita delantera
        Caja(silla, "Plataforma", new Vector3(0f, h - 0.03f, 0f), new Vector3(2 * a + 0.15f, 0.06f, 2 * a + 0.15f), madera);
        Caja(silla, "Respaldo", new Vector3(a, h + 0.45f, 0f), new Vector3(0.06f, 0.9f, 2 * a), madera);
        Caja(silla, "Baranda", new Vector3(0f, h + 0.35f, -a), new Vector3(2 * a, 0.05f, 0.05f), metal);
        Caja(silla, "Baranda", new Vector3(0f, h + 0.35f, a), new Vector3(2 * a, 0.05f, 0.05f), metal);
        Caja(silla, "Reposapiés", new Vector3(-a - 0.05f, h - 0.55f, 0f), new Vector3(0.25f, 0.05f, 2 * a), madera);
        Caja(silla, "Frontal", new Vector3(-a - 0.05f, h - 0.25f, 0f), new Vector3(0.05f, 0.6f, 2 * a), metal);

        // El juez (público "horneado", Publico.cs: no cuesta casi nada) mirando hacia la red (-X)
        var juez = Publico.Crear(silla, Personajes.ENTRENADOR, Color.white);
        juez.go.name = "Juez";
        juez.go.transform.localPosition = new Vector3(0.05f, h + 0.03f - 0.42f, 0f);
        juez.go.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
    }

    /// Cuatro torres de focos en las esquinas. Las luces solo se encienden de noche
    /// (Graficos.AplicarHora); de día son postes apagados.
    static void Focos(Transform padre)
    {
        Material poste = MaterialOpaco(new Color(0.55f, 0.57f, 0.6f), 0.5f);
        Material carcasa = MaterialOpaco(new Color(0.16f, 0.17f, 0.19f), 0.4f);
        const float ALTO = 12f;
        float fx = ANCHO / 2f + 6.3f, fz = LARGO / 2f + 3.5f;
        foreach (float sx in new[] { -1f, 1f })
            foreach (float sz in new[] { -1f, 1f })
            {
                var torre = new GameObject("Torre de focos").transform;
                torre.SetParent(padre, false);
                torre.localPosition = new Vector3(sx * fx, 0f, sz * fz);
                Caja(torre, "Poste", new Vector3(0f, ALTO / 2f, 0f), new Vector3(0.28f, ALTO, 0.28f), poste);

                // La cabeza mira hacia un punto de la pista algo más cerca de su fondo
                var cabeza = new GameObject("Cabeza").transform;
                cabeza.SetParent(torre, false);
                cabeza.localPosition = new Vector3(0f, ALTO + 0.4f, 0f);
                Vector3 objetivo = new Vector3(-sx * 1.5f, 0f, sz * fz * 0.2f);
                cabeza.rotation = Quaternion.LookRotation(padre.TransformPoint(objetivo) - cabeza.position);
                Caja(cabeza, "Carcasa", new Vector3(0f, 0f, -0.1f), new Vector3(2.4f, 1.1f, 0.25f), carcasa);
                var lampara = Caja(cabeza, "Lámpara", new Vector3(0f, 0f, 0.04f), new Vector3(2.2f, 0.9f, 0.04f),
                                   MaterialOpaco(new Color(0.75f, 0.76f, 0.78f), 0.8f));

                var luz = new GameObject("Foco").AddComponent<Light>();
                luz.transform.SetParent(cabeza, false);
                luz.transform.localPosition = new Vector3(0f, 0f, 0.3f);
                luz.type = LightType.Spot;
                luz.color = new Color(1f, 0.97f, 0.9f);
                luz.intensity = 260f;
                luz.range = 45f;
                luz.spotAngle = 115f;
                luz.innerSpotAngle = 70f;
                luz.shadows = LightShadows.None;           // 16 sombras de focos serían carísimas
                Graficos.RegistrarLuzNocturna(luz, lampara.GetComponent<Renderer>(), new Color(1f, 0.97f, 0.88f));
            }
    }

    /// Colisionadores invisibles para la física de la pelota: suelo, red y muros altos.
    /// Los nombres ("Suelo", "Red") los usa la pelota para saber con qué ha chocado.
    public static void ConstruirFisica(Transform padre)
    {
        Colisionador(padre, "Suelo", new Vector3(0f, -0.5f, 0f), new Vector3(ANCHO + 14f, 1f, LARGO + 18f));
        float xPoste = ANCHO / 2f + 0.914f;
        Colisionador(padre, "Red", new Vector3(0f, FisicaTenis.ALTURA_RED / 2f, 0f),
                     new Vector3(2f * xPoste, FisicaTenis.ALTURA_RED, 0.06f));
        float alto = 12f;
        Colisionador(padre, "Muro", new Vector3(0f, alto / 2f, LARGO / 2f + 8.6f), new Vector3(ANCHO + 14f, alto, 0.3f));
        Colisionador(padre, "Muro", new Vector3(0f, alto / 2f, -(LARGO / 2f + 8.6f)), new Vector3(ANCHO + 14f, alto, 0.3f));
        Colisionador(padre, "Muro", new Vector3(-(ANCHO / 2f + 7.1f), alto / 2f, 0f), new Vector3(0.3f, alto, LARGO + 18f));
        Colisionador(padre, "Muro", new Vector3(ANCHO / 2f + 7.1f, alto / 2f, 0f), new Vector3(0.3f, alto, LARGO + 18f));
    }

    static void Colisionador(Transform padre, string nombre, Vector3 centro, Vector3 tam)
    {
        var go = new GameObject(nombre);
        go.transform.SetParent(padre, false);
        go.transform.localPosition = centro;
        go.AddComponent<BoxCollider>().size = tam;
    }

    /// Pista de una superficie concreta. El césped lleva las franjas del cortacésped.
    public static void Construir(Transform padre, Superficie superficie)
    {
        Color pista, exterior;
        Superficies.Colores(superficie, out pista, out exterior);
        Construir(padre, pista, exterior);
        if (superficie != Superficie.Cesped) return;
        Material claro = MaterialOpaco(pista * 1.18f);
        Material oscuro = MaterialOpaco(exterior * 1.12f);
        int n = 14;
        float banda = (LARGO + 16f) / n;
        for (int i = 0; i < n; i += 2)      // franjas a lo ancho, una sí y otra no
        {
            float z = -(LARGO + 16f) / 2f + banda * (i + 0.5f);
            bool dentro = Mathf.Abs(z) < LARGO / 2f - banda / 2f;
            Caja(padre, "Franja", new Vector3(0f, dentro ? 0.011f : 0.001f, z),
                 new Vector3(dentro ? ANCHO : ANCHO + 14f, 0.002f, banda), dentro ? claro : oscuro);
        }
    }

    /// Línea blanca entre dos puntos de la pista (en metros, coordenadas de la pista).
    static void Linea(Transform padre, Material mat, float x0, float y0, float x1, float y1)
    {
        Vector3 a = AUnity(x0, y0), b = AUnity(x1, y1);
        Vector3 centro = (a + b) / 2f;
        centro.y = 0.015f;
        bool aLoAncho = Mathf.Abs(b.x - a.x) > Mathf.Abs(b.z - a.z);
        Vector3 escala = aLoAncho
            ? new Vector3(Mathf.Abs(b.x - a.x) + GROSOR_LINEA, 0.01f, GROSOR_LINEA)
            : new Vector3(GROSOR_LINEA, 0.01f, Mathf.Abs(b.z - a.z));
        Caja(padre, "Linea", centro, escala, mat);
    }

    /// Crea un cubo sin colisionador (para decorado que no necesita física).
    public static GameObject Caja(Transform padre, string nombre, Vector3 posicion, Vector3 escala, Material mat)
    {
        return Primitiva(PrimitiveType.Cube, padre, nombre, posicion, escala, mat);
    }

    public static GameObject Primitiva(PrimitiveType tipo, Transform padre, string nombre,
                                       Vector3 posicionLocal, Vector3 escala, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(tipo);
        go.name = nombre;
        Object.Destroy(go.GetComponent<Collider>());
        go.transform.SetParent(padre, false);
        go.transform.localPosition = posicionLocal;
        go.transform.localScale = escala;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        return go;
    }
}
