using UnityEngine;

/// <summary>
/// Progreso del torneo, guardado aunque se cierre el juego (PlayerPrefs).
/// Para cada pista: 0 = sin ganar, 1 = ganado en nivel normal, 2 = campeón (ganado en difícil).
/// </summary>
public static class Progreso
{
    const string CLAVE = "TenisPolideportivo_Pista";

    public static int Nivel(int pista) { return PlayerPrefs.GetInt(CLAVE + pista, 0); }

    public static void Ganar(int pista)
    {
        PlayerPrefs.SetInt(CLAVE + pista, Mathf.Min(2, Nivel(pista) + 1));
        PlayerPrefs.Save();
    }

    /// La gran final del estadio central se abre al ser campeón (normal y difícil) de las tres pistas.
    public static bool FinalDesbloqueada
    {
        get { for (int i = 0; i < 3; i++) if (Nivel(i) < 2) return false; return true; }
    }

    /// Veces que has ganado la final a Federer (0 = aún invicto).
    public static int FinalesGanadas { get { return PlayerPrefs.GetInt(CLAVE + "Final", 0); } }

    public static void GanarFinal()
    {
        PlayerPrefs.SetInt(CLAVE + "Final", FinalesGanadas + 1);
        PlayerPrefs.Save();
    }

    public static void Reiniciar()
    {
        PlayerPrefs.DeleteKey(CLAVE + "Final");
        for (int i = 0; i < 3; i++) PlayerPrefs.DeleteKey(CLAVE + i);
        PlayerPrefs.Save();
    }

    /// Dificultad del próximo partido en esa pista: normal hasta ganarle una vez, luego difícil.
    public static int Dificultad(int pista) { return Nivel(pista) == 0 ? 1 : 2; }

    public static string TextoNivel(int pista)
    {
        switch (Nivel(pista))
        {
            case 0: return "Nivel 1 (normal)";
            case 1: return "Nivel 2 (difícil)";
            default: return "¡Campeón! (revancha en difícil)";
        }
    }
}
