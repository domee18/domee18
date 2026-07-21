# PicMe – geht nur zu zweit 💜

Ein Beitrag, der ohne eine zweite Person gar nicht existieren kann: Du startest
eine Hälfte (Foto), der Moment bleibt **unvollständig**, bis genau **deine
Partner:in** innerhalb von X Stunden (Standard: 24h) die zweite Hälfte ergänzt.
Erst dann entsteht ein gemeinsamer Split-Screen-Moment – „uns" statt „ich".

Der Clou steckt in der Mechanik selbst: **Ohne eine gekoppelte Person kann man
die App nicht benutzen.** Der Kaltstart-Loop (jemanden einladen) ist damit kein
Marketing-Trick, sondern Teil des Produkts.

---

## Was ist enthalten

| Teil | Technologie | Zweck |
|------|-------------|-------|
| `src/PicMe.App` | **.NET MAUI** (Android/iOS) | Mobile App, MVVM |
| `src/PicMe.Api` | **ASP.NET Core** + **EF Core/SQLite** | Backend, Login, Datenbank, Foto-Upload |
| `src/PicMe.Shared` | .NET Klassenbibliothek | gemeinsame DTOs |

**Funktionsumfang**

- Registrierung & Login (JWT, Passwörter per PBKDF2 gehasht)
- Kopplung zweier Nutzer zu einem „Duo" über einen Einladungscode
- Zwang zur Kopplung: ohne Partner:in kein Feed, keine Momente
- Moment starten (Foto + Text) → Partner:in ergänzt zweite Hälfte innerhalb X Stunden
- Automatischer Ablauf (`Expired`), wenn das Zeitfenster verstreicht
- Gemeinsamer Feed mit Status (offen / vollständig / abgelaufen)

---

## Voraussetzungen

- [.NET SDK 9.0+](https://dotnet.microsoft.com/download)
- MAUI-Workload: `dotnet workload install maui`
- Android SDK + ein Emulator (via Visual Studio oder Android Studio)
- Für iOS zusätzlich: ein **Mac mit Xcode** (Apple-Vorgabe, gilt auch für den Store)

---

## Lokal testen (Android-Emulator)

Du brauchst **zwei** Dinge gleichzeitig: das Backend und die App.

### 1. Backend starten

```bash
cd src/PicMe.Api
dotnet run
```

Die API lauscht auf `http://localhost:5088`. Beim ersten Start wird die
SQLite-Datenbank `picme.db` automatisch angelegt. Test-UI (Swagger):
<http://localhost:5088/swagger>.

> Der Android-Emulator erreicht diesen Host über die Sonderadresse
> `10.0.2.2` – genau das ist in `src/PicMe.App/Config/ApiConfig.cs` hinterlegt.
> Cleartext-HTTP ist für die Entwicklung in `AndroidManifest.xml` und der
> iOS-`Info.plist` freigeschaltet.

### 2. App starten

```bash
cd src/PicMe.App
dotnet build -t:Run -f net9.0-android
```

Oder in Visual Studio das Projekt `PicMe.App` mit einem Android-Emulator als
Ziel starten.

### 3. Den „geht nur zu zweit"-Loop ausprobieren

Da die Mechanik zwei Personen braucht, simulierst du beide Seiten:

1. **Person A** registrieren → landet auf der Kopplungs-Seite → „Einladungscode
   erzeugen" → Code notieren.
2. **Person B**: entweder einen zweiten Emulator starten, oder A abmelden und ein
   zweites Konto registrieren. Auf der Kopplungs-Seite den Code von A eingeben →
   „Beitreten".
3. Jetzt sind beide ein Duo. **A** startet einen Moment (Foto + Text).
4. **B** öffnet den Moment im Feed und ergänzt die zweite Hälfte → fertiger
   Split-Screen-Moment. ✅

> Fotos im Android-Emulator: Die Kamera zeigt eine simulierte Szene; „Galerie"
> nutzt die vorinstallierten Beispielbilder. Beides genügt zum Testen.

---

## API-Überblick

| Methode | Pfad | Auth | Zweck |
|---------|------|------|-------|
| POST | `/api/auth/register` | – | Konto anlegen, Token erhalten |
| POST | `/api/auth/login` | – | Einloggen, Token erhalten |
| GET | `/api/me` | ✔ | Profil + Partner-Status |
| POST | `/api/invites` | ✔ | Einladungscode erzeugen |
| POST | `/api/invites/accept` | ✔ | Code einlösen → Duo entsteht |
| GET | `/api/duo` | ✔ | aktuelles Duo |
| GET | `/api/moments` | ✔ | Feed des Duos |
| GET | `/api/moments/{id}` | ✔ | einzelner Moment |
| POST | `/api/moments` | ✔ | Moment starten (multipart: `photo`, `caption`) |
| POST | `/api/moments/{id}/complete` | ✔ | zweite Hälfte (multipart: `photo`, `caption`) |

Das Zeitfenster ist in `src/PicMe.Api/appsettings.json` unter
`Moments:WindowHours` konfigurierbar.

---

## Weg zum App Store / Play Store

Der Code ist so strukturiert, dass ein Release möglich ist. Dafür sind noch
folgende Schritte nötig, die eigene Accounts/Infrastruktur erfordern:

1. **Backend hosten.** Die lokale API (`localhost`) funktioniert nur beim
   Entwickeln. Für eine echte App das Backend deployen (z. B. Azure App Service,
   Container) und statt SQLite eine Server-Datenbank (z. B. PostgreSQL/SQL
   Server) nutzen. Danach in `ApiConfig.cs` die **HTTPS**-Produktions-URL setzen
   und die Cleartext-/ATS-Ausnahmen wieder entfernen.
2. **Signaturen & Konten.**
   - iOS: Apple Developer Program (99 $/Jahr), Bundle-ID, Provisioning,
     Build/Upload über einen Mac mit Xcode.
   - Android: Google Play Developer-Konto (einmalig 25 $), signiertes `.aab`.
3. **App-Icons/Splash** durch finale Grafiken ersetzen
   (`Resources/AppIcon`, `Resources/Splash`).
4. **Fonts ergänzen** (siehe `src/PicMe.App/Resources/Fonts/README.md`).
5. **Datenschutz.** Kamera-/Foto-Zugriff ist in den Manifesten begründet;
   für den Store zusätzlich eine Datenschutzerklärung und die Angaben zur
   Datennutzung hinterlegen.

> **Sicherheitshinweis:** Der JWT-Signaturschlüssel in `appsettings.json` ist
> ein **Entwicklungs-Platzhalter**. Vor jedem echten Einsatz durch einen
> geheimen, ausreichend langen Schlüssel ersetzen (z. B. per Umgebungsvariable
> oder Secret Store).

---

## Bekannte Grenzen (bewusst schlank gehalten)

- Kein Push/Realtime: die App aktualisiert per Pull-to-Refresh bzw.
  „Status prüfen". Für Produktion wären Push-Notifications sinnvoll.
- Ein Duo ist auf **eine** Partner:in ausgelegt (so ist das Konzept gedacht).
- Momente werden nicht serverseitig via Hintergrundjob abgelaufen, sondern beim
  nächsten Abruf „lazy" auf `Expired` gesetzt.
