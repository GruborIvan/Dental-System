# Ordinacija.Tests

Three kinds of tests, from fast to slow.

| Kind | Where | What it needs | Speed |
|---|---|---|---|
| Logic | `*.cs` in this folder | nothing | seconds |
| Repositories | `Repositories/` | LocalDB (comes with Visual Studio / SQL Express) | seconds |
| Screens (UI) | `UI/` | LocalDB **and an unlocked, free screen** | about 10 s per test |

```bash
dotnet test Ordinacija.sln                                          # everything
dotnet test Ordinacija.Tests --filter "FullyQualifiedName!~Ordinacija.Tests.UI"   # without the screens
dotnet test Ordinacija.Tests --filter "FullyQualifiedName~UI.PatientListTests"    # one screen
```

## Databases

Tests never touch a real database. They create `Ordinacija_RepoTests` on the developer's own LocalDB
(`(localdb)\MSSQLLocalDB`), build the tables from `Ordinacija/Scripts/create-db-tables.sql` and empty them before each
test. `TestDatabase` refuses to work with any database whose name does not end with `_RepoTests`.

## Screen (UI) tests

They start the real program (`Ordinacija.exe`) with FlaUI and use it like a person: press buttons, fill boxes,
read the screen. Rules:

- **Do not use the keyboard or mouse while they run**, and do not lock the screen: while Windows is locked, it refuses
  the keyboard to every program, and the tests that type fail with "Access is denied".
- The program is started from a **copy** of its build folder with a configuration that points at the test database,
  so it can never reach the developer's real database.
- Login is skipped by an environment variable that exists **only in Debug builds** (`#if DEBUG` in `App.xaml.cs`).
  The login window itself is tested separately (`LoginTests`). The clinic package is a Release build and does not
  contain that code.
- Printing is not pressed in the tests: it would open the finished PDF in the PC's PDF program.
- `[Trait("Needs", "Keyboard")]` marks the tests that press real keys (for example Enter in the search box).
  Run without them: `--filter "Needs!=Keyboard"`.

## Skipped tests

A skipped test describes a known problem and says why in its `Skip` text. Remove the `Skip` when the problem is fixed.
