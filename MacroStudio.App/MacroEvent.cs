namespace MacroStudio.App;

public enum MacroEventType { MouseMove, MouseDown, MouseUp, MouseWheel, KeyDown, KeyUp }

public sealed class MacroEvent
{
    public MacroEventType Type { get; set; }
    public long AtMs { get; set; }
    public int X { get; set; }
    public int Y { get; set; }
    public int Data { get; set; } // mouse button, wheel delta, or virtual-key code
}

public sealed class MacroDocument
{
    public int Version { get; set; } = 1;
    public List<MacroEvent> Events { get; set; } = new();
}
