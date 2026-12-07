# Contributing to QuickInk

Contributions are welcome!

## Development Setup
1. Install **.NET 10 SDK** on Windows 10/11.
2. Clone the repository and run tests:
   ```powershell
   dotnet test -c Release
   ```

## Guidelines
- Keep platform-independent logic (geometry, document history, settings, parsing, localization) inside `QuickInk.Core` so it remains unit-testable with `dotnet test`.
- Add xUnit tests in `tests/QuickInk.Tests` for any new core behavior or bug fix.
- Ensure `dotnet build -c Release` produces **0 warnings and 0 errors** before opening a pull request.
