using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Lo que se VE cuando la pelota bota, distinto en cada superficie:
///  - Tierra batida: nube de polvo naranja y una marca que se queda en el suelo
///    (en tierra de verdad los jueces miran esa marca para cantar las bolas dudosas).
///  - Césped: saltan unas briznas de hierba.
///  - Pista dura: un pequeño soplo de polvo gris.
///
/// Usa un único ParticleSystem al que se le "emiten" partículas en cada bote
/// (no se crea ni se destruye nada en cada bote).
/// </summary>
public class Efectos
{
    const int MAX_MARCAS = 14;

    readonly Superficie superficie;
    readonly Transform raiz;
    readonly ParticleSystem particulas;
    readonly Material matMarca;
    readonly Queue<GameObject> marcas = new Queue<GameObject>();

    public Efectos(Transform raiz, Superficie superficie)
    {
        this.raiz = raiz;
        this.superficie = superficie;

        var go = new GameObject("Efectos de bote");
        go.transform.SetParent(raiz, false);
        go.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);       // la semiesfera mira hacia arriba
        particulas = go.AddComponent<ParticleSystem>();
        particulas.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = particulas.main;
        main.playOnAwake = false;
        main.loop = false;
        main.duration = 1f;
        main.maxParticles = 400;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 1.1f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.3f, 1.3f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.16f);
        main.gravityModifier = superficie == Superficie.Cesped ? 0.9f : 0.2f;

        var emision = particulas.emission;
        emision.rateOverTime = 0f;
        var forma = particulas.shape;
        forma.shapeType = ParticleSystemShapeType.Hemisphere;
        forma.radius = 0.06f;

        // se desvanecen al final de su vida
        var color = particulas.colorOverLifetime;
        color.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.7f, 0.4f), new GradientAlphaKey(0f, 1f) });
        color.color = g;
        var tam = particulas.sizeOverLifetime;
        tam.enabled = superficie != Superficie.Cesped;              // el polvo se expande; la hierba no
        tam.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 1.8f));

        var mat = PistaTenis.MaterialTransparente(Color.white);
        mat.mainTexture = Pelota.TexturaDisco();
        go.GetComponent<ParticleSystemRenderer>().sharedMaterial = mat;

        Color pista, exterior;
        Superficies.Colores(superficie, out pista, out exterior);
        matMarca = PistaTenis.MaterialTransparente(new Color(pista.r * 0.72f, pista.g * 0.62f, pista.b * 0.55f, 0.8f));
        matMarca.mainTexture = mat.mainTexture;
    }

    /// La pelota acaba de botar en 'posicion' (mundo) yendo a 'velocidad'.
    public void Bote(Vector3 posicion, Vector3 velocidad)
    {
        Color color; int cuantas; float tam;
        switch (superficie)
        {
            case Superficie.Tierra: color = new Color(0.8f, 0.48f, 0.3f, 0.75f); cuantas = 28; tam = 1f; break;
            case Superficie.Cesped: color = new Color(0.22f, 0.45f, 0.16f, 1f); cuantas = 9; tam = 0.35f; break;
            default: color = new Color(0.75f, 0.75f, 0.78f, 0.3f); cuantas = 6; tam = 0.8f; break;
        }
        var p = new ParticleSystem.EmitParams
        {
            position = new Vector3(posicion.x, 0.03f, posicion.z),
            applyShapeToPosition = true,
            startColor = color,
            startSize = 0.11f * tam,
        };
        // en vez de un tamaño fijo, que varíe un poco entre partículas
        for (int i = 0; i < cuantas; i++)
        {
            p.startSize = Random.Range(0.06f, 0.16f) * tam;
            p.velocity = new Vector3(Random.Range(-0.5f, 0.5f), Random.Range(0.3f, 1.2f), Random.Range(-0.5f, 0.5f))
                         + new Vector3(velocidad.x, 0f, velocidad.z) * 0.04f;   // el polvo sale hacia donde va la bola
            particulas.Emit(p, 1);
        }

        if (superficie == Superficie.Tierra) MarcaEnTierra(posicion, velocidad);
    }

    /// Marca alargada en la dirección del bote, como las de verdad en tierra batida.
    void MarcaEnTierra(Vector3 posicion, Vector3 velocidad)
    {
        var m = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Object.Destroy(m.GetComponent<Collider>());
        m.name = "Marca en tierra";
        m.transform.SetParent(raiz, true);
        m.transform.position = new Vector3(posicion.x, 0.021f, posicion.z);
        float rumbo = Mathf.Atan2(velocidad.x, velocidad.z) * Mathf.Rad2Deg;
        m.transform.rotation = Quaternion.Euler(90f, rumbo, 0f);
        m.transform.localScale = new Vector3(0.085f, 0.2f, 1f);
        var r = m.GetComponent<Renderer>();
        r.sharedMaterial = matMarca;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        marcas.Enqueue(m);
        if (marcas.Count > MAX_MARCAS) Object.Destroy(marcas.Dequeue());
    }

    public void Destruir()
    {
        while (marcas.Count > 0) Object.Destroy(marcas.Dequeue());
        if (particulas != null) Object.Destroy(particulas.gameObject);
    }
}
