using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

/// <summary>
/// Reproduce las animaciones del tenista con la API de Playables de Unity, sin necesidad
/// de crear un Animator Controller: se cargan del FBX (carpeta Resources) y se mezclan por código.
///
///  - Espera, Caminar y Correr se mezclan según la velocidad del personaje.
///  - Derecha, Reves y Saque (golpes) se reproducen una vez por encima de lo anterior.
///  - Sentado, Aplaudir y Trofeo son "poses base" en bucle (público y ceremonia del trofeo).
/// </summary>
public class AnimadorTenista
{
    static readonly string[] Nombres = { "Espera", "Correr", "Derecha", "Reves", "Saque", "Caminar", "Sentado", "Aplaudir", "Trofeo" };
    const int ESPERA = 0, CORRER = 1, CAMINAR = 5;
    const int OBLIGATORIAS = 5;                          // las 5 primeras son imprescindibles

    // Cada modelo lleva sus propias animaciones (sus huesos tienen otras medidas): una lista por modelo
    static readonly Dictionary<string, AnimationClip[]> clipsCargados = new Dictionary<string, AnimationClip[]>();

    PlayableGraph grafo;
    AnimationMixerPlayable mezclador;
    readonly AnimationClipPlayable[] clips = new AnimationClipPlayable[Nombres.Length];
    readonly float[] duracion = new float[Nombres.Length];
    readonly float[] peso = new float[Nombres.Length];
    readonly bool[] hay = new bool[Nombres.Length];
    readonly float[] objetivo = new float[Nombres.Length];   // se reutiliza: sin basura cada fotograma
    readonly int[] bucles = new int[4];
    int golpe = -1, baseFija = -1;
    float tGolpe, velocidadGolpe = 1f;
    public bool Valido { get; private set; }

    /// Las animaciones de un modelo (para hornear poses en Publico.cs). null si faltan.
    public static AnimationClip[] ClipsDe(string ruta) { return Clips(ruta); }

    /// Una animación concreta de la lista ("Sentado", "Aplaudir"...), o null si no está.
    public static AnimationClip Clip(AnimationClip[] lista, string nombre)
    {
        int i = System.Array.IndexOf(Nombres, nombre);
        return lista == null || i < 0 ? null : lista[i];
    }

    /// Carga una vez las animaciones del FBX. Devuelve null si falta alguna imprescindible.
    static AnimationClip[] Clips(string ruta)
    {
        AnimationClip[] lista;
        if (clipsCargados.TryGetValue(ruta, out lista)) return lista;
        clipsCargados[ruta] = null;
        var todos = Resources.LoadAll<AnimationClip>(ruta);
        var porNombre = new Dictionary<string, AnimationClip>();
        foreach (var c in todos)
        {
            if (c.name.StartsWith("__preview__")) continue;
            foreach (var n in Nombres)                 // en el FBX se llaman "Armature|Correr", etc.
                if (c.name == n || c.name.EndsWith("|" + n)) porNombre[n] = c;
        }
        for (int i = 0; i < OBLIGATORIAS; i++)
            if (!porNombre.ContainsKey(Nombres[i]))
            {
                Debug.LogWarning("[Tenis] Falta la animación " + Nombres[i] + " en Resources/" + ruta);
                return null;
            }
        lista = new AnimationClip[Nombres.Length];
        for (int i = 0; i < Nombres.Length; i++)
            lista[i] = porNombre.ContainsKey(Nombres[i]) ? porNombre[Nombres[i]] : null;
        clipsCargados[ruta] = lista;
        return lista;
    }

    /// ruta: el modelo (en Resources) del que salen las animaciones.
    /// 'ahorrar': deja de animar cuando no se ve (para el público y los paseantes).
    public AnimadorTenista(Animator animator, string ruta, bool ahorrar = false)
    {
        var lista = ruta == null ? null : Clips(ruta);
        if (animator == null || lista == null) return;
        animator.applyRootMotion = false;
        animator.cullingMode = ahorrar ? AnimatorCullingMode.CullCompletely : AnimatorCullingMode.AlwaysAnimate;

        grafo = PlayableGraph.Create("Tenista");
        grafo.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
        var salida = AnimationPlayableOutput.Create(grafo, "Animacion", animator);
        mezclador = AnimationMixerPlayable.Create(grafo, lista.Length);
        salida.SetSourcePlayable(mezclador);
        for (int i = 0; i < lista.Length; i++)
        {
            if (lista[i] == null) continue;
            hay[i] = true;
            clips[i] = AnimationClipPlayable.Create(grafo, lista[i]);
            clips[i].SetApplyFootIK(false);
            duracion[i] = Mathf.Max(0.05f, lista[i].length);
            grafo.Connect(clips[i], 0, mezclador, i);
        }
        peso[ESPERA] = 1f;
        AplicarPesos();
        grafo.Play();
        Valido = true;
    }

    /// Lanza un golpe ("Derecha", "Reves" o "Saque") desde el instante 'desde' (0-1 de la animación).
    public void Golpe(string nombre, float desde = 0f, float velocidad = 1f)
    {
        int i = Indice(nombre);
        if (i < 0) return;
        golpe = i;
        velocidadGolpe = velocidad;
        tGolpe = desde * duracion[i];
        clips[i].SetTime(tGolpe);
    }

    /// Pose base en bucle ("Sentado", "Aplaudir", "Trofeo"...); null para volver a lo normal.
    public void Base(string nombre)
    {
        int i = nombre == null ? -1 : Indice(nombre);
        if (i == baseFija) return;
        baseFija = i;
        if (i >= 0) clips[i].SetTime(Random.Range(0f, duracion[i]));   // que no aplaudan todos a la vez
    }

    int Indice(string nombre)
    {
        if (!Valido) return -1;
        int i = System.Array.IndexOf(Nombres, nombre);
        return i >= 0 && hay[i] ? i : -1;
    }

    public bool Golpeando { get { return golpe >= 0; } }

    /// Llamar cada fotograma con la velocidad del personaje (m/s).
    public void Actualizar(float velocidad, float dt)
    {
        if (!Valido) return;
        clips[CORRER].SetSpeed(Mathf.Clamp(velocidad / 4.5f, 0.6f, 1.6f));
        if (hay[CAMINAR]) clips[CAMINAR].SetSpeed(Mathf.Clamp(velocidad / 1.4f, 0.5f, 1.8f));

        // Bucles: el tiempo se da la vuelta a mano para que se repitan aunque el clip no esté en "Loop"
        bucles[0] = ESPERA; bucles[1] = CORRER; bucles[2] = CAMINAR; bucles[3] = baseFija;
        foreach (int i in bucles)
        {
            if (i < 0 || !hay[i]) continue;
            double t = clips[i].GetTime();
            if (t >= duracion[i]) clips[i].SetTime(t % duracion[i]);
        }

        System.Array.Clear(objetivo, 0, objetivo.Length);
        if (golpe >= 0)
        {
            tGolpe += dt * velocidadGolpe;
            clips[golpe].SetTime(tGolpe);
            clips[golpe].SetSpeed(0);          // el tiempo del golpe lo llevamos nosotros
            if (tGolpe >= duracion[golpe] * 0.97f) golpe = -1;
        }
        if (golpe >= 0) objetivo[golpe] = 1f;
        else if (baseFija >= 0) objetivo[baseFija] = 1f;
        else
        {
            float correr = Mathf.InverseLerp(2.4f, 4.0f, velocidad);
            float caminar = hay[CAMINAR] ? Mathf.InverseLerp(0.15f, 1.0f, velocidad) * (1f - correr) : 0f;
            if (!hay[CAMINAR]) correr = Mathf.InverseLerp(0.6f, 2.8f, velocidad);
            objetivo[CORRER] = correr;
            if (hay[CAMINAR]) objetivo[CAMINAR] = caminar;
            objetivo[ESPERA] = Mathf.Max(0f, 1f - correr - caminar);
        }

        float k = 1f - Mathf.Exp(-14f * dt);   // transición suave (unas 0.1 s)
        float suma = 0f;
        for (int i = 0; i < peso.Length; i++) { peso[i] = Mathf.Lerp(peso[i], objetivo[i], k); suma += peso[i]; }
        for (int i = 0; i < peso.Length; i++) peso[i] /= Mathf.Max(1e-4f, suma);
        AplicarPesos();
    }

    void AplicarPesos()
    {
        for (int i = 0; i < peso.Length; i++) if (hay[i]) mezclador.SetInputWeight(i, peso[i]);
    }

    public void Destruir()
    {
        if (Valido && grafo.IsValid()) grafo.Destroy();
        Valido = false;
    }
}
