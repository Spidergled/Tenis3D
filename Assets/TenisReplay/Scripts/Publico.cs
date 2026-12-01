using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// El público de las gradas, en versión LIGERA.
///
/// Animar ~150 personas de ~55k triángulos cada una (una PlayableGraph y una malla con
/// esqueleto por persona) dejaba el polideportivo a muy pocos fotogramas por segundo.
/// Como el público casi no se mueve, aquí se "fotografía" UNA vez cada modelo en su pose
/// (SkinnedMeshRenderer.BakeMesh) y todos los espectadores de ese modelo comparten esas
/// mallas fijas: Unity ya no tiene que calcular huesos ni deformar mallas cada fotograma.
///
/// Para aplaudir se hornean tres fotogramas de la animación "Aplaudir" y se van
/// alternando (como un flipbook), que de lejos se ve igual que la animación completa.
/// </summary>
public static class Publico
{
    const int FOTOS_APLAUSO = 3;
    public const int CAPA_GENTE = 30;       // capa sin nombre que el minimapa no pinta

    /// Una pieza del modelo (cuerpo, pelo, ropa...) ya horneada.
    public class Parte
    {
        public string nombre;
        public Vector3 posicion;
        public Quaternion rotacion;
        public Material[] materiales;
        public Mesh sentado;
        public Mesh[] aplauso;
    }

    static readonly Dictionary<string, Parte[]> poses = new Dictionary<string, Parte[]>();

    /// Una persona del público.
    public class Espectador
    {
        public GameObject go;
        MeshFilter[] filtros;
        Parte[] partes;
        Jugador animado;                     // solo si no se pudo hornear (muñeco de primitivas)
        int foto = -1;                       // -1 = sentado; 0..2 = fotograma del aplauso
        float fase;
        bool aplaudiendo;

        public Espectador(GameObject go, Parte[] partes, MeshFilter[] filtros)
        { this.go = go; this.partes = partes; this.filtros = filtros; }

        public Espectador(Jugador j) { animado = j; go = j.gameObject; }

        public void Aplaudir(bool si)
        {
            aplaudiendo = si;
            fase = Random.value * FOTOS_APLAUSO;
            if (animado != null) animado.Base(si ? "Aplaudir" : "Sentado");
            else if (!si) PonerFoto(-1);
        }

        public void Actualizar(float dt)
        {
            if (animado != null) { animado.Animar(dt); return; }
            if (!aplaudiendo) return;
            fase += dt * 7f;                          // ~7 cambios por segundo
            PonerFoto((int)fase % FOTOS_APLAUSO);
        }

        void PonerFoto(int f)
        {
            if (f == foto) return;
            foto = f;
            for (int i = 0; i < filtros.Length; i++)
            {
                var p = partes[i];
                filtros[i].sharedMesh = f < 0 || p.aplauso == null ? p.sentado : p.aplauso[f];
            }
        }
    }

    /// Las dos gradas de una pista con su público, y el aplauso de toda la grada.
    public class Gradas
    {
        public readonly List<Espectador> gente = new List<Espectador>();
        float tFin;

        /// Aplauden (casi todos) durante 'segundos'.
        public void Aplaudir(float segundos)
        {
            foreach (var persona in gente) if (Random.value < 0.85f) persona.Aplaudir(true);
            tFin = Time.time + segundos;
        }

        public void Actualizar(float dt)
        {
            foreach (var persona in gente) persona.Actualizar(dt);
            if (tFin > 0f && Time.time > tFin)
            {
                foreach (var persona in gente) persona.Aplaudir(false);
                tFin = 0f;
            }
        }
    }

    /// Gradas de tres filas a los dos lados de la pista (fuera del muro), con público sentado
    /// mirando a la pista. 'solidas': con colisionador (en el polideportivo no se atraviesan).
    public static Gradas CrearGradas(Transform raiz, Color colorAsiento, int porGrada, int semilla, bool solidas)
    {
        var g = new Gradas();
        Material escalon = PistaTenis.MaterialOpaco(new Color(0.55f, 0.57f, 0.6f));
        Material asiento = PistaTenis.MaterialOpaco(colorAsiento);
        var rnd = new System.Random(semilla);
        foreach (int lado in new[] { -1, 1 })
        {
            const int FILAS = 3;
            float x0 = PistaTenis.ANCHO / 2f + 7.6f;
            for (int f = 0; f < FILAS; f++)
            {
                float alto = 0.45f * (f + 1), x = lado * (x0 + 0.45f + f * 0.9f);
                Bloque(raiz, "Grada", new Vector3(x, alto / 2f, 0f), new Vector3(0.9f, alto, 22f), f % 2 == 0 ? escalon : asiento, solidas);
            }
            Bloque(raiz, "Grada fondo", new Vector3(lado * (x0 + FILAS * 0.9f + 0.15f), 1.1f, 0f), new Vector3(0.3f, 2.2f, 22f), escalon, solidas);

            int sentados = 0;
            for (int f = 0; f < FILAS && sentados < porGrada; f++)
                for (float z = -10f; z <= 10f && sentados < porGrada; z += 1.05f)
                {
                    if (rnd.NextDouble() > 0.55) continue;      // asientos vacíos aquí y allá
                    var color = Color.HSVToRGB((float)rnd.NextDouble(), 0.35f + 0.5f * (float)rnd.NextDouble(), 0.5f + 0.5f * (float)rnd.NextDouble());
                    var persona = Crear(raiz, Personajes.Aleatorio(rnd), color);
                    var t = persona.go.transform;
                    t.localPosition = new Vector3(lado * (x0 + 0.45f + f * 0.9f), 0.45f * (f + 1) - 0.42f, z);
                    t.localRotation = Quaternion.Euler(0f, lado > 0 ? -90f : 90f, 0f);
                    t.localScale = Vector3.one * (0.93f + 0.12f * (float)rnd.NextDouble());
                    g.gente.Add(persona);
                    sentados++;
                }
        }
        return g;
    }

    static void Bloque(Transform padre, string nombre, Vector3 pos, Vector3 tam, Material mat, bool solido)
    {
        var go = PistaTenis.Caja(padre, nombre, pos, tam, mat);
        if (solido) go.AddComponent<BoxCollider>();
    }

    /// Crea un espectador sentado del modelo 'modelo' con la ropa teñida de 'tinte'.
    public static Espectador Crear(Transform padre, string modelo, Color tinte)
    {
        var partes = Pose(modelo);
        if (partes == null)
        {
            // Sin modelo 3D: el muñeco de siempre (Jugador ya sabe hacerlo)
            var j = Jugador.Crear(padre, "Espectador", false, tinte, false, true, modelo);
            j.Base("Sentado");
            return new Espectador(j);
        }

        var go = new GameObject("Espectador");
        go.layer = CAPA_GENTE;
        go.transform.SetParent(padre, false);
        var filtros = new MeshFilter[partes.Length];
        for (int i = 0; i < partes.Length; i++)
        {
            var p = partes[i];
            var g = new GameObject(p.nombre);
            g.layer = CAPA_GENTE;
            g.transform.SetParent(go.transform, false);
            g.transform.localPosition = p.posicion;
            g.transform.localRotation = p.rotacion;
            filtros[i] = g.AddComponent<MeshFilter>();
            filtros[i].sharedMesh = p.sentado;
            var r = g.AddComponent<MeshRenderer>();
            r.sharedMaterials = p.materiales;
            r.shadowCastingMode = ShadowCastingMode.Off;     // las sombras de 150 personas cuestan mucho
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            if (tinte != Color.white && Jugador.SeTine(p.nombre)) Jugador.Tenir(r, tinte);
        }
        return new Espectador(go, partes, filtros);
    }

    /// Hornea (una sola vez por modelo) la pose sentada y los fotogramas del aplauso.
    static Parte[] Pose(string modelo)
    {
        Parte[] partes;
        if (poses.TryGetValue(modelo, out partes)) return partes;
        poses[modelo] = null;

        string ruta;
        var prefab = Personajes.Cargar(modelo, out ruta);
        var clips = ruta == null ? null : AnimadorTenista.ClipsDe(ruta);
        if (prefab == null || clips == null) return null;
        var sentado = AnimadorTenista.Clip(clips, "Sentado");
        if (sentado == null) return null;
        var aplaudir = AnimadorTenista.Clip(clips, "Aplaudir");

        // Copia temporal del modelo para ponerla en cada pose y fotografiarla
        var inst = Object.Instantiate(prefab);
        inst.transform.position = Vector3.zero;
        inst.transform.rotation = Quaternion.identity;
        var raiz = inst.GetComponentInChildren<Animator>();
        GameObject animado = raiz != null ? raiz.gameObject : inst;

        var lista = new List<Parte>();
        var pieles = new List<SkinnedMeshRenderer>();
        foreach (var r in inst.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            if (r.name.Contains("Raqueta")) continue;          // el público no lleva raqueta
            Jugador.PrepararMateriales(r);
            pieles.Add(r);
            lista.Add(new Parte { nombre = r.name, materiales = r.sharedMaterials });
        }

        sentado.SampleAnimation(animado, sentado.length * 0.5f);
        Hornear(pieles, lista, inst.transform, true, -1);
        if (aplaudir != null)
        {
            foreach (var p in lista) p.aplauso = new Mesh[FOTOS_APLAUSO];
            for (int f = 0; f < FOTOS_APLAUSO; f++)
            {
                aplaudir.SampleAnimation(animado, aplaudir.length * (0.2f + 0.6f * f / (FOTOS_APLAUSO - 1)));
                Hornear(pieles, lista, inst.transform, false, f);
            }
        }

        inst.SetActive(false);
        Object.Destroy(inst);
        partes = lista.ToArray();
        poses[modelo] = partes;
        return partes;
    }

    static void Hornear(List<SkinnedMeshRenderer> pieles, List<Parte> lista, Transform raiz, bool guardarSitio, int foto)
    {
        for (int i = 0; i < pieles.Count; i++)
        {
            var malla = new Mesh { name = pieles[i].name + (foto < 0 ? " sentado" : " aplauso " + foto) };
            pieles[i].BakeMesh(malla, true);        // true: incluye la escala del hueso/objeto
            malla.UploadMeshData(true);              // ya no se va a tocar: libera la copia en CPU
            if (guardarSitio)
            {
                var t = pieles[i].transform;
                // la copia está en el origen y sin girar: su posición en el mundo ya es la
                // posición dentro del espectador (y así se respeta la escala del FBX)
                lista[i].posicion = t.position - raiz.position;
                lista[i].rotacion = t.rotation;
            }
            if (foto < 0) lista[i].sentado = malla;
            else lista[i].aplauso[foto] = malla;
        }
    }
}
