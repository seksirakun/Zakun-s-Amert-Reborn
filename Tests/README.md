# Tests

Two sets of tests cover ZAMERT Nextgen, and a small check for translations. Run all of them before a release.

## Offline

The language, the compiler, the editor logic and the shipped templates, without the game. Works on any machine with the .NET SDK.

```text
cd Tests/Offline
dotnet build -c Release
bin\Release\net48\ZamertOfflineTests.exe
```

Every test class is run with a Turkish, an English and a German culture; a failure lists the culture.

## Translations

English and Turkish are written in the code; Russian, Chinese and Korean are in `ZAMERT/Nextgen/Lang/`. The offline tests check that every block name and help text has all three. After adding messages to the code, list the ones without a translation:

```text
dotnet run --project Tests/Translations
```

## Inside a server

`Tests/Server` is a LabAPI plugin that spawns dummy players and checks every block, event and system for its real effect. It needs a dedicated server of its own. **Never run it on a server with players**: it starts rounds, kills dummies, changes the map and stops the server when it is done.

1. Copy the dedicated server to a folder used only for testing. Add `gamedir_for_configs: true` to `hoster_policy.txt`, so its files stay in that folder, and put `ProjectMER.dll` into `AppData\SCP Secret Laboratory\LabAPI\plugins\global\`.
2. Build the plugin and the tests:

   ```text
   dotnet build ZAMERT/ZAMERT.csproj -c Release
   dotnet build Tests/Server/ZamertServerTests.csproj -c Release
   ```

   The tests look for `ProjectMER.dll` in `ZAMERT\libs` and for the game in the Steam folder of the dedicated server. Set `ScpslManaged` and `ZamertLibs` if yours are elsewhere.
3. Copy `ZAMERT.dll` and `ZamertServerTests.dll` next to `ProjectMER.dll`, and the dependencies (`0Harmony.dll`, `MoonSharp.Interpreter.dll`, `Newtonsoft.Json.dll`) into `LabAPI\dependencies\global\`.
4. Create the empty file `AppData\SCP Secret Laboratory\LabAPI\configs\ZAMERT\run-tests.txt`. To run only some tests, write parts of their names into it, separated by commas, for example `engine.,items.`.
5. Start the server. The report is written to `test-report.txt` in the same folder, and the server quits with exit code 0 when everything passed.

Tests live in one class per area and are public static methods marked `[ZTest("area.topic")]`. A problem logged by ZAMERT during a test fails it, unless the test says `ExpectsProblems`.
