# MediaThor Reborn

Program nazywa się MediaThor Reborn. Projekty, przestrzenie nazw, zmienne środowiskowe i folder z danymi zostają przy nazwie PhotoChronicles.

Lokalna aplikacja .NET 10 do porządkowania rodzinnych zdjęć i filmów. Ustalenia i kolejność prac: `docs/ROADMAP.md`.

## Zasady
- Odpowiadaj po polsku.
- Kod po angielsku: komentarze, nazwy, SQL, testy, komunikaty wyjątków i logów. Po polsku tylko dokumentacja w `docs/` i polskie teksty interfejsu.
- Teksty interfejsu nigdy na sztywno w `.razor`: klucz w `src/PhotoChronicles.UI/Localization/Strings.resx` (polski) i `Strings.en.resx` (angielski), w widoku `@L["Klucz"]`.
- Commituj regularnie, po każdym skończonym kawałku z przechodzącymi testami. Potem `git push`, jeśli logowanie działa. Inne publikacje tylko za zgodą użytkownika.
- Stare projekty MediaThor (`../archive/media-thor*`) są tylko do odczytu.
- Przed pracą z kodem użyj skilla `csharp-standards`.

## Polecenia
- `dotnet build`
- `dotnet test tests/PhotoChronicles.Core.Tests` albo `dotnet test tests/PhotoChronicles.Data.Tests`
- `dotnet run --project src/PhotoChronicles.Preview --urls http://localhost:5187`
- Dane przykładowe zamiast prawdziwej bazy: `PHOTOCHRONICLES_DEMO=1`. Inny plik bazy (np. do testów): `PHOTOCHRONICLES_DB=/tmp/test.db`.
- Spreparowane pliki do testów (z `expected.csv`): `dotnet run --project tests/PhotoChronicles.TestMedia -- test_media` (folder musi być pusty).
- Interfejs po angielsku: zmienna `PHOTOCHRONICLES_LANGUAGE=en` przed poleceniem.
- Właściwa aplikacja (okno, nie przeglądarka): `dotnet run --project src/PhotoChronicles.Desktop`. Na starszym Linuksie projekt sam wybiera Photino 3.2, na nowszym i na Windows 4.0 (`-p:PhotinoGeneration=3` lub `4`).
- Instalacja programu z ikoną w menu (Linux): `./scripts/install-linux.sh`. Po zmianach w kodzie uruchom ponownie, bo zainstalowana kopia sama się nie odświeża.
- Wersja portable dla Linuksa (jeden plik, bez instalacji): `./scripts/package-linux.sh`, wynik `artifacts/MediaThor`.
- Paczka dla Windows: `./scripts/package-windows.sh`, wynik w `artifacts/`.
- Preview (przeglądarka) służy tylko do pracy nad kodem. Użytkownikowi podawaj Desktop.

## Koszty
- Większa zmiana: plan robi agent `planner` (tańszy model), koduje główna sesja (mocniejszy model).
- Mała zmiana: bez planisty i bez innych agentów.
- Czytaj potrzebne fragmenty plików. W trakcie pracy uruchamiaj testy zmienianego projektu, wszystkie raz na koniec. Projekty testowe puszczaj równolegle: jeden `dotnet build`, potem `dotnet test --no-build` dla każdego naraz.
- Bez przeglądarki: nie uruchamiaj podglądu, Playwrighta ani zrzutów ekranu, dopóki użytkownik o to nie poprosi. Sprawdzaj testami klas i metod.
- Przeglądy i procesy z wieloma agentami tylko na prośbę użytkownika.
