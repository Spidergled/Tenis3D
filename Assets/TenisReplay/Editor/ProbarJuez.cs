using System.Reflection;
using UnityEditor;
using UnityEngine;

/// Herramienta del editor para enseñar en la demo la revisión de la marca en tierra batida sin
/// esperar a que salga una bola dudosa: en Play, con un partido en marcha, menú
/// Tenis → Probar: el juez revisa una marca (o F8). El juez baja de la silla y va a una marca
/// cerca de la línea de fondo del rival.
static class ProbarJuez
{
    [MenuItem("Tenis/Probar: el juez revisa una marca _F8")]
    static void Probar()
    {
        if (!Application.isPlaying) { Debug.Log("[Tenis] Dale a Play y empieza un partido primero."); return; }
        var partida = Object.FindFirstObjectByType<Partida>();
        if (partida == null) { Debug.Log("[Tenis] No hay ningún partido en marcha."); return; }
        var silla = typeof(Partida).GetField("sillaJuez", BindingFlags.NonPublic | BindingFlags.Instance);
        if (silla == null || silla.GetValue(partida) == null) { Debug.Log("[Tenis] Esta pista no tiene silla de juez."); return; }
        var metodo = typeof(Partida).GetMethod("EmpezarInspeccion", BindingFlags.NonPublic | BindingFlags.Instance);
        float x = Random.Range(-3.5f, 3.5f);
        metodo.Invoke(partida, new object[] { new Vector3(x, 0f, PistaTenis.LARGO / 2f + 0.08f) });
    }
}
