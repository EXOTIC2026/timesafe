# TimeSafe V2 (sources — NON VALIDÉ)
Application Windows native C# / .NET 10 / WPF, hors ligne, qui pilote Veeam Agent for Microsoft Windows (édition Free).
- `src/TimeSafe.Core` : logique testée (Linux, 38 tests).
- `src/TimeSafe.App` : interface WPF (non compilée ici).
- `installer/TimeSafe.nsi` : installateur NSIS.
- `.github/workflows/build-windows.yml` : compilation sous Windows (gratuit selon conditions GitHub : NON VÉRIFIÉ).
- `docs/VALIDATION.md` : ce qui est testé / non testé. `docs/PROTOCOLE-TEST-VM.md` : tests à faire en VM.
Tests locaux : `dotnet restore tests/TimeSafe.Tests --configfile nuget.offline.config && dotnet run --project tests/TimeSafe.Tests --no-restore`
