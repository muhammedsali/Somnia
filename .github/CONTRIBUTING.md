# Contributing to Somnia / Somnia'ya Katkıda Bulunma

Thank you for your interest in contributing to **Somnia**! Bug reports, feature ideas, UI improvements, tests, and translations are all welcome.

## Development Setup

1. **Prerequisites:** Windows 10/11 (`x64`) and [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).
2. Fork [muhammedsali/Somnia](https://github.com/muhammedsali/Somnia/fork) and clone your fork locally.
3. Make sure no running `Somnia.exe` instance is locking files while building.
4. Build and run the test suite:

```powershell
dotnet build .\SomniaWPF\Somnia.csproj
dotnet test .\Somnia.Tests\Somnia.Tests.csproj
```

## Architecture & Code Guidelines

- **SOLID & Clean Separation:** Keep domain contracts (`Somnia/Contracts`), SQLite entities & migrations (`Somnia/Data`), pure calculators & persistence services (`Somnia/Services`), ViewModels (`Somnia/ViewModels`), and WPF Views (`Somnia/Views`) in cleanly separated files.
- **Theme Tokens Only:** Never hardcode hex colors (`Background="#..."` or `BorderBrush="#..."`) in page XAML; define semantic brushes in `SomniaWPF/Somnia/Resources/SomniaTheme.xaml`.
- **Valid WPF-UI Icons:** Every `SymbolRegular` icon in XAML is verified automatically by `SomniaLocalizationTests.AllSomniaXamlSymbolIconsAreValid`.
- **Tests Required:** Add xUnit unit or SQLite integration tests under `Somnia.Tests/Somnia/` for new behavior and bug fixes.
- **Bilingual Comments:** Brief Turkish + English code comments (`// Türkçe açıklama. // English explanation.`) are encouraged for consistency across the codebase.

## Submitting a Pull Request

1. Create a focused feature/fix branch from `main`.
2. Ensure `dotnet test .\Somnia.Tests\Somnia.Tests.csproj` passes with 0 failures.
3. Open a [Pull Request](https://github.com/muhammedsali/Somnia/compare) describing what changed and why.
