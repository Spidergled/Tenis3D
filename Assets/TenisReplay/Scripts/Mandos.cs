using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;
#endif

/// <summary>
/// Mandos para jugar (DualSense de PS5, DualShock 4, Xbox... cualquier "Gamepad" que
/// reconozca el Input System) y el teclado como alternativa.
///
///  - El primer mando conectado es el jugador 1 y el segundo, el jugador 2.
///  - Sin mandos (o con uno solo) se puede jugar con el teclado:
///      jugador 1 → WASD para moverse y Espacio para golpear
///      jugador 2 → flechas para moverse y Enter para golpear
///  - En los mandos: stick izquierdo o cruceta para moverse, ✕ para golpear (y sacar),
///    OPTIONS para pausar.
///  - Tipos de golpe (se cargan manteniendo el botón; ver Partida):
///      teclado (jugador 1): Espacio plano · J liftado · K cortado · L dejada · I globo
///      mando: ✕ plano · ○ liftado · □ cortado · R1/L1 dejada · △ globo
///      jugador 2 con teclado: solo Enter (golpe plano) El mando vibra al golpear y en el DualSense/DualShock la barra
///    de luz se pone del color del jugador (azul el 1, rojo el 2).
///
/// 'jugador' es 0 para el jugador 1 (el de abajo) y 1 para el jugador 2 (el de arriba).
/// La dirección es la que ve cada uno en su mitad de pantalla: y = hacia la red.
/// </summary>
public static class Mandos
{
    static readonly float[] finVibracion = new float[2];

    /// Cuántos mandos hay conectados ahora mismo.
    public static int Conectados
    {
        get
        {
#if ENABLE_INPUT_SYSTEM
            return Gamepad.all.Count;
#else
            return 0;
#endif
        }
    }

    /// Nombre del mando de un jugador (o "teclado").
    public static string Nombre(int jugador)
    {
#if ENABLE_INPUT_SYSTEM
        var g = Mando(jugador);
        if (g != null) return g is DualSenseGamepadHID ? "mando de PS5" : g is DualShockGamepad ? "mando de PS4" : g.displayName;
#endif
        return jugador == 0 ? "teclado (WASD + Espacio)" : "teclado (flechas + Enter)";
    }

    /// Dirección de movimiento. 'solo' = partida de un jugador: entonces el jugador 1
    /// también puede usar las flechas (como siempre).
    public static Vector2 Direccion(int jugador, bool solo = false)
    {
        Vector2 d = Vector2.zero;
        if (solo) d = Entrada.Direccion();
        else if (jugador == 0)
        {
            if (Entrada.Mantenida(Entrada.Tecla.A)) d.x -= 1f;
            if (Entrada.Mantenida(Entrada.Tecla.D)) d.x += 1f;
            if (Entrada.Mantenida(Entrada.Tecla.W)) d.y += 1f;
            if (Entrada.Mantenida(Entrada.Tecla.S)) d.y -= 1f;
        }
        else
        {
            if (Entrada.Mantenida(Entrada.Tecla.Izquierda)) d.x -= 1f;
            if (Entrada.Mantenida(Entrada.Tecla.Derecha)) d.x += 1f;
            if (Entrada.Mantenida(Entrada.Tecla.Arriba)) d.y += 1f;
            if (Entrada.Mantenida(Entrada.Tecla.Abajo)) d.y -= 1f;
        }
#if ENABLE_INPUT_SYSTEM
        var g = Mando(jugador);
        if (g != null)
        {
            Vector2 s = g.leftStick.ReadValue() + g.dpad.ReadValue();
            if (s.magnitude > 0.2f) d += s;                       // zona muerta del stick
        }
#endif
        return Vector2.ClampMagnitude(d, 1f);
    }

    /// Botón de golpear/sacar pulsado en este fotograma.
    public static bool Golpe(int jugador, bool solo = false)
    {
        bool tecla = jugador == 0 || solo ? Entrada.Pulsada(Entrada.Tecla.Espacio) : Entrada.Pulsada(Entrada.Tecla.Enter);
#if ENABLE_INPUT_SYSTEM
        var g = Mando(jugador);
        if (g != null && (g.buttonSouth.wasPressedThisFrame || g.rightShoulder.wasPressedThisFrame)) return true;
#endif
        return tecla;
    }

    /// ¿Ha empezado a pulsar algún botón de golpe en este fotograma? Devuelve cuál.
    public static bool EmpiezaGolpe(int jugador, bool solo, out TipoGolpe tipo)
    {
        foreach (TipoGolpe t in System.Enum.GetValues(typeof(TipoGolpe)))
            if (BotonGolpe(jugador, solo, t, true)) { tipo = t; return true; }
        tipo = TipoGolpe.Plano;
        return false;
    }

    /// ¿Sigue manteniendo el botón de ese tipo de golpe?
    public static bool MantieneGolpe(int jugador, bool solo, TipoGolpe t) { return BotonGolpe(jugador, solo, t, false); }

    static bool BotonGolpe(int jugador, bool solo, TipoGolpe t, bool alPulsar)
    {
        bool teclado1 = jugador == 0 || solo;
        Entrada.Tecla? tecla = null;
        switch (t)
        {
            case TipoGolpe.Plano: tecla = teclado1 ? Entrada.Tecla.Espacio : Entrada.Tecla.Enter; break;
            case TipoGolpe.Liftado: if (teclado1) tecla = Entrada.Tecla.J; break;
            case TipoGolpe.Cortado: if (teclado1) tecla = Entrada.Tecla.K; break;
            case TipoGolpe.Dejada: if (teclado1) tecla = Entrada.Tecla.L; break;
            case TipoGolpe.Globo: if (teclado1) tecla = Entrada.Tecla.I; break;
        }
        if (tecla.HasValue && (alPulsar ? Entrada.Pulsada(tecla.Value) : Entrada.Mantenida(tecla.Value))) return true;
#if ENABLE_INPUT_SYSTEM
        var g = Mando(jugador);
        if (g == null) return false;
        UnityEngine.InputSystem.Controls.ButtonControl b, b2 = null;
        switch (t)
        {
            case TipoGolpe.Liftado: b = g.buttonEast; break;
            case TipoGolpe.Cortado: b = g.buttonWest; break;
            case TipoGolpe.Dejada: b = g.rightShoulder; b2 = g.leftShoulder; break;
            case TipoGolpe.Globo: b = g.buttonNorth; break;
            default: b = g.buttonSouth; break;
        }
        if (alPulsar ? b.wasPressedThisFrame : b.isPressed) return true;
        if (b2 != null && (alPulsar ? b2.wasPressedThisFrame : b2.isPressed)) return true;
#endif
        return false;
    }

    // ------------------------------------------------------------------
    // Para pasear por el polideportivo con cualquier mando
    // ------------------------------------------------------------------
    /// ✕ (botón de abajo) pulsado en cualquier mando: interactuar, como la E.
    public static bool Aceptar()
    {
#if ENABLE_INPUT_SYSTEM
        foreach (var g in Gamepad.all) if (g.buttonSouth.wasPressedThisFrame) return true;
#endif
        return false;
    }

    /// ○ (botón de la derecha) en cualquier mando: cerrar/volver, como Esc.
    public static bool Volver()
    {
#if ENABLE_INPUT_SYSTEM
        foreach (var g in Gamepad.all) if (g.buttonEast.wasPressedThisFrame) return true;
#endif
        return false;
    }

    /// R2 o L3 mantenido en cualquier mando: correr, como Shift.
    public static bool Correr()
    {
#if ENABLE_INPUT_SYSTEM
        foreach (var g in Gamepad.all) if (g.rightTrigger.ReadValue() > 0.5f || g.leftStickButton.isPressed) return true;
#endif
        return false;
    }

    /// Stick derecho del primer mando (para girar la cámara).
    public static Vector2 StickDerecho()
    {
#if ENABLE_INPUT_SYSTEM
        var g = Mando(0);
        if (g != null) { Vector2 s = g.rightStick.ReadValue(); if (s.magnitude > 0.2f) return s; }
#endif
        return Vector2.zero;
    }

    /// OPTIONS (o Start) en cualquier mando.
    public static bool Pausa()
    {
#if ENABLE_INPUT_SYSTEM
        foreach (var g in Gamepad.all) if (g.startButton.wasPressedThisFrame) return true;
#endif
        return false;
    }

    /// Vibración corta (por ejemplo, al golpear la pelota).
    public static void Vibrar(int jugador, float fuerza, float segundos)
    {
#if ENABLE_INPUT_SYSTEM
        var g = Mando(jugador);
        if (g == null) return;
        g.SetMotorSpeeds(fuerza * 0.6f, fuerza);
        finVibracion[jugador] = Time.unscaledTime + segundos;
#endif
    }

    /// Hay que llamarlo cada fotograma: apaga la vibración cuando toca.
    public static void Actualizar()
    {
#if ENABLE_INPUT_SYSTEM
        for (int j = 0; j < 2; j++)
            if (finVibracion[j] > 0f && Time.unscaledTime > finVibracion[j])
            {
                finVibracion[j] = 0f;
                var g = Mando(j);
                if (g != null) g.SetMotorSpeeds(0f, 0f);
            }
#endif
    }

    /// Color de la barra de luz (solo DualSense y DualShock 4).
    public static void ColorLuz(int jugador, Color c)
    {
#if ENABLE_INPUT_SYSTEM
        var g = Mando(jugador) as DualShockGamepad;     // el DualSense también es un DualShockGamepad
        if (g != null) g.SetLightBarColor(c);
#endif
    }

    /// Deja los mandos como estaban (sin vibrar).
    public static void Parar()
    {
#if ENABLE_INPUT_SYSTEM
        foreach (var g in Gamepad.all) g.ResetHaptics();
        finVibracion[0] = finVibracion[1] = 0f;
#endif
    }

#if ENABLE_INPUT_SYSTEM
    static Gamepad Mando(int jugador)
    {
        var todos = Gamepad.all;
        return jugador >= 0 && jugador < todos.Count ? todos[jugador] : null;
    }
#endif
}
