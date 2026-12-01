using UnityEngine;

/// <summary>
/// Ceremonia de campeón: al ganar a un profesional en el nivel difícil, el jugador levanta
/// un trofeo en el centro de la pista, cae confeti, suena la fanfarria, la grada aplaude
/// y la cámara gira a su alrededor. Se sale con E (o sola a los 15 segundos).
/// </summary>
public class Ceremonia : MonoBehaviour
{
    public Polideportivo.Pista pista;
    public Polideportivo polideportivo;
    public CamaraTenis camara;
    public System.Action AlTerminar;

    Jugador campeon;
    Transform trofeo, manoIzq, manoDer;
    GameObject confeti;
    float inicio, tOvacion;

    void Start()
    {
        inicio = Time.time;
        tOvacion = Time.time + 4f;
        Vector3 centro = pista.origen + new Vector3(0f, 0f, -3f);
        campeon = Jugador.Crear(pista.raiz, "Campeón", true, Color.white, false, false, Personajes.TU);   // mira hacia -Z: hacia la cámara de TV
        campeon.Mover(centro, 0f);
        campeon.Base("Trofeo");
        manoIzq = campeon.Hueso("LeftHand");
        manoDer = campeon.Hueso("RightHand");
        trofeo = CrearTrofeo(pista.raiz);
        confeti = CrearConfeti(pista.raiz, centro + new Vector3(0f, 9f, 0f));

        camara.modo = CamaraTenis.Modo.Libre;
        camara.centro = centro + new Vector3(0f, 1.3f, 0f);
        camara.giro = 0f;                                         // la cámara empieza delante del campeón
        camara.inclinacion = 14f;
        camara.distancia = 6.5f;

        polideportivo.Aplaudir(pista, 1000f);
        Sonido.Fanfarria();
        Sonido.Celebracion(true);                 // ovación y aplauso continuo hasta que acabe
    }

    void Update()
    {
        campeon.Animar(Time.deltaTime);
        camara.giro += Time.deltaTime * 18f;                       // vuelta lenta alrededor del campeón
        if (Time.time > tOvacion) { Sonido.Ovacion(0.6f); tOvacion = Time.time + 4.5f + 2f * Random.value; }
        bool salir = (Time.time - inicio > 3f && Entrada.Pulsada(Entrada.Tecla.E)) || Time.time - inicio > 15f;
        if (salir && AlTerminar != null) AlTerminar();
    }

    void LateUpdate()
    {
        // El trofeo va entre las dos manos (después de que la animación mueva los huesos)
        if (manoIzq != null && manoDer != null)
            trofeo.position = (manoIzq.position + manoDer.position) / 2f + new Vector3(0f, 0.12f, 0f);
        else
            trofeo.position = campeon.transform.position + new Vector3(0f, 2.3f, 0f);
    }

    void OnDestroy()
    {
        if (campeon != null) Destroy(campeon.gameObject);
        if (trofeo != null) Destroy(trofeo.gameObject);
        if (confeti != null) Destroy(confeti);
        if (polideportivo != null && pista != null) polideportivo.Aplaudir(pista, 0f);
        Sonido.Celebracion(false);
    }

    /// Copa dorada hecha con primitivas: peana, pie, copa y asas.
    public static Transform CrearTrofeo(Transform padre)
    {
        var raiz = new GameObject("Trofeo").transform;
        raiz.SetParent(padre, false);
        var oro = PistaTenis.MaterialOpaco(new Color(1f, 0.78f, 0.25f), 0.85f);
        if (oro.HasProperty("_Metallic")) oro.SetFloat("_Metallic", 1f);
        var peana = PistaTenis.MaterialOpaco(new Color(0.12f, 0.1f, 0.08f), 0.5f);
        PistaTenis.Primitiva(PrimitiveType.Cube, raiz, "Peana", new Vector3(0f, -0.2f, 0f), new Vector3(0.16f, 0.07f, 0.16f), peana);
        PistaTenis.Primitiva(PrimitiveType.Cylinder, raiz, "Pie", new Vector3(0f, -0.11f, 0f), new Vector3(0.05f, 0.06f, 0.05f), oro);
        PistaTenis.Primitiva(PrimitiveType.Sphere, raiz, "Copa", new Vector3(0f, 0.05f, 0f), new Vector3(0.24f, 0.22f, 0.24f), oro);
        PistaTenis.Primitiva(PrimitiveType.Cylinder, raiz, "Borde", new Vector3(0f, 0.14f, 0f), new Vector3(0.25f, 0.015f, 0.25f), oro);
        foreach (int lado in new[] { -1, 1 })
        {
            var asa = PistaTenis.Primitiva(PrimitiveType.Cylinder, raiz, "Asa", new Vector3(lado * 0.15f, 0.06f, 0f),
                                           new Vector3(0.025f, 0.07f, 0.025f), oro);
            asa.transform.localRotation = Quaternion.Euler(0f, 0f, lado * 35f);
        }
        return raiz;
    }

    /// Confeti de colores cayendo (sistema de partículas creado por código).
    static GameObject CrearConfeti(Transform padre, Vector3 pos)
    {
        var go = new GameObject("Confeti");
        go.transform.SetParent(padre, false);
        go.transform.position = pos;
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.startLifetime = 6f;
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 2f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.14f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.gravityModifier = 0.12f;
        main.maxParticles = 3000;
        var colores = new Gradient();
        colores.SetKeys(
            new[] { new GradientColorKey(new Color(1f, 0.2f, 0.3f), 0f), new GradientColorKey(new Color(1f, 0.85f, 0.1f), 0.33f),
                    new GradientColorKey(new Color(0.2f, 0.6f, 1f), 0.66f), new GradientColorKey(new Color(0.3f, 0.95f, 0.4f), 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
        main.startColor = new ParticleSystem.MinMaxGradient(colores) { mode = ParticleSystemGradientMode.RandomColor };
        var emision = ps.emission;
        emision.rateOverTime = 220f;
        var forma = ps.shape;
        forma.shapeType = ParticleSystemShapeType.Box;
        forma.scale = new Vector3(10f, 0.2f, 10f);
        var giro = ps.rotationOverLifetime;
        giro.enabled = true;
        giro.z = new ParticleSystem.MinMaxCurve(-4f, 4f);
        go.GetComponent<ParticleSystemRenderer>().sharedMaterial = PistaTenis.MaterialTransparente(Color.white);
        ps.Play();
        return go;
    }
}
