namespace QuickInk.Core.Models;

/// <summary>
/// Available annotation tools on the drawing overlay.
/// </summary>
public enum ToolType
{
    Pen = 0,
    Highlighter = 1,
    Line = 2,
    Arrow = 3,
    Rectangle = 4,
    Ellipse = 5,
    Laser = 6,
    Text = 7,
    Eraser = 8
}

/// <summary>
/// Current state of the global overlay coordinator.
/// </summary>
public enum OverlayState
{
    Hidden = 0,
    Drawing = 1,
    ClickThrough = 2
}
