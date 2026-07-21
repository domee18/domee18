# Fonts

Dieses Verzeichnis erwartet die beiden Schriftarten, die in `MauiProgram.cs`
registriert und in `Resources/Styles/Styles.xaml` verwendet werden:

- `OpenSans-Regular.ttf`  → registriert als `OpenSansRegular`
- `OpenSans-Semibold.ttf` → registriert als `OpenSansSemibold`

Die Binärdateien konnten in der Build-Umgebung nicht automatisch geladen
werden. Lege die beiden `.ttf`-Dateien einfach hier ab — sie werden über den
`MauiFont`-Glob (`Resources\Fonts\*` in `PicMe.csproj`) automatisch eingebunden.

Bezugsquellen:
- Teil jeder `dotnet new maui`-Projektvorlage
  (`~/.templates` bzw. das dotnet-MAUI-Repository)
- [Open Sans auf Google Fonts](https://fonts.google.com/specimen/Open+Sans)
  (Regular = 400, Semibold = 600)

Solange die Dateien fehlen, verwendet die App automatisch die
System-Standardschrift.
