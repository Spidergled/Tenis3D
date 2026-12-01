using NUnit.Framework;
using UnityEngine;

/// <summary>
/// Pruebas automáticas de la lógica del juego (sin escena): marcador, líneas, ojo de halcón,
/// puntería y física de cada superficie.
/// Se ejecutan en Unity con Window > General > Test Runner > EditMode > Run All.
/// </summary>
public class PruebasTenis
{
    static readonly float XMAX = PistaTenis.ANCHO / 2f - PistaTenis.PASILLO;     // línea lateral individual
    static readonly float FONDO = PistaTenis.LARGO / 2f;

    [TearDown]
    public void DejarComoEstaba() { FisicaTenis.Configurar(Superficie.Dura); }

    // ------------------------------------------------------------------
    // Marcador
    // ------------------------------------------------------------------
    [Test]
    public void Marcador_CuatroPuntosSeguidosSonJuego()
    {
        var m = new Marcador { juegosParaGanar = 2 };
        Assert.IsFalse(m.Punto(Partida.TU));
        Assert.IsFalse(m.Punto(Partida.TU));
        Assert.IsFalse(m.Punto(Partida.TU));
        Assert.IsTrue(m.Punto(Partida.TU), "el cuarto punto cierra el juego");
        Assert.AreEqual(1, m.juegos[Partida.TU]);
        Assert.AreEqual("0 - 0", m.TextoJuego("Rival"));
    }

    [Test]
    public void Marcador_IgualesYVentaja()
    {
        var m = new Marcador();
        for (int i = 0; i < 3; i++) { m.Punto(Partida.TU); m.Punto(Partida.RIVAL); }
        Assert.AreEqual("Iguales", m.TextoJuego("Rival"));
        m.Punto(Partida.TU);
        Assert.AreEqual("Ventaja para ti", m.TextoJuego("Rival"));
        m.Punto(Partida.RIVAL);
        Assert.AreEqual("Iguales", m.TextoJuego("Rival"));
        Assert.AreEqual(0, m.juegos[Partida.TU] + m.juegos[Partida.RIVAL], "con ventaja no se gana el juego");
    }

    [Test]
    public void Marcador_CambiaElSaqueYTerminaLaPartida()
    {
        var m = new Marcador { juegosParaGanar = 1, sacador = Partida.TU };
        for (int i = 0; i < 4; i++) m.Punto(Partida.RIVAL);
        Assert.AreEqual(Partida.RIVAL, m.ganador);
        Assert.AreEqual(Partida.RIVAL, m.sacador, "el saque cambia al acabar el juego");
        Assert.IsFalse(m.Punto(Partida.TU), "terminada la partida no se suman puntos");
    }

    // ------------------------------------------------------------------
    // Líneas: tocar la línea es buena
    // ------------------------------------------------------------------
    [Test]
    public void Lineas_FondoYLateral()
    {
        Assert.IsTrue(FisicaTenis.Dentro(new Vector3(0f, 0f, 8f), 1, false, 1f));
        Assert.IsTrue(FisicaTenis.Dentro(new Vector3(0f, 0f, FONDO + 0.09f), 1, false, 1f), "pisa la línea de fondo");
        Assert.IsFalse(FisicaTenis.Dentro(new Vector3(0f, 0f, FONDO + 0.11f), 1, false, 1f), "se pasa por 1 cm");
        Assert.IsTrue(FisicaTenis.Dentro(new Vector3(XMAX + 0.09f, 0f, 5f), 1, false, 1f), "pisa la lateral");
        Assert.IsFalse(FisicaTenis.Dentro(new Vector3(-(XMAX + 0.11f), 0f, 5f), 1, false, 1f));
        Assert.IsFalse(FisicaTenis.Dentro(new Vector3(0f, 0f, -3f), 1, false, 1f), "en tu propio campo no vale");
    }

    [Test]
    public void Lineas_SaqueEnDiagonal()
    {
        float xSacador = 1.2f;                                  // sacas desde la derecha (+X)...
        Assert.IsTrue(FisicaTenis.Dentro(new Vector3(-2f, 0f, 4f), 1, true, xSacador), "...al cuadro cruzado");
        Assert.IsFalse(FisicaTenis.Dentro(new Vector3(2f, 0f, 4f), 1, true, xSacador), "al cuadro de tu lado es falta");
        Assert.IsFalse(FisicaTenis.Dentro(new Vector3(-2f, 0f, PistaTenis.DIST_SAQUE + 0.2f), 1, true, xSacador), "pasada de la línea de saque");
    }

    // ------------------------------------------------------------------
    // Ojo de halcón: debe dar SIEMPRE el mismo veredicto que las reglas
    // ------------------------------------------------------------------
    [Test]
    public void OjoDeHalcon_CoincideConLasReglas()
    {
        foreach (bool saque in new[] { false, true })
            for (float x = -5f; x <= 5f; x += 0.037f)
                for (float z = 0.2f; z <= FONDO + 1f; z += 0.041f)
                {
                    var b = new Vector3(x, 0f, z);
                    string linea;
                    bool dentro = FisicaTenis.Dentro(b, 1, saque, 1.2f);
                    float margen = OjoDeHalcon.Margen(b, 1, saque, 1.2f, out linea);
                    Assert.AreEqual(dentro, margen >= 0f, "bote " + b + (saque ? " (saque)" : ""));
                }
    }

    [Test]
    public void OjoDeHalcon_DistanciaYVeredicto()
    {
        string linea;
        float m = OjoDeHalcon.Margen(new Vector3(XMAX + FisicaTenis.TOL_LINEA + 0.03f, 0f, 5f), 1, false, 1f, out linea);
        Assert.AreEqual(-0.03f, m, 1e-4f, "fuera por 3 cm");
        Assert.AreEqual("lateral", linea);
        StringAssert.Contains("FUERA", OjoDeHalcon.Veredicto(m, linea));
        // "3,0 cm" en un Windows en español, "3.0 cm" en inglés: se usa el formato del sistema
        StringAssert.Contains(3f.ToString("0.0") + " cm", OjoDeHalcon.Veredicto(m, linea));
    }

    // ------------------------------------------------------------------
    // Puntería y física
    // ------------------------------------------------------------------
    static Vector3 Simular(Vector3 p, Vector3 v, out float alturaSegundoVuelo)
    {
        alturaSegundoVuelo = 0f;
        Vector3 bote = p;
        int botes = 0;
        for (int i = 0; i < 20000 && botes < 2; i++)
        {
            if (FisicaTenis.Paso(ref p, ref v, 0.001f))
            {
                botes++;
                if (botes == 1) bote = p;
            }
            if (botes == 1) alturaSegundoVuelo = Mathf.Max(alturaSegundoVuelo, p.y);
        }
        return bote;
    }

    [Test]
    public void Tiro_LlegaDondeSeApuntaYPasaLaRed()
    {
        var p0 = new Vector3(0f, 1f, -11f);
        var destino = new Vector3(2.5f, 0f, 9f);
        var v = FisicaTenis.Tiro(p0, destino, 21f);
        Assert.GreaterOrEqual(FisicaTenis.AlturaEnRed(p0, v), FisicaTenis.ALTURA_RED, "pasa por encima de la red");
        float h;
        Vector3 bote = Simular(p0, v, out h);
        Assert.Less(new Vector2(bote.x - destino.x, bote.z - destino.z).magnitude, 0.15f, "bota donde se apuntó");
    }

    [Test]
    public void Superficies_TierraBotaMasAltoYElCespedMasBajo()
    {
        var p0 = new Vector3(0f, 1f, -11f);
        var v = FisicaTenis.Tiro(p0, new Vector3(0f, 0f, 8f), 21f);
        float tierra, dura, cesped;
        FisicaTenis.Configurar(Superficie.Tierra); Simular(p0, v, out tierra);
        FisicaTenis.Configurar(Superficie.Dura); Simular(p0, v, out dura);
        FisicaTenis.Configurar(Superficie.Cesped); Simular(p0, v, out cesped);
        Assert.Greater(tierra, dura);
        Assert.Greater(dura, cesped);
    }

    [Test]
    public void Superficies_ElCespedEsLaMasRapidaYLaTierraLaMasLenta()
    {
        Assert.Greater(Superficies.Roce(Superficie.Cesped), Superficies.Roce(Superficie.Dura));
        Assert.Greater(Superficies.Roce(Superficie.Dura), Superficies.Roce(Superficie.Tierra));
        Assert.Greater(Superficies.Friccion(Superficie.Tierra), Superficies.Friccion(Superficie.Cesped));
    }
}
