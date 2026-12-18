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
        ["ToolPolygon"] = "Polygon (9)",
        ["ToolAxes"] = "Coordinate axes (0)",
        ["ActionUndo"] = "Undo (Ctrl+Z)",
        ["ActionRedo"] = "Redo (Ctrl+Y)",
        ["ActionClear"] = "Clear All (C)",
        ["ActionClickThrough"] = "Click-Through Mode (M)",
        ["ActionSnapshot"] = "Snapshot to Clipboard (S)",
        ["ActionSettings"] = "Settings",
        ["ActionExitDraw"] = "Done / Clear (Esc)",
        ["ActionBackground"] = "Background: grid / notebook / board (B)",
        ["ActionLayout"] = "Sheet size: full / half screen (Shift+B)",
        ["ActionSnap"] = "Snap to grid (G)",
        ["ActionDashed"] = "Dashed lines (D)",
        ["ActionPrevPage"] = "Previous page (PgUp)",
        ["ActionNextPage"] = "Next / new page (PgDn)",
        ["ActionTimer"] = "Exam timer: click — start/pause, right-click — reset (T)",

        ["BgNone"] = "No background",
        ["BgGrid"] = "Grid",
        ["BgNotebook"] = "Notebook",
        ["BgBoard"] = "Board",
        ["LayoutFull"] = "Full screen",
        ["LayoutRightHalf"] = "Right half",
        ["LayoutLeftHalf"] = "Left half",
        ["ChipSnap"] = "Snap",
        ["ChipDashed"] = "Dashed",
        ["BackgroundHud"] = "Background: {0}",
        ["LayoutHud"] = "Sheet: {0}",
        ["SnapOnHud"] = "Snap to grid: on",
        ["SnapOffHud"] = "Snap to grid: off",
        ["DashedOnHud"] = "Dashed lines: on",
        ["DashedOffHud"] = "Dashed lines: off",
        ["PageHud"] = "Page {0} of {1}",
        ["RestoreHint"] = "Ctrl+Z — restore previous drawings",
        ["RestoredToast"] = "Previous drawings restored",
        ["MeasureLineHud"] = "{0:0.#} cells · {1:0}°",
        ["MeasureBoxHud"] = "{0:0.#} × {1:0.#} cells",
        ["PolygonHint"] = "Click — vertex · double-click or first point — close · Enter — finish · Backspace/right-click — undo vertex · Esc — cancel",
        ["TimerStartedHud"] = "Timer started",
        ["TimerPausedHud"] = "Timer paused",
        ["TimerResetHud"] = "Timer reset",

        ["SettingsTitle"] = "QuickInk Settings",
        ["SettingsSubtitle"] = "Screen annotation & exam scratchpad",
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
        ["SettingsExamHeader"] = "Exam & draft",
        ["SettingsGridCellLabel"] = "Grid cell size",
        ["SettingsExamDurationLabel"] = "Exam timer",
        ["ExamStopwatch"] = "Stopwatch (counts up)",
        ["Exam235"] = "3 h 55 min — profile math, informatics, physics",
        ["Exam210"] = "3 h 30 min — Russian language",
        ["Exam180"] = "3 h — basic math",
        ["ExamCustom"] = "{0} min",
        ["SettingsShowMeasurements"] = "Show length and angle while drawing shapes",
        ["SettingsLanguageLabel"] = "Interface Language",
        ["LangAuto"] = "Auto (System)",
        ["LangEn"] = "English",
        ["LangRu"] = "Русский",
        ["SettingsSave"] = "Save",
        ["SettingsCancel"] = "Cancel",
        ["SnapshotSavedToast"] = "Snapshot copied to clipboard",
        ["ThicknessHud"] = "Width: {0} px",
        ["ClickThroughBanner"] = "Click-through active — press ⚡ on the toolbar to draw again, {0} to exit",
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
        ["ToolPolygon"] = "Многоугольник (9)",
        ["ToolAxes"] = "Оси координат (0)",
        ["ActionUndo"] = "Отменить (Ctrl+Z)",
        ["ActionRedo"] = "Повторить (Ctrl+Y)",
        ["ActionClear"] = "Очистить всё (C)",
        ["ActionClickThrough"] = "Клик сквозь рисунки (M)",
        ["ActionSnapshot"] = "Снимок в буфер (S)",
        ["ActionSettings"] = "Настройки",
        ["ActionExitDraw"] = "Готово / Скрыть (Esc)",
        ["ActionBackground"] = "Фон: клетка / тетрадь / доска (B)",
        ["ActionLayout"] = "Размер листа: весь экран / половина (Shift+B)",
        ["ActionSnap"] = "Привязка к клеткам (G)",
        ["ActionDashed"] = "Пунктирные линии (D)",
        ["ActionPrevPage"] = "Предыдущая страница (PgUp)",
        ["ActionNextPage"] = "Следующая / новая страница (PgDn)",
        ["ActionTimer"] = "Таймер экзамена: клик — старт/пауза, правый клик — сброс (T)",

        ["BgNone"] = "Без фона",
        ["BgGrid"] = "Клетка",
        ["BgNotebook"] = "Тетрадь",
        ["BgBoard"] = "Доска",
        ["LayoutFull"] = "Весь экран",
        ["LayoutRightHalf"] = "Правая половина",
        ["LayoutLeftHalf"] = "Левая половина",
        ["ChipSnap"] = "Привязка",
        ["ChipDashed"] = "Пунктир",
        ["BackgroundHud"] = "Фон: {0}",
        ["LayoutHud"] = "Лист: {0}",
        ["SnapOnHud"] = "Привязка к клеткам: вкл",
        ["SnapOffHud"] = "Привязка к клеткам: выкл",
        ["DashedOnHud"] = "Пунктир: вкл",
        ["DashedOffHud"] = "Пунктир: выкл",
        ["PageHud"] = "Страница {0} из {1}",
        ["RestoreHint"] = "Ctrl+Z — вернуть прошлые рисунки",
        ["RestoredToast"] = "Прошлые рисунки возвращены",
        ["MeasureLineHud"] = "{0:0.#} кл. · {1:0}°",
        ["MeasureBoxHud"] = "{0:0.#} × {1:0.#} кл.",
        ["PolygonHint"] = "Клик — вершина · двойной клик или первая точка — замкнуть · Enter — завершить · Backspace/ПКМ — убрать вершину · Esc — отмена",
        ["TimerStartedHud"] = "Таймер запущен",
        ["TimerPausedHud"] = "Таймер на паузе",
        ["TimerResetHud"] = "Таймер сброшен",

        ["SettingsTitle"] = "Настройки QuickInk",
        ["SettingsSubtitle"] = "Рисование поверх экрана и черновик для ЕГЭ",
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
        ["SettingsExamHeader"] = "ЕГЭ и черновик",
        ["SettingsGridCellLabel"] = "Размер клетки",
        ["SettingsExamDurationLabel"] = "Таймер экзамена",
        ["ExamStopwatch"] = "Секундомер (счёт вверх)",
        ["Exam235"] = "3 ч 55 мин — профильная математика, информатика, физика",
        ["Exam210"] = "3 ч 30 мин — русский язык",
        ["Exam180"] = "3 ч — базовая математика",
        ["ExamCustom"] = "{0} мин",
        ["SettingsShowMeasurements"] = "Показывать длину и угол при рисовании фигур",
        ["SettingsLanguageLabel"] = "Язык интерфейса",
        ["LangAuto"] = "Авто (система)",
        ["LangEn"] = "English",
        ["LangRu"] = "Русский",
        ["SettingsSave"] = "Сохранить",
        ["SettingsCancel"] = "Отмена",
        ["SnapshotSavedToast"] = "Снимок скопирован в буфер обмена",
        ["ThicknessHud"] = "Толщина: {0} px",
        ["ClickThroughBanner"] = "Клик сквозь рисунки — нажмите ⚡ на панели, чтобы снова рисовать, {0} — выйти",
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
