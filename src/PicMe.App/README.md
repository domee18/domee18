# PicMe.App 📸 (.NET MAUI Client)

Der plattformübergreifende Client (Android/iOS) für **PicMe – geht nur zu zweit**.

Die vollständige Setup-, Start- und Store-Anleitung steht in der
[`PICME.md`](../../PICME.md) im Repository-Wurzelverzeichnis.

## Architektur (Kurzüberblick)

- **MVVM** mit `CommunityToolkit.Mvvm` (`ObservableObject`, `RelayCommand`)
- **Shell-Navigation** mit Top-Level-Routen `login` / `pairing` / `feed`
  und den Push-Routen `register` / `newmoment` / `moment`
- **DI**: Services und ViewModels werden in `MauiProgram.cs` registriert;
  Seiten lösen ihr ViewModel über `App.Services` auf.
- **Backend-Anbindung**: `Services/ApiService.cs` (typisierter `HttpClient`),
  JWT wird in `Services/AuthState.cs` per `SecureStorage` gehalten.
- **Server-Adresse**: `Config/ApiConfig.cs`
  (Android-Emulator → `http://10.0.2.2:5088`, sonst `http://localhost:5088`).

## Ordner

```
Config/       ApiConfig (Basis-URL je Plattform)
Services/     AuthState, ApiService
ViewModels/   Login, Register, Pairing, Feed, NewMoment, MomentDetail
Views/        zugehörige XAML-Seiten
Converters/   Status → Text/Farbe, InvertedBool, StringNotEmpty
Platforms/    plattformspezifische Einstiegspunkte & Manifeste
Resources/    Styles, Icons, Splash, Fonts
```
