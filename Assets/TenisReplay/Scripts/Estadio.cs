using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// ESTADIO CENTRAL: la pista de la gran final, al norte del polideportivo.
///  - Gradas altas en los cuatro lados (la del sur, más baja, para no tapar la cámara de TV),
///    con público de verdad en las primeras filas y un "mosaico" de gente pintado en las de arriba.
///  - Palco de autoridades con cristalera, cámaras de televisión (una en plataforma, una a pie
///    de pista y una "spidercam" colgada de cables), vallas de publicidad, techo y torres de luz.
///  - Se abre al ganar los tres torneos en normal y en difícil (Progreso.FinalDesbloqueada).
///    Mientras tanto la reja de la entrada está cerrada y sus luces en rojo.
///  - Allí espera el jefe final: Roger Federer, «Su Majestad» (ver JEFE_*).
/// Todo en coordenadas locales al centro de la pista (la red).
/// </summary>
public static class Estadio
{
    public static readonly Vector3 ORIGEN = new Vector3(0f, 0f, 80f);

    // El jefe final: Roger Federer, la leyenda retirada, que en el juego vuelve de la retirada
    // para defender su corona en la pista central. De blanco impecable, como en Wimbledon,
    // y juega con todo: liftado, cortado, dejadas, globos...
    public const string JEFE_NOMBRE = "Roger Federer";
    public const string JEFE_APODO = "Su Majestad";
    public static readonly Color JEFE_ROPA = new Color(0.97f, 0.97f, 0.97f);
    public static readonly Color JEFE_COLOR = new Color(1f, 0.8f, 0.25f);

    const float L = PistaTenis.LARGO / 2f, A = PistaTenis.ANCHO / 2f;
    const float BORDE_X = A + 7.4f, BORDE_Z = L + 9.6f;     // donde empiezan las gradas (fuera del muro)
    const float FILA = 1f, ESCALON = 0.6f;

    static GameObject reja;
    static Renderer[] lucesPuerta;
    static Material rojo, verde;

    public static Polideportivo.Pista Construir(Transform mundo)
    {
        var p = new Polideportivo.Pista
        {
            indice = 99,
            superficie = Superficie.Dura,
            rival = JEFE_NOMBRE,
            colorRival = JEFE_COLOR,
            modeloRival = Personajes.HUGO,
            tinteRival = JEFE_ROPA,
            origen = ORIGEN,
        };
        p.raiz = new GameObject("Estadio central").transform;
        p.raiz.SetParent(mundo, false);
        p.raiz.position = ORIGEN;
        Transform r = p.raiz;

        // Pista azul noche con el exterior casi negro, como en las finales de la tele
        PistaTenis.Construir(r, new Color(0.1f, 0.2f, 0.45f), new Color(0.07f, 0.08f, 0.11f));
        PistaTenis.ConstruirFisica(r);

        var rnd = new System.Random(77);
        Material gris = PistaTenis.MaterialOpaco(new Color(0.5f, 0.52f, 0.56f), 0.3f);
        Material oscuro = PistaTenis.MaterialOpaco(new Color(0.14f, 0.15f, 0.18f), 0.4f);
        Material gente = Graficos.ConTextura(Color.white, TexturaGente(), new Vector2(14f, 1f), 0.05f);

        // --- Gradas: laterales (12 filas, con techo), norte (10 filas) y sur (6, sin techo) ---
        Grada(r, gris, gente, new Vector3(1f, 0f, 0f), 12, 2f * BORDE_Z, rnd, p.publico, 2);
        Grada(r, gris, gente, new Vector3(-1f, 0f, 0f), 12, 2f * BORDE_Z, rnd, p.publico, 2);
        Grada(r, gris, gente, new Vector3(0f, 0f, 1f), 10, 2f * (BORDE_X + 12f), rnd, p.publico, 2);
        Grada(r, gris, gente, new Vector3(0f, 0f, -1f), 6, 2f * (BORDE_X + 12f), rnd, null, 0);

        Techo(r, oscuro);
        Vallas(r);
        Palco(r, rnd);
        CamarasTV(r, oscuro);
        Fachada(r, oscuro, out p.puerta);
        return p;
    }

    /// Una grada: 'n' filas que suben hacia fuera en la dirección 'fuera' (±X o ±Z).
    /// Las 'conGente' primeras filas llevan público de verdad; el resto, la textura de gente.
    static void Grada(Transform r, Material cemento, Material gente, Vector3 fuera, int n, float largo,
                      System.Random rnd, List<Publico.Espectador> publico, int conGente)
    {
        bool enX = Mathf.Abs(fuera.x) > 0.5f;
        float inicio = enX ? BORDE_X : BORDE_Z;
        for (int f = 0; f < n; f++)
        {
            float alto = ESCALON * (f + 1);
            float d = inicio + FILA * (f + 0.5f);
            Vector3 centro = fuera * d + new Vector3(0f, alto / 2f, 0f);
            Vector3 tam = enX ? new Vector3(FILA, alto, largo) : new Vector3(largo, alto, FILA);
            Bloque(r, "Grada", centro, tam, f < conGente ? cemento : gente);
        }
        // Muro de atrás
        float dFin = inicio + FILA * n + 0.2f;
        Vector3 tamMuro = enX ? new Vector3(0.4f, ESCALON * n + 2f, largo) : new Vector3(largo, ESCALON * n + 2f, 0.4f);
        Bloque(r, "Muro grada", fuera * dFin + new Vector3(0f, (ESCALON * n + 2f) / 2f, 0f), tamMuro, cemento);

        if (publico == null) return;
        Quaternion mira = Quaternion.LookRotation(-fuera);
        for (int f = 0; f < conGente; f++)
            for (float s = -largo / 2f + 1f; s <= largo / 2f - 1f; s += 1.05f)
            {
                if (rnd.NextDouble() > 0.6) continue;
                var color = Color.HSVToRGB((float)rnd.NextDouble(), 0.35f + 0.5f * (float)rnd.NextDouble(), 0.5f + 0.5f * (float)rnd.NextDouble());
                var persona = Publico.Crear(r, Personajes.Aleatorio(rnd), color);
                var t = persona.go.transform;
                float d = inicio + FILA * (f + 0.5f);
                Vector3 lateral = enX ? new Vector3(0f, 0f, s) : new Vector3(s, 0f, 0f);
                t.localPosition = fuera * d + lateral + new Vector3(0f, ESCALON * (f + 1) - 0.42f, 0f);
                t.localRotation = mira;
                t.localScale = Vector3.one * (0.93f + 0.12f * (float)rnd.NextDouble());
                publico.Add(persona);
            }
    }

    /// Techo voladizo sobre las gradas laterales y la norte, con torres de luz en el borde.
    static void Techo(Transform r, Material mat)
    {
        float altoLat = ESCALON * 12 + 4.5f, altoNorte = ESCALON * 10 + 4.5f;
        foreach (float sx in new[] { -1f, 1f })
        {
            var t = Bloque(r, "Techo", new Vector3(sx * (BORDE_X + 8.5f), altoLat, 0f), new Vector3(10f, 0.4f, 2f * BORDE_Z + 2f), mat);
            t.transform.localRotation = Quaternion.Euler(0f, 0f, sx * -6f);
            for (float z = -BORDE_Z + 4f; z <= BORDE_Z - 4f; z += 8f)
                Bloque(r, "Pilar", new Vector3(sx * (BORDE_X + 13f), altoLat / 2f, z), new Vector3(0.5f, altoLat, 0.5f), mat);
            Focos(r, new Vector3(sx * (BORDE_X + 4f), altoLat - 0.6f, 0f), 2f * BORDE_Z - 8f, true);
        }
        Bloque(r, "Techo", new Vector3(0f, altoNorte, BORDE_Z + 7.5f), new Vector3(2f * (BORDE_X + 12f), 0.4f, 9f), mat)
            .transform.localRotation = Quaternion.Euler(6f, 0f, 0f);
    }

    /// Fila de focos colgados del techo (solo se encienden de noche: la final se juega de noche).
    static void Focos(Transform r, Vector3 pos, float largo, bool alongZ)
    {
        Material carcasa = PistaTenis.MaterialOpaco(new Color(0.15f, 0.15f, 0.17f), 0.4f);
        Material lamp = PistaTenis.MaterialOpaco(new Color(0.75f, 0.76f, 0.78f), 0.8f);
        for (int i = 0; i < 4; i++)
        {
            float s = -largo / 2f + largo * (i + 0.5f) / 4f;
            Vector3 p = pos + (alongZ ? new Vector3(0f, 0f, s) : new Vector3(s, 0f, 0f));
            var cabeza = new GameObject("Foco estadio").transform;
            cabeza.SetParent(r, false);
            cabeza.localPosition = p;
            cabeza.rotation = Quaternion.LookRotation(r.TransformPoint(new Vector3(0f, 0f, p.z * 0.6f)) - cabeza.position);
            PistaTenis.Caja(cabeza, "Carcasa", new Vector3(0f, 0f, -0.1f), new Vector3(1.8f, 0.8f, 0.25f), carcasa);
            var lampara = PistaTenis.Caja(cabeza, "Lámpara", new Vector3(0f, 0f, 0.04f), new Vector3(1.6f, 0.65f, 0.04f), lamp);
            var luz = new GameObject("Luz").AddComponent<Light>();
            luz.transform.SetParent(cabeza, false);
            luz.type = LightType.Spot;
            luz.color = new Color(1f, 0.97f, 0.92f);
            luz.intensity = 140f;
            luz.range = 40f;
            luz.spotAngle = 95f;
            luz.innerSpotAngle = 55f;
            luz.shadows = LightShadows.None;
            Graficos.RegistrarLuzNocturna(luz, lampara.GetComponent<Renderer>(), new Color(1f, 0.97f, 0.9f));
        }
    }

    /// Vallas de publicidad alrededor de la pista (marcas inventadas).
    static void Vallas(Transform r)
    {
        string[] marcas = { "TENIS 3D", "UEx", "OPENCV", "FINAL", "IMAGEN DIGITAL", "UNITY" };
        Color[] fondos = { new Color(0.08f, 0.2f, 0.5f), new Color(0.6f, 0.08f, 0.1f), new Color(0.05f, 0.35f, 0.2f) };
        float x = A + 6.9f, z = L + 8.4f;
        int k = 0;
        foreach (float s in new[] { -1f, 1f })
        {
            for (float zz = -z + 4f; zz <= z - 4f; zz += 8f, k++)
            {
                PistaTenis.Caja(r, "Valla", new Vector3(s * x, 0.5f, zz), new Vector3(0.15f, 1f, 7.8f), PistaTenis.MaterialOpaco(fondos[k % 3], 0.4f));
                Texto3D.Crear(r, marcas[k % marcas.Length], new Vector3(s * (x - 0.1f), 0.5f, zz), 0.035f, Color.white, s > 0 ? 90f : -90f);
            }
            for (float xx = -x + 4f; xx <= x - 4f; xx += 8f, k++)
            {
                PistaTenis.Caja(r, "Valla", new Vector3(xx, 0.5f, s * z), new Vector3(7.8f, 1f, 0.15f), PistaTenis.MaterialOpaco(fondos[k % 3], 0.4f));
                Texto3D.Crear(r, marcas[k % marcas.Length], new Vector3(xx, 0.5f, s * (z - 0.1f)), 0.035f, Color.white, s > 0 ? 0f : 180f);
            }
        }
    }

    /// Palco de autoridades en la grada oeste, a media altura, con cristalera y gente elegante.
    static void Palco(Transform r, System.Random rnd)
    {
        float x = -(BORDE_X + 5.5f), y = ESCALON * 6;
        Material madera = PistaTenis.MaterialOpaco(new Color(0.35f, 0.22f, 0.14f), 0.4f);
        Material oro = PistaTenis.MaterialOpaco(new Color(1f, 0.78f, 0.25f), 0.8f);
        Material cristal = PistaTenis.MaterialTransparente(new Color(0.6f, 0.75f, 0.9f, 0.25f));
        Bloque(r, "Palco", new Vector3(x + 0.5f, y + 0.1f, 0f), new Vector3(5f, 0.2f, 10f), madera);
        PistaTenis.Caja(r, "Barandilla palco", new Vector3(x + 2.9f, y + 0.6f, 0f), new Vector3(0.12f, 1f, 10f), oro);
        PistaTenis.Caja(r, "Cristal palco", new Vector3(x + 2.9f, y + 1.7f, 0f), new Vector3(0.04f, 1.6f, 10f), cristal);
        PistaTenis.Caja(r, "Techo palco", new Vector3(x + 0.5f, y + 2.6f, 0f), new Vector3(5f, 0.2f, 10.4f), madera);
        Texto3D.Crear(r, "PALCO", new Vector3(x + 2.95f, y + 2.95f, 0f), 0.04f, new Color(1f, 0.85f, 0.4f), -90f);
        Color[] trajes = { new Color(0.1f, 0.1f, 0.15f), new Color(0.25f, 0.25f, 0.3f), new Color(0.5f, 0.1f, 0.15f), Color.white };
        for (int i = 0; i < 8; i++)
        {
            var persona = Publico.Crear(r, Personajes.Aleatorio(rnd), trajes[i % trajes.Length]);
            var t = persona.go.transform;
            t.localPosition = new Vector3(x + 1.2f, y + 0.2f + 0.45f - 0.42f, -4f + i * 1.1f);
            t.localRotation = Quaternion.Euler(0f, 90f, 0f);
        }
    }

    /// Cámaras de televisión: plataforma detrás del fondo sur, cámara a pie de pista y spidercam.
    static void CamarasTV(Transform r, Material oscuro)
    {
        Material rojo = PistaTenis.MaterialOpaco(new Color(0.8f, 0.1f, 0.1f), 0.5f);
        Camara(r, new Vector3(-4f, ESCALON * 6, -(BORDE_Z + 5.5f)), 0f, oscuro, rojo);         // arriba de la grada sur
        Camara(r, new Vector3(A + 5f, 0f, -2f), -90f, oscuro, rojo);                          // a pie de pista
        Camara(r, new Vector3(-(A + 5f), 0f, L + 4f), 135f, oscuro, rojo);

        // Spidercam: una cámara colgada de cuatro cables sobre la pista
        Vector3 spider = new Vector3(3f, 15f, -4f);
        PistaTenis.Caja(r, "Spidercam", spider, new Vector3(0.6f, 0.4f, 0.6f), oscuro);
        PistaTenis.Primitiva(PrimitiveType.Sphere, r, "Lente spidercam", spider + new Vector3(0f, -0.3f, 0f), Vector3.one * 0.3f, rojo);
        Material cable = PistaTenis.MaterialOpaco(new Color(0.1f, 0.1f, 0.1f), 0.3f);
        float alto = ESCALON * 12 + 4.5f;
        foreach (float sx in new[] { -1f, 1f })
            foreach (float sz in new[] { -1f, 1f })
            {
                Vector3 ancla = new Vector3(sx * (BORDE_X + 4f), alto, sz * (BORDE_Z - 2f));
                Vector3 m = (spider + ancla) / 2f;
                var c = PistaTenis.Caja(r, "Cable", m, new Vector3(0.03f, 0.03f, Vector3.Distance(spider, ancla)), cable);
                c.transform.localRotation = Quaternion.LookRotation(ancla - spider);
            }
    }

    static void Camara(Transform r, Vector3 pos, float giro, Material oscuro, Material rojo)
    {
        var go = new GameObject("Cámara TV").transform;
        go.SetParent(r, false);
        go.localPosition = pos;
        go.localRotation = Quaternion.Euler(0f, giro, 0f);
        foreach (float a in new[] { 0f, 120f, 240f })
        {
            var pata = PistaTenis.Caja(go, "Trípode", Quaternion.Euler(0f, a, 0f) * new Vector3(0f, 0.6f, 0.25f), new Vector3(0.05f, 1.3f, 0.05f), oscuro);
            pata.transform.localRotation = Quaternion.Euler(-12f, a, 0f);
        }
        PistaTenis.Caja(go, "Cuerpo", new Vector3(0f, 1.35f, 0f), new Vector3(0.35f, 0.4f, 0.7f), oscuro);
        var lente = PistaTenis.Primitiva(PrimitiveType.Cylinder, go, "Lente", new Vector3(0f, 1.35f, 0.5f), new Vector3(0.2f, 0.2f, 0.2f), oscuro);
        lente.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        PistaTenis.Primitiva(PrimitiveType.Sphere, go, "Piloto", new Vector3(0.12f, 1.6f, 0.1f), Vector3.one * 0.06f, rojo);
    }

    /// Fachada sur con la entrada, el nombre del estadio y la reja (cerrada hasta desbloquear la final).
    static void Fachada(Transform r, Material oscuro, out Vector3 puerta)
    {
        float z = -(BORDE_Z + FILA * 6 + 0.6f);
        Material piedra = PistaTenis.MaterialOpaco(new Color(0.78f, 0.75f, 0.7f), 0.2f);
        Material oro = PistaTenis.MaterialOpaco(new Color(1f, 0.78f, 0.25f), 0.8f);
        Bloque(r, "Fachada", new Vector3(-12f, 4f, z), new Vector3(16f, 8f, 0.8f), piedra);
        Bloque(r, "Fachada", new Vector3(12f, 4f, z), new Vector3(16f, 8f, 0.8f), piedra);
        Bloque(r, "Dintel", new Vector3(0f, 6.5f, z), new Vector3(8f, 3f, 0.8f), piedra);
        PistaTenis.Caja(r, "Franja", new Vector3(0f, 7.6f, z - 0.45f), new Vector3(30f, 0.3f, 0.1f), oro);
        Texto3D.Crear(r, "ESTADIO CENTRAL", new Vector3(0f, 6.4f, z - 0.45f), 0.11f, new Color(0.15f, 0.15f, 0.18f), 0f);
        Texto3D.Crear(r, "GRAN FINAL", new Vector3(0f, 9.2f, z - 0.45f), 0.08f, new Color(1f, 0.85f, 0.35f), 0f);

        // Reja de la entrada y dos luces (rojas: cerrada; verdes: final desbloqueada)
        reja = Bloque(r, "Reja", new Vector3(0f, 2.5f, z), new Vector3(8f, 5f, 0.2f), PistaTenis.MaterialTransparente(new Color(0.2f, 0.2f, 0.22f, 0.8f)));
        for (float x = -3.5f; x <= 3.5f; x += 0.5f)
            PistaTenis.Caja(reja.transform, "Barrote", new Vector3(x / 8f, 0f, -0.8f), new Vector3(0.008f, 1f, 1f), oscuro);
        rojo = PistaTenis.MaterialOpaco(new Color(1f, 0.15f, 0.1f), 0.5f);
        verde = PistaTenis.MaterialOpaco(new Color(0.2f, 1f, 0.3f), 0.5f);
        foreach (var m in new[] { rojo, verde }) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", m.color * 2f); }
        lucesPuerta = new[]
        {
            PistaTenis.Primitiva(PrimitiveType.Sphere, r, "Luz puerta", new Vector3(-4.6f, 4.6f, z - 0.5f), Vector3.one * 0.5f, rojo).GetComponent<Renderer>(),
            PistaTenis.Primitiva(PrimitiveType.Sphere, r, "Luz puerta", new Vector3(4.6f, 4.6f, z - 0.5f), Vector3.one * 0.5f, rojo).GetComponent<Renderer>(),
        };
        puerta = ORIGEN + new Vector3(0f, 0f, z - 2.5f);
        Actualizar();
    }

    /// Abre o cierra la entrada según el progreso del torneo.
    public static void Actualizar()
    {
        bool abierta = Progreso.FinalDesbloqueada;
        if (reja != null) reja.SetActive(!abierta);
        if (lucesPuerta != null) foreach (var l in lucesPuerta) if (l != null) l.sharedMaterial = abierta ? verde : rojo;
    }

    static GameObject Bloque(Transform padre, string nombre, Vector3 pos, Vector3 tam, Material mat)
    {
        var go = PistaTenis.Caja(padre, nombre, pos, tam, mat);
        go.AddComponent<BoxCollider>();
        return go;
    }

    /// Textura de "gente" para las filas altas: cabezas y camisetas de colores sobre asientos.
    static Texture2D TexturaGente()
    {
        const int W = 256, H = 32;
        var t = new Texture2D(W, H, TextureFormat.RGBA32, true);
        var px = new Color32[W * H];
        var rnd = new System.Random(3);
        for (int i = 0; i < px.Length; i++) px[i] = new Color32(48, 52, 60, 255);
        for (int k = 0; k < 60; k++)
        {
            int cx = rnd.Next(W);
            if (rnd.NextDouble() < 0.15) continue;                        // asiento vacío
            Color camiseta = Color.HSVToRGB((float)rnd.NextDouble(), 0.4f + 0.5f * (float)rnd.NextDouble(), 0.5f + 0.5f * (float)rnd.NextDouble());
            Color piel = Color.Lerp(new Color(0.95f, 0.8f, 0.68f), new Color(0.45f, 0.3f, 0.2f), (float)rnd.NextDouble());
            for (int y = 0; y < H; y++)
                for (int x = -3; x <= 3; x++)
                {
                    int xx = (cx + x + W) % W;
                    if (y < 18 && Mathf.Abs(x) <= 3) px[y * W + xx] = camiseta;                          // cuerpo
                    else if (y >= 19 && y < 27 && x * x + (y - 23) * (y - 23) <= 9) px[y * W + xx] = piel;  // cabeza
                }
        }
        t.SetPixels32(px);
        t.Apply();
        t.wrapMode = TextureWrapMode.Repeat;
        return t;
    }
}
