# PhotoChronicles

Lokalna aplikacja .NET 10 do porządkowania rodzinnych zdjęć i filmów. Ustalenia i kolejność prac: `docs/ROADMAP.md`.

## Zasady
- Odpowiadaj po polsku.
- Kod po angielsku: komentarze, nazwy, SQL, testy, komunikaty wyjątków i logów. Po polsku tylko teksty widoczne w interfejsie i dokumentacja w `docs/`.
- Commituj regularnie, po każdym skończonym kawałku z przechodzącymi testami. Potem `git push`, jeśli logowanie działa. Inne publikacje tylko za zgodą użytkownika.
- Stare projekty MediaThor (`../archive/media-thor*`) są tylko do odczytu.
- Przed pracą z kodem użyj skilla `csharp-standards`.

## Polecenia
- `dotnet build`
- `dotnet test tests/PhotoChronicles.Core.Tests` albo `dotnet test tests/PhotoChronicles.Data.Tests`
- `dotnet run --project src/PhotoChronicles.Preview --urls http://localhost:5187`
- `PhotoChronicles.Desktop` nie działa na tym Linuksie (za stare GLIBC), podgląd jest w Preview.

## Koszty
- Większa zmiana: plan robi agent `planner` (tańszy model), koduje główna sesja (mocniejszy model).
- Mała zmiana: bez planisty i bez innych agentów.
- Czytaj potrzebne fragmenty plików. W trakcie pracy uruchamiaj testy zmienianego projektu, wszystkie raz na koniec.
- Przeglądy i procesy z wieloma agentami tylko na prośbę użytkownika.
