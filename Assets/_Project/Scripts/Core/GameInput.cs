using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Toute la lecture des entrées au même endroit (clavier + manette).</summary>
public static class GameInput
{
    public static Vector2 Move()
    {
        Vector2 m = Vector2.zero;
        var k = Keyboard.current;
        if (k != null)
        {
            if (k.aKey.isPressed || k.leftArrowKey.isPressed) m.x -= 1;   // Q sur AZERTY
            if (k.dKey.isPressed || k.rightArrowKey.isPressed) m.x += 1;
            if (k.sKey.isPressed || k.downArrowKey.isPressed) m.y -= 1;
            if (k.wKey.isPressed || k.upArrowKey.isPressed) m.y += 1;     // Z sur AZERTY
        }
        var g = Gamepad.current;
        if (g != null) m += g.leftStick.ReadValue();
        return Vector2.ClampMagnitude(m, 1f);
    }

    static bool Key(System.Func<Keyboard, bool> f) { var k = Keyboard.current; return k != null && f(k); }
    static bool Pad(System.Func<Gamepad, bool> f) { var g = Gamepad.current; return g != null && f(g); }

    // Attaque / artes standard (+ direction)
    public static bool AttackPressed() => Key(k => k.jKey.wasPressedThisFrame) || (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) || Pad(g => g.buttonWest.wasPressedThisFrame);
    // Artes techniques (+ direction)
    public static bool TechPressed() => Key(k => k.kKey.wasPressedThisFrame) || (Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame) || Pad(g => g.buttonEast.wasPressedThisFrame);
    public static bool JumpPressed() => Key(k => k.spaceKey.wasPressedThisFrame) || Pad(g => g.buttonSouth.wasPressedThisFrame);
    public static bool GuardHeld() => Key(k => k.leftCtrlKey.isPressed) || Pad(g => g.leftTrigger.isPressed);
    public static bool FreeRunHeld() => Key(k => k.leftShiftKey.isPressed) || Pad(g => g.leftShoulder.isPressed);
    // Bascule entre le déplacement libre (toutes directions, défaut) et le déplacement linéaire classique (ligne vers la cible)
    public static bool BattleModePressed() => Key(k => k.fKey.wasPressedThisFrame) || Pad(g => g.leftStickButton.wasPressedThisFrame);
    public static bool SwitchTargetPressed() => Key(k => k.tabKey.wasPressedThisFrame) || Pad(g => g.rightShoulder.wasPressedThisFrame);
    public static bool OverlimitPressed() => Key(k => k.lKey.wasPressedThisFrame) || Pad(g => g.rightTrigger.wasPressedThisFrame);
    public static bool ItemPressed() => Key(k => k.hKey.wasPressedThisFrame) || Pad(g => g.buttonNorth.wasPressedThisFrame);
    // Confirmer : Entrée ou bouton Sud de la manette. Pas la touche J (c'est l'attaque : on fermait l'écran de résultats en martelant).
    // ----- menus (le temps est arrêté : on lit les touches par appui, jamais par état maintenu)
    public static bool PausePressed() => Key(k => k.escapeKey.wasPressedThisFrame) || Pad(g => g.startButton.wasPressedThisFrame);
    public static bool MenuBackPressed() => Key(k => k.escapeKey.wasPressedThisFrame || k.backspaceKey.wasPressedThisFrame) || Pad(g => g.buttonEast.wasPressedThisFrame);
    public static bool MenuUp() => Key(k => k.upArrowKey.wasPressedThisFrame || k.wKey.wasPressedThisFrame) || Pad(g => g.dpad.up.wasPressedThisFrame);       // W = Z sur AZERTY
    public static bool MenuDown() => Key(k => k.downArrowKey.wasPressedThisFrame || k.sKey.wasPressedThisFrame) || Pad(g => g.dpad.down.wasPressedThisFrame);
    public static bool MenuLeft() => Key(k => k.leftArrowKey.wasPressedThisFrame || k.aKey.wasPressedThisFrame) || Pad(g => g.dpad.left.wasPressedThisFrame);    // A = Q sur AZERTY
    public static bool MenuRight() => Key(k => k.rightArrowKey.wasPressedThisFrame || k.dKey.wasPressedThisFrame) || Pad(g => g.dpad.right.wasPressedThisFrame);
    public static bool MenuTabPrev() => Key(k => k.qKey.wasPressedThisFrame || k.pageUpKey.wasPressedThisFrame) || Pad(g => g.leftShoulder.wasPressedThisFrame);
    public static bool MenuTabNext() => Key(k => k.eKey.wasPressedThisFrame || k.pageDownKey.wasPressedThisFrame) || Pad(g => g.rightShoulder.wasPressedThisFrame);
    // Parler / interagir dans le Hub : Entrée, E ou bouton Sud
    public static bool InteractPressed() => Key(k => k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame || k.eKey.wasPressedThisFrame) || Pad(g => g.buttonSouth.wasPressedThisFrame);
    public static bool ConfirmPressed() => Key(k => k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame) || Pad(g => g.buttonSouth.wasPressedThisFrame);
}
