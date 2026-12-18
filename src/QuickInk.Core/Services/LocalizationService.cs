using System.Globalization;

namespace QuickInk.Core.Services;

/// <summary>
/// Provides localized UI strings for English ("en") and Russian ("ru").
/// </summary>
public static class LocalizationService
{
    public static readonly IReadOnlyDictionary<string, string> English = new Dictionary<string, string>
    {
        ["AppName"] = "QuickInk",
        ["TrayStartDrawing"] = "Draw on Screen",
        ["TraySettings"] = "Settings...",
        ["TrayResetToolbar"] = "Reset Toolbar Position",
        ["TrayExit"] = "Exit",
        ["TrayTooltip"] = "QuickInk — Press {0} to draw",
        ["HotkeyConflictTitle"] = "QuickInk — Hotkey Unavailable",
        ["HotkeyConflictBody"] = "Could not register hotkey {0}. Another app may be using it. Open Settings to choose another key.",

        ["ToolPen"] = "Pen (1)",
        ["ToolHighlighter"] = "Highlighter (2)",
        ["ToolLine"] = "Line (3)",
        ["ToolArrow"] = "Arrow (4)",
        ["ToolRectangle"] = "Rectangle (5)",
        ["ToolEllipse"] = "Ellipse (6)",
        ["ToolLaser"] = "Laser Pointer (7)",
        ["ToolText"] = "Text (8)",
        ["ToolEraser"] = "Eraser (E)",
        ["ActionUndo"] = "Undo (Ctrl+Z)",
        ["ActionRedo"] = "Redo (Ctrl+Y)",
        ["ActionClear"] = "Clear All (Delete)",
        ["ActionClickThrough"] = "Hide Toolbar & Keep Drawings (C)",
        ["ActionSnapshot"] = "Snapshot to Clipboard (S)",
        ["ActionSettings"] = "Settings",
        ["ActionExitDraw"] = "Done / Clear (Esc)",

        ["SettingsTitle"] = "QuickInk Settings",
        ["SettingsSubtitle"] = "Modern, instant screen annotation",
        ["SettingsHotkeyLabel"] = "Toggle Hotkey (Press to record)",
        ["SettingsHotkeyHint"] = "Click the box and press any key or shortcut (e.g. F9, Pause, Ctrl+Shift+D)",
        ["SettingsPressKey"] = "Press any key...",
        ["SettingsBehaviorHeader"] = "One-Key Behavior",
        ["SettingsClearOnSecondPress"] = "Clear drawings and hide immediately on second hotkey press",
        ["SettingsKeepOnSecondPress"] = "Hide overlay on second press, keep drawings for next time",
        ["SettingsHideToolbar"] = "Hide floating toolbar (pure hotkey drawing mode)",
        ["SettingsUsePressure"] = "Enable stylus pen pressure sensitivity",
        ["SettingsSaveSnapshots"] = "Also save snapshots to Pictures\\QuickInk",
        ["SettingsStartup"] = "Launch QuickInk automatically on Windows startup",
        ["SettingsThicknessLabel"] = "Default Pen Width",
        ["SettingsLanguageLabel"] = "Interface Language",
        ["LangAuto"] = "Auto (System)",
        ["LangEn"] = "English",
        ["LangRu"] = "Русский",
        ["SettingsSave"] = "Save",
        ["SettingsCancel"] = "Cancel",
        ["SnapshotSavedToast"] = "Snapshot copied to clipboard",
        ["ThicknessHud"] = "Width: {0} px",
        ["ClickThroughBanner"] = "Drawings pinned — press {0} to resume drawing",
        ["TextHint"] = "Type text, Enter to place, Esc to cancel"
    };

    public static readonly IReadOnlyDictionary<string, string> Russian = new Dictionary<string, string>
    {
        ["AppName"] = "QuickInk",
        ["TrayStartDrawing"] = "Рисовать на экране",
        ["TraySettings"] = "Настройки...",
        ["TrayResetToolbar"] = "Сбросить позицию панели",
        ["TrayExit"] = "Выход",
        ["TrayTooltip"] = "QuickInk — Нажмите {0} для рисования",
        ["HotkeyConflictTitle"] = "QuickInk — Клавиша занята",
        ["HotkeyConflictBody"] = "Не удалось назначить клавишу {0} (возможно, она занята другой программой). Выберите другую в настройках.",

        ["ToolPen"] = "Перо (1)",
        ["ToolHighlighter"] = "Маркер (2)",
        ["ToolLine"] = "Линия (3)",
        ["ToolArrow"] = "Стрелка (4)",
        ["ToolRectangle"] = "Прямоугольник (5)",
        ["ToolEllipse"] = "Эллипс (6)",
        ["ToolLaser"] = "Лазерная указка (7)",
        ["ToolText"] = "Текст (8)",
        ["ToolEraser"] = "Ластик (E)",
        ["ActionUndo"] = "Отменить (Ctrl+Z)",
        ["ActionRedo"] = "Повторить (Ctrl+Y)",
        ["ActionClear"] = "Очистить всё (Delete)",
        ["ActionClickThrough"] = "Скрыть панель и оставить рисунок (C)",
        ["ActionSnapshot"] = "Снимок в буфер (S)",
        ["ActionSettings"] = "Настройки",
        ["ActionExitDraw"] = "Готово / Скрыть (Esc)",

        ["SettingsTitle"] = "Настройки QuickInk",
        ["SettingsSubtitle"] = "Мгновенное рисование поверх экрана",
        ["SettingsHotkeyLabel"] = "Горячая клавиша (кликните и нажмите)",
        ["SettingsHotkeyHint"] = "Кликните по полю и нажмите любую клавишу или комбинацию (например, F9, Pause, Ctrl+Shift+D)",
        ["SettingsPressKey"] = "Нажмите клавишу...",
        ["SettingsBehaviorHeader"] = "Поведение одной клавиши",
        ["SettingsClearOnSecondPress"] = "Повторное нажатие сразу очищает всё и скрывает слой",
        ["SettingsKeepOnSecondPress"] = "Повторное нажатие скрывает слой, но сохраняет рисунки",
        ["SettingsHideToolbar"] = "Скрывать панель инструментов (только рисование по клавише)",
        ["SettingsUsePressure"] = "Учитывать силу нажатия стилуса",
        ["SettingsSaveSnapshots"] = "Сохранять снимки в папку Изображения\\QuickInk",
        ["SettingsStartup"] = "Запускать QuickInk вместе с Windows",
        ["SettingsThicknessLabel"] = "Толщина пера по умолчанию",
        ["SettingsLanguageLabel"] = "Язык интерфейса",
        ["LangAuto"] = "Авто (система)",
        ["LangEn"] = "English",
        ["LangRu"] = "Русский",
        ["SettingsSave"] = "Сохранить",
        ["SettingsCancel"] = "Отмена",
        ["SnapshotSavedToast"] = "Снимок скопирован в буфер обмена",
        ["ThicknessHud"] = "Толщина: {0} px",
        ["ClickThroughBanner"] = "Рисунок закреплён — нажмите {0}, чтобы дорисовать",
        ["TextHint"] = "Введите текст, Enter — готово, Esc — отмена"
    };

    public static string ResolveLanguage(string? configuredLanguage, string? systemTwoLetterIso = null)
    {
        if (string.Equals(configuredLanguage, "ru", StringComparison.OrdinalIgnoreCase))
            return "ru";
        if (string.Equals(configuredLanguage, "en", StringComparison.OrdinalIgnoreCase))
            return "en";

        var iso = systemTwoLetterIso ?? CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
        return string.Equals(iso, "ru", StringComparison.OrdinalIgnoreCase) ? "ru" : "en";
    }

    public static string Get(string key, string? configuredLanguage = "auto")
    {
        var lang = ResolveLanguage(configuredLanguage);
        var dict = lang == "ru" ? Russian : English;
        if (dict.TryGetValue(key, out var value))
            return value;

        return English.TryGetValue(key, out var fallback) ? fallback : key;
    }

    public static string Format(string key, string? configuredLanguage, params object[] args) =>
        string.Format(CultureInfo.CurrentCulture, Get(key, configuredLanguage), args);
}
