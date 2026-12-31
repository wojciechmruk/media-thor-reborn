# MediaThor Reborn

Projekty i folder z danymi zachowały pierwotną nazwę PhotoChronicles.

Lokalna aplikacja desktopowa do automatycznego sortowania, nazywania i weryfikacji rodzinnych archiwów zdjęć i filmów.

## Stack

- C# / .NET 10 (Windows i Linux)
- SQLite (indeks plików, hashe, kalendarz, cache GPS, mapowanie urządzeń)
- MetadataExtractor, ExifTool / FFmpeg (metadane, miniaturki wideo)
- SHA-256 (wykrywanie duplikatów i sprawdzanie kopii)
- UI: Photino.Blazor (jeszcze nie dodane)

## Struktura

- `src/PhotoChronicles.Core` — logika: Scanner, MetadataReader, Hasher, CalendarResolver, DeviceMapper, DuplicateChecker, Planner (dry-run), Executor z logiem i Undo
- `src/PhotoChronicles.Data` — baza SQLite: schemat i migracje
- `tests/` — testy Core i Data

## Build

```bash
dotnet build
dotnet test
```
