using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Teclado y ratón tanto con el Input System nuevo (el que traen los proyectos de
/// Unity 6 por defecto) como con el Input Manager clásico. Así el proyecto funciona
/// sin tocar la configuración de "Active Input Handling".
/// </summary>
public static class Entrada
{
    public enum Tecla
    {
        Espacio, Izquierda, Derecha, Arriba, Abajo, W, A, S, D,
        C, E, G, H, I, J, K, L, M, N, P, R, T, Escape, Shift, Enter, Uno, Dos, Tres, Cuatro, Cinco, Seis
    }

    /// true solo en el fotograma en que se pulsa.
    public static bool Pulsada(Tecla t) { return Estado(t, true); }

    /// true mientras se mantiene pulsada.
    public static bool Mantenida(Tecla t) { return Estado(t, false); }

    /// Dirección de movimiento (WASD o flechas): x = derecha, y = hacia delante (hacia la red).
    public static Vector2 Direccion()
    {
        float x = 0f, y = 0f;
        if (Mantenida(Tecla.A) || Mantenida(Tecla.Izquierda)) x -= 1f;
        if (Mantenida(Tecla.D) || Mantenida(Tecla.Derecha)) x += 1f;
        if (Mantenida(Tecla.W) || Mantenida(Tecla.Arriba)) y += 1f;
        if (Mantenida(Tecla.S) || Mantenida(Tecla.Abajo)) y -= 1f;
        return new Vector2(x, y);
    }

    static bool Estado(Tecla t, bool soloAlPulsar)
    {
#if ENABLE_INPUT_SYSTEM
        var k = Keyboard.current;
        if (k == null) return false;
        UnityEngine.InputSystem.Controls.KeyControl c;
        switch (t)
        {
            case Tecla.Espacio: c = k.spaceKey; break;
            case Tecla.Izquierda: c = k.leftArrowKey; break;
            case Tecla.Derecha: c = k.rightArrowKey; break;
            case Tecla.Arriba: c = k.upArrowKey; break;
            case Tecla.Abajo: c = k.downArrowKey; break;
            case Tecla.W: c = k.wKey; break;
            case Tecla.A: c = k.aKey; break;
            case Tecla.S: c = k.sKey; break;
            case Tecla.D: c = k.dKey; break;
            case Tecla.C: c = k.cKey; break;
            case Tecla.E: c = k.eKey; break;
            case Tecla.Shift: c = k.leftShiftKey; break;
            case Tecla.G: c = k.gKey; break;
            case Tecla.H: c = k.hKey; break;
            case Tecla.I: c = k.iKey; break;
            case Tecla.J: c = k.jKey; break;
            case Tecla.K: c = k.kKey; break;
            case Tecla.L: c = k.lKey; break;
            case Tecla.M: c = k.mKey; break;
            case Tecla.N: c = k.nKey; break;
            case Tecla.P: c = k.pKey; break;
            case Tecla.R: c = k.rKey; break;
            case Tecla.T: c = k.tKey; break;
            case Tecla.Escape: c = k.escapeKey; break;
            case Tecla.Enter: c = k.enterKey; break;
            case Tecla.Uno: c = k.digit1Key; break;
            case Tecla.Dos: c = k.digit2Key; break;
            case Tecla.Tres: c = k.digit3Key; break;
            case Tecla.Cuatro: c = k.digit4Key; break;
            case Tecla.Cinco: c = k.digit5Key; break;
            default: c = k.digit6Key; break;
        }
        return soloAlPulsar ? c.wasPressedThisFrame : c.isPressed;
#else
        KeyCode c;
        switch (t)
        {
            case Tecla.Espacio: c = KeyCode.Space; break;
            case Tecla.Izquierda: c = KeyCode.LeftArrow; break;
            case Tecla.Derecha: c = KeyCode.RightArrow; break;
            case Tecla.Arriba: c = KeyCode.UpArrow; break;
            case Tecla.Abajo: c = KeyCode.DownArrow; break;
            case Tecla.W: c = KeyCode.W; break;
            case Tecla.A: c = KeyCode.A; break;
            case Tecla.S: c = KeyCode.S; break;
            case Tecla.D: c = KeyCode.D; break;
            case Tecla.C: c = KeyCode.C; break;
            case Tecla.E: c = KeyCode.E; break;
            case Tecla.Shift: c = KeyCode.LeftShift; break;
            case Tecla.G: c = KeyCode.G; break;
            case Tecla.H: c = KeyCode.H; break;
            case Tecla.I: c = KeyCode.I; break;
            case Tecla.J: c = KeyCode.J; break;
            case Tecla.K: c = KeyCode.K; break;
            case Tecla.L: c = KeyCode.L; break;
            case Tecla.M: c = KeyCode.M; break;
            case Tecla.N: c = KeyCode.N; break;
            case Tecla.P: c = KeyCode.P; break;
            case Tecla.R: c = KeyCode.R; break;
            case Tecla.T: c = KeyCode.T; break;
            case Tecla.Escape: c = KeyCode.Escape; break;
            case Tecla.Enter: c = KeyCode.Return; break;
            case Tecla.Uno: c = KeyCode.Alpha1; break;
            case Tecla.Dos: c = KeyCode.Alpha2; break;
            case Tecla.Tres: c = KeyCode.Alpha3; break;
            case Tecla.Cuatro: c = KeyCode.Alpha4; break;
            case Tecla.Cinco: c = KeyCode.Alpha5; break;
            default: c = KeyCode.Alpha6; break;
        }
        return soloAlPulsar ? Input.GetKeyDown(c) : Input.GetKey(c);
#endif
    }

    /// Botón derecho del ratón mantenido (para girar la cámara libre).
    public static bool BotonDerecho()
    {
#if ENABLE_INPUT_SYSTEM
        return Mouse.current != null && Mouse.current.rightButton.isPressed;
#else
        return Input.GetMouseButton(1);
#endif
    }

    /// Movimiento del ratón en este fotograma (aprox. en las mismas unidades en los dos sistemas).
    public static Vector2 MovimientoRaton()
    {
#if ENABLE_INPUT_SYSTEM
        return Mouse.current != null ? Mouse.current.delta.ReadValue() * 0.1f : Vector2.zero;
#else
        return new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y"));
#endif
    }

    /// Rueda del ratón: positivo hacia delante (acercar).
    public static float Rueda()
    {
#if ENABLE_INPUT_SYSTEM
        return Mouse.current != null ? Mouse.current.scroll.ReadValue().y / 120f : 0f;
#else
        return Input.mouseScrollDelta.y;
#endif
    }
}
