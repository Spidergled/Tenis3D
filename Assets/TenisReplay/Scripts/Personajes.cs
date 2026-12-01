using UnityEngine;

/// <summary>
/// Qué modelo 3D usa cada persona del juego. Todos están en carpetas "Resources" y llevan
/// sus propias 9 animaciones (Espera, Correr, Derecha, Reves, Saque, Caminar, Sentado,
/// Aplaudir, Trofeo), creadas con Herramientas/preparar_personaje.py a partir de Mixamo.
///
/// Si falta un modelo se usa el tenista de Hugo y, si tampoco está, un muñeco de primitivas:
/// así el juego funciona aunque no se hayan copiado los personajes.
/// </summary>
public static class Personajes
{
    public const string HUGO = "Tenista/Tenista_Animado";   // el tenista original de Hugo
    public const string TU = "Personajes/Shannon";           // el jugador
    public const string ENTRENADOR = "Personajes/Joe";

    /// Público de las gradas y paseantes: se reparten entre estos modelos.
    public static readonly string[] Gente =
    {
        "Personajes/Sophie", "Personajes/Megan", "Personajes/Joe",
        "Personajes/Remy", "Personajes/Bryce", HUGO,
    };

    public static string Aleatorio(System.Random rnd) { return Gente[rnd.Next(Gente.Length)]; }

    static readonly System.Collections.Generic.HashSet<string> avisados = new System.Collections.Generic.HashSet<string>();

    /// Carga el modelo (con caché de Unity). Devuelve la ruta realmente usada en 'usada'.
    public static GameObject Cargar(string ruta, out string usada)
    {
        foreach (var r in new[] { ruta, TU, HUGO })
        {
            if (string.IsNullOrEmpty(r)) continue;
            var go = Resources.Load<GameObject>(r);
            if (go != null) { usada = r; return go; }
            if (avisados.Add(r)) Debug.LogWarning("[Tenis] No encuentro Resources/" + r + ": uso otro modelo.");
        }
        usada = null;
        return null;
    }
}
