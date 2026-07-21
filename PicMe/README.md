# PicMe 📸

Eine plattformübergreifende Foto-App auf Basis von **.NET MAUI** (C#).
PicMe kann ein Foto mit der Kamera aufnehmen oder ein vorhandenes Bild aus der
Galerie auswählen und direkt in der App anzeigen.

## Features

- 📷 Foto mit der Kamera aufnehmen (`MediaPicker.CapturePhotoAsync`)
- 🖼️ Foto aus der Galerie auswählen (`MediaPicker.PickPhotoAsync`)
- 👀 Sofortige Vorschau des ausgewählten Bildes
- 🌗 Light- und Dark-Theme
- 📱 Cross-Platform: Android, iOS, macOS (Mac Catalyst) und Windows

## Projektstruktur

```
PicMe.sln                         Solution
PicMe/
├── PicMe.csproj                  Projektdatei (Multi-Target: android/ios/maccatalyst/windows)
├── MauiProgram.cs                App-Bootstrap & DI
├── App.xaml(.cs)                 Application-Einstiegspunkt
├── AppShell.xaml(.cs)            Shell-Navigation
├── MainPage.xaml(.cs)            Startseite mit der Foto-Funktion
├── Platforms/                    Plattform-spezifische Einstiegspunkte & Manifeste
│   ├── Android/
│   ├── iOS/
│   ├── MacCatalyst/
│   ├── Windows/
│   └── Tizen/
└── Resources/                    Icons, Splash, Styles, Fonts, Bilder, Raw-Assets
```

## Voraussetzungen

- [.NET SDK 9.0](https://dotnet.microsoft.com/download) oder neuer
- MAUI-Workload:

  ```bash
  dotnet workload install maui
  ```

## Bauen & Starten

```bash
# Abhängigkeiten wiederherstellen
dotnet restore

# Für Android bauen und auf einem angeschlossenen Gerät/Emulator starten
dotnet build PicMe/PicMe.csproj -t:Run -f net9.0-android

# Für Windows (nur unter Windows)
dotnet build PicMe/PicMe.csproj -t:Run -f net9.0-windows10.0.19041.0
```

> **Hinweis zu Fonts:** Die beiden Open-Sans-TTF-Dateien liegen aus technischen
> Gründen nicht im Repository. Details siehe `Resources/Fonts/README.md` — ohne
> sie nutzt die App automatisch die System-Standardschrift.

## Berechtigungen

Die App fordert zur Laufzeit Kamera- bzw. Fotomediathek-Zugriff an. Die
entsprechenden Einträge sind bereits hinterlegt:

- **Android:** `Platforms/Android/AndroidManifest.xml`
- **iOS / Mac Catalyst:** `Info.plist` (`NSCameraUsageDescription`, `NSPhotoLibraryUsageDescription`)
- **Windows:** `Package.appxmanifest` (`webcam`)
