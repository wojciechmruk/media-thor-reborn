---
name: csharp-standards
description: Zasady kodu C# w PhotoChronicles - DRY, wzorce projektowe, podział na warstwy, dostęp do SQLite, współbieżność skanera, rejestracja DI, testy. Użyj przed pisaniem, zmianą lub przeglądem kodu .cs, .razor albo .sql w tym repo.
---

# Standardy C# w PhotoChronicles

Na podstawie [dotnet-skills](https://github.com/Aaronontheweb/dotnet-skills) (MIT, zob. LICENSE), commit 73ec630: `csharp-coding-standards`, `csharp-concurrency-patterns`, `database-performance`, `microsoft-extensions-dependency-injection`. Skrócone i dopasowane do lokalnej aplikacji z SQLite: bez Akka.NET, EF Core i wzorców serwerowych.

## DRY bez przesady
- Zanim coś napiszesz, poszukaj w repo, czy już tego nie ma.
- Jedna reguła biznesowa = jedno miejsce, w Core. UI i SQL jej nie powtarzają.
- Wspólny kod wydzielaj, gdy powtarza się ta sama **wiedza**, a nie tylko podobny wygląd.
- Nie dodawaj interfejsu, fabryki ani warstwy „na zapas”.

## Warstwy
| Projekt | Zawiera | Zależy od |
|---|---|---|
| Core | modele, reguły, interfejsy | niczego z repo |
| Data | SQLite, repozytoria, migracje | Core |
| UI | komponenty Razor, stan widoku | Core |
| Desktop, Preview | start aplikacji, składanie DI | wszystkiego |

## Wzorce, których używamy
| Problem | Wzorzec |
|---|---|
| Dostęp do danych | Repozytorium pod konkretny przypadek (`IPlanRepository`). Bez ogólnego `IRepository<T>`. Wspólny szkielet: `SqliteRepository`. |
| Kilka sposobów na to samo (źródła daty, czytniki metadanych) | Strategia: wspólny interfejs i lista implementacji z DI |
| Skan: znajdź → hash → metadane → zapis | Potok oparty na `Channel<T>` |
| Operacje na plikach z Undo | Polecenie zapisane w `action_log` przed wykonaniem |
| Czysta reguła bez stanu (filtry, wybór daty) | Statyczna funkcja, bez interfejsu |

## Interfejsy i dziedziczenie
Kod ma być na poziomie seniora: wzorzec rozwiązuje konkretny problem, a nie zdobi.
- **Interfejs** na granicy warstw (Core ↔ Data) albo gdy są co najmniej dwie implementacje. Leży w Core, implementacja w swoim projekcie.
- **Klasa abstrakcyjna** (Template Method), gdy podklasy naprawdę są odmianą tego samego i dzielą szkielet działania. Przykłady: `SqliteRepository`, `DatabaseTest`. Najwyżej jeden poziom dziedziczenia.
- **Kompozycja i DI** w pozostałych przypadkach. Nie dziedzicz tylko po to, żeby pożyczyć metodę.
- Klasy końcowe są `sealed`.
- SOLID: jedna klasa ma jeden powód do zmiany, a nową strategię dodaje się nową klasą, bez ruszania starych.

## Typy
- `sealed record` dla danych, `readonly record struct` dla małych wartości (`GeoPoint`), `sealed class` dla usług.
- Na zewnątrz zwracaj `IReadOnlyList<T>`, nie `List<T>`.
- Mapowanie ręczne metodą rozszerzającą. Bez AutoMappera i podobnych.
- `switch` po enumie: nieznana wartość rzuca wyjątek, nie wpada po cichu w domyślną gałąź.
- Nie uciszaj kompilatora przez `!`, `#pragma` ani `NoWarn`. Usuń przyczynę.

## Błędy
- Spodziewany wynik (konflikt nazwy, brak daty, plik bez uprawnień) to wartość zwracana, nie wyjątek.
- Jeden zły plik nie przerywa skanu: zapisz błąd przy pliku i idź dalej.
- Bez pustych `catch`. `OperationCanceledException` przepuszczaj.

## Pliki użytkownika
- Nigdy nie nadpisuj istniejącego pliku.
- Przenoszenie: kopia → sprawdzenie sha256 → dopiero usunięcie źródła.
- Duże pliki czytaj strumieniowo, nigdy w całości do pamięci.

## Async i współbieżność
- I/O jest async, a `CancellationToken cancellationToken = default` to ostatni parametr. Bez `.Result` i `.Wait()`.
- Zaczynaj od `await`. `Parallel.ForEachAsync` z limitem, gdy pomiar pokaże zysk: na HDD i NAS-ie więcej wątków potrafi spowolnić odczyt.
- `Channel` z limitem pojemności. Bez współdzielonych list modyfikowanych z wielu zadań.
- SQLite ma jednego piszącego, więc zapisuje jeden konsument, paczkami w transakcji.
- `Microsoft.Data.Sqlite` pod spodem działa synchronicznie, także metody `*Async`. Dłuższych zapytań nie uruchamiaj w wątku UI.

## SQLite
- Zawsze parametry, nigdy sklejanie wartości w SQL. Wypisuj kolumny, bez `SELECT *`.
- Złączenia i zliczanie w SQL, bez zapytań w pętli (N+1).
- Listy, które rosną z archiwum, stronicuj po kluczu, nie przez `OFFSET`.
- Wydanej migracji nie edytuj, dodaj następną.

## DI
- Każdy projekt ma własne `Add...()` obok swoich usług. Host tylko je składa.
- Ustawienia (np. ścieżkę bazy) przekazuj jawnie jako parametr.
- Singleton nie może trzymać otwartego połączenia z bazą.

## Testy
- Reguła w Core i zapytanie w Data mają test. Baza w testach to prawdziwy plik SQLite w katalogu tymczasowym, nie atrapa.
- Nazwa: `Metoda_Warunek_Wynik`.
- Nie wyłączaj testów i nie dodawaj `Task.Delay`, żeby przeszły.
