/// <summary>
/// Marcador de tenis: 0, 15, 30, 40, iguales, ventaja y juego.
/// Gana la partida el primero que llega a 'juegosParaGanar' juegos.
/// Índices de jugador: 0 = rival (fondo), 1 = tú (cerca).
/// </summary>
public class Marcador
{
    public int[] puntos = new int[2];
    public int[] juegos = new int[2];
    public int[] puntosGanados = new int[2];
    public int juegosParaGanar = 3;
    public int sacador = 1;
    public int ganador = -1;

    static readonly string[] Tanteo = { "0", "15", "30", "40" };

    /// Suma un punto al jugador j. Devuelve true si con él se cierra un juego.
    public bool Punto(int j)
    {
        if (ganador >= 0) return false;
        int o = 1 - j;
        puntosGanados[j]++;
        puntos[j]++;
        if (puntos[j] >= 4 && puntos[j] - puntos[o] >= 2)
        {
            juegos[j]++;
            puntos[0] = puntos[1] = 0;
            sacador = 1 - sacador;                 // cambia el saque en cada juego
            if (juegos[j] >= juegosParaGanar) ganador = j;
            return true;
        }
        return false;
    }

    /// Puntos jugados en el juego actual: par = se saca desde la derecha (iguales).
    public int PuntosDelJuego { get { return puntos[0] + puntos[1]; } }

    /// Tanteo del juego actual escrito como en la tele, desde el punto de vista de "tú".
    public string TextoJuego(string nombreRival, string nombreTu = null)
    {
        int tu = puntos[1], rival = puntos[0];
        if (tu >= 3 && rival >= 3)
        {
            if (tu == rival) return "Iguales";
            if (tu > rival) return nombreTu == null ? "Ventaja para ti" : "Ventaja " + nombreTu;
            return "Ventaja " + nombreRival;
        }
        return Tanteo[tu] + " - " + Tanteo[rival];
    }
}
