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
    Eraser = 8,
    Polygon = 9,
    Axes = 10
}

/// <summary>
/// Background overlay mode for solving tasks (transparent grid, notebook paper, chalkboard).
/// </summary>
public enum BackgroundMode
{
    None = 0,
    Grid = 1,
    Notebook = 2,
    Board = 3
}

/// <summary>
/// Sheet coverage layout for Notebook and Board backgrounds.
/// </summary>
public enum SheetLayout
{
    Full = 0,
    RightHalf = 1,
    LeftHalf = 2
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
