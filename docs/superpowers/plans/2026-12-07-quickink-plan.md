# План реализации QuickInk

**Цель:** Создать QuickInk — современную open-source программу для рисования на экране Windows на .NET 10 + WPF с поддержкой Per-Monitor DPI v2, мгновенным переключением одной клавишей, полным набором инструментов и модульными тестами.

**Стек:** C# 13, .NET 10 (`net10.0` / `net10.0-windows`), WPF, Win32 P/Invoke, `System.Windows.Forms.NotifyIcon` (только для трея), xUnit, GitHub Actions.

**Спецификация:** [2026-12-07-quickink-design.md](../../specs/2026-12-07-quickink-design.md)

## Задачи
1. **Каркас решения и модели (`QuickInk.Core`)**: настройка `QuickInk.slnx`, модели инструментов, цветов, штрихов, парсер горячих клавиш `HotkeyBinding`, `AppSettings`.
2. **Документ и история (`AnnotationDocument`)**: команды добавления/удаления/очистки с `Undo`/`Redo` и очисткой устаревших штрихов лазера.
3. **Геометрия и DPI (`StrokeSmoother`, `HitTester`, `CoordinateTransform`)**: фильтрация точек, сглаживание, привязка `Shift`, проверка попаданий ластика, пересчёт физических пикселей и локальных DIP.
4. **Настройки и локализация (`SettingsStore`, `LocalizationService`)**: атомарное сохранение JSON с откатом при повреждении файла, словари RU/EN.
5. **Win32 Interop**: глобальные горячие клавиши, перечисление мониторов и их DPI, одиночный экземпляр, автозапуск.
6. **Движок оверлеев (`AnnotationCanvas`, `OverlayWindow`, `OverlayCoordinator`)**: по одному окну на монитор, рендер через `DrawingVisual`, режим клика сквозь экран, встроенный ввод текста, цикл затухания лазера.
7. **Интерфейс и трей (`FloatingToolbarWindow`, `SettingsWindow`, `TrayController`, `SnapshotService`)**: панель инструментов, запись горячей клавиши, снимки экрана.
8. **Проверка и публикация в Open Source**: тесты `dotnet test`, сборка `Release` без предупреждений, публикация на GitHub с CI/CD.
