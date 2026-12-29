# PhotoChronicles

Lokalna aplikacja desktopowa do automatycznego sortowania, nazywania i weryfikacji rodzinnych archiwów zdjęć i filmów.

Pełna specyfikacja: [docs/PhotoChronicles-Specyfikacja.docx](docs/PhotoChronicles-Specyfikacja.docx)

## Stack

- C# / .NET 10 (Windows i Linux)
- SQLite (indeks plików, hashe, kalendarz, cache GPS, mapowanie urządzeń)
- MetadataExtractor, ExifTool / FFmpeg (metadane, miniaturki wideo)
- System.IO.Hashing (XxHash64 / XxHash128)
- UI: Photino.Blazor (jeszcze nie dodane)

## Struktura

- `src/PhotoChronicles.Core` — logika: Scanner, MetadataReader, Hasher, CalendarResolver, DeviceMapper, DuplicateChecker, Planner (dry-run), Executor z logiem i Undo
- `src/PhotoChronicles.Data` — baza SQLite: schemat i migracje
- `tests/` — testy Core i Data
- `docs/` — dokumentacja

## Build

```bash
dotnet build
dotnet test
```
