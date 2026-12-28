using Avalonia.Input;

namespace Diktat;

/// <summary>Umrechnung Avalonia-Taste ↔ Windows-Tastencode und lesbare Namen.</summary>
public static class Keys
{
    public const int Alt = 1, Ctrl = 2, Shift = 4, Win = 8;

    public static readonly (string Name, int Mods, int Vk)[] Presets =
    {
        ("Pause-Taste", 0, 0x13),
        ("Rollen-Taste", 0, 0x91),
        ("F9", 0, 0x78),
        ("F13 (z. B. Fußschalter/Sondertaste)", 0, 0x7C),
        ("Strg + Alt + Leertaste", Ctrl | Alt, 0x20),
        ("Strg + Umschalt + D", Ctrl | Shift, 0x44),
        ("Ziffernblock *", 0, 0x6A),
    };

    public static int? ToVk(Key k)
    {
        if (k >= Key.A && k <= Key.Z) return 0x41 + (k - Key.A);
        if (k >= Key.D0 && k <= Key.D9) return 0x30 + (k - Key.D0);
        if (k >= Key.F1 && k <= Key.F24) return 0x70 + (k - Key.F1);
        if (k >= Key.NumPad0 && k <= Key.NumPad9) return 0x60 + (k - Key.NumPad0);
        return k switch
        {
            Key.Pause => 0x13, Key.Scroll => 0x91, Key.Space => 0x20, Key.Insert => 0x2D, Key.Delete => 0x2E,
            Key.Home => 0x24, Key.End => 0x23, Key.PageUp => 0x21, Key.PageDown => 0x22,
            Key.Multiply => 0x6A, Key.Add => 0x6B, Key.Subtract => 0x6D, Key.Divide => 0x6F, Key.Decimal => 0x6E,
            Key.Apps => 0x5D, Key.CapsLock => 0x14, Key.Up => 0x26, Key.Down => 0x28, Key.Left => 0x25, Key.Right => 0x27,
            Key.MediaPlayPause => 0xB3, Key.LaunchApplication1 => 0xB6, Key.LaunchApplication2 => 0xB7,
            _ => null,
        };
    }

    public static int ToMods(KeyModifiers m) =>
        (m.HasFlag(KeyModifiers.Alt) ? Alt : 0) | (m.HasFlag(KeyModifiers.Control) ? Ctrl : 0) |
        (m.HasFlag(KeyModifiers.Shift) ? Shift : 0) | (m.HasFlag(KeyModifiers.Meta) ? Win : 0);

    public static string Name(int mods, int vk)
    {
        var parts = new List<string>();
        if ((mods & Ctrl) != 0) parts.Add("Strg");
        if ((mods & Alt) != 0) parts.Add("Alt");
        if ((mods & Shift) != 0) parts.Add("Umschalt");
        if ((mods & Win) != 0) parts.Add("Win");
        parts.Add(VkName(vk));
        return string.Join(" + ", parts);
    }

    static string VkName(int vk) => vk switch
    {
        >= 0x41 and <= 0x5A => ((char)vk).ToString(),
        >= 0x30 and <= 0x39 => ((char)vk).ToString(),
        >= 0x70 and <= 0x87 => "F" + (vk - 0x6F),
        >= 0x60 and <= 0x69 => "Ziffernblock " + (vk - 0x60),
        0x13 => "Pause", 0x91 => "Rollen", 0x20 => "Leertaste", 0x2D => "Einfg", 0x2E => "Entf",
        0x24 => "Pos1", 0x23 => "Ende", 0x21 => "Bild auf", 0x22 => "Bild ab",
        0x6A => "Ziffernblock *", 0x6B => "Ziffernblock +", 0x6D => "Ziffernblock -", 0x6F => "Ziffernblock /", 0x6E => "Ziffernblock ,",
        0x5D => "Menü", 0x14 => "Feststell", 0x26 => "Pfeil hoch", 0x28 => "Pfeil runter", 0x25 => "Pfeil links", 0x27 => "Pfeil rechts",
        0xB3 => "Play/Pause", 0xB6 => "Sondertaste 1", 0xB7 => "Sondertaste 2",
        _ => $"Taste 0x{vk:X2}",
    };
}
