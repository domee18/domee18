# PicMe – ein Post existiert nur zu zweit 💜

**Ein Post existiert nur zu zweit:** A startet zu einem **Prompt** eine Hälfte und
**versiegelt** sie. B (genau eine gekoppelte Person) ergänzt seine Hälfte **blind**
– sieht As Hälfte dabei nicht. Sobald **beide** versiegelt haben, wird beiden
**gleichzeitig** das zusammengesetzte Ganze enthüllt. **Kein öffentlicher Feed,
keine Likes.**

## Die nicht verhandelbare Kernregel

> Bs Hälfte darf niemals ausgeliefert werden, bevor beide versiegelt haben.

Das wird **serverseitig an genau einer zentralen Stelle** erzwungen:

- **`src/PicMe.Api/Endpoints/EndpointHelpers.cs` → `ToDto(...)`.**
  Jede API-Antwort, die einen Post enthält, läuft durch diese Abbildung. Sie
  liefert die *Partner*-Hälfte (Foto-URL **und** Text) nur dann, wenn
  `Status == Revealed`. Vorher sind diese Felder `null` – es gibt sie in der
  Antwort schlicht nicht.
- Der Client fragt/rendert die Partner-Hälfte erst bei `Revealed`
  (`PostDetailViewModel.IsRevealed`, Sichtbarkeit im XAML daran gebunden).
  **Kein Vorladen** – die Daten sind vor dem Reveal nicht einmal auf dem Gerät.

Weil A beim Erstellen sofort versiegelt, ist der einzige noch offene Zustand
„A versiegelt, B fehlt". In dem Moment, in dem B versiegelt, springt der Status
auf `Revealed`, und dieselbe zentrale Abbildung gibt ab sofort beiden beide
Hälften zurück – gleichzeitig.

---

## Architektur

| Projekt | Technologie | Zweck |
|---|---|---|
| `src/PicMe.App` | **.NET MAUI** (Android/iOS) | Client, MVVM + Shell |
| `src/PicMe.Api` | **ASP.NET Core** + **EF Core/SQLite** | Login, Datenbank, Pairing, Posts, zentrale Reveal-Regel |
| `src/PicMe.Shared` | .NET-Klassenbibliothek | gemeinsame DTOs (`PostDto`, `PostStatus`, …) |

**Warum ein „Duo"?** „Genau eine Person B einladen" wird als dauerhafte
1:1-Kopplung (Invite-Code → Duo) umgesetzt. Das erfüllt „nur zu zweit" und macht
das Einladen zur zwingenden Voraussetzung fürs Benutzen (Kaltstart steckt in der
Mechanik).

### Ablauf (State Machine eines Posts)

```
A: POST /api/posts  (prompt + Foto)      ──►  Status = AwaitingPartner
                                              (A sieht nur seine Hälfte)
B: POST /api/posts/{id}/complete (Foto)  ──►  Status = Revealed
                                              (beide sehen jetzt beide Hälften)
```

---

## Meilensteine (so ist der Code strukturiert)

Jeder Meilenstein hält Backend + Shared für sich kompilierbar; der Client baut,
sobald das Shared-Projekt steht.

1. **M1 – Domäne & Vertrag:** `PicMe.Shared` (`PostDto`, `PostStatus`),
   API-Entities (`Post` mit `Prompt`, Initiator-/Partner-Hälfte, `RevealedAt`).
2. **M2 – Zentrale Regel:** `EndpointHelpers.ToDto` mit der Reveal-Sperre.
3. **M3 – Backend-Lifecycle:** Auth, Pairing (`DuoEndpoints`), `PostEndpoints`
   (start/complete/list/detail), `PromptEndpoints`.
4. **M4 – Client-Grundgerüst:** Auth + Pairing, Shell-Navigation, `ApiService`.
5. **M5 – Client-Kern:** `NewPostPage` (Prompt + versiegeln), `PostDetailPage`
   (blind ergänzen / Reveal), `PostsPage` (private Liste).
6. **M6 – Store-Konfiguration & README** (dieses Dokument).

> **Hinweis zur Build-Verifikation:** Diese Entwicklungsumgebung hat kein
> .NET SDK, daher wurde nicht kompiliert. Der Code folgt durchgängig den
> Standard-Mustern von MAUI/ASP.NET Core. Führe lokal `dotnet build` aus und
> melde etwaige Meldungen – siehe unten.

---

## Voraussetzungen

- [.NET SDK 9.0+](https://dotnet.microsoft.com/download)
- MAUI-Workload: `dotnet workload install maui`
- Android SDK + Emulator (Visual Studio 2022 mit „.NET Multi-platform App UI development" oder Android Studio)
- Für iOS zusätzlich ein **Mac mit Xcode** (Apple-Vorgabe, auch für den Store)

Prüfen, dass alles kompiliert:

```bash
dotnet build PicMe.sln
```

---

## Lokal testen (Windows, Android-Emulator)

Du brauchst **zwei** Dinge parallel: Backend + App.

### 1. Backend starten

```bash
cd src/PicMe.Api
dotnet run
```

- API: `http://localhost:5088`  •  Swagger-Test-UI: `http://localhost:5088/swagger`
- Beim ersten Start wird die SQLite-DB `picme.db` automatisch angelegt.
- Der Android-Emulator erreicht den Windows-Host über `10.0.2.2` – so in
  `src/PicMe.App/Config/ApiConfig.cs` hinterlegt. Cleartext-HTTP ist für die
  Entwicklung in `AndroidManifest.xml` (und iOS-`Info.plist`) freigeschaltet.

### 2. App starten

In Visual Studio: `PicMe.App` als Startprojekt, Android-Emulator als Ziel, F5.
Oder per CLI:

```bash
cd src/PicMe.App
dotnet build -t:Run -f net9.0-android
```

### 3. Den „nur zu zweit"-Loop durchspielen

Da es zwei Personen braucht, simulierst du beide Seiten (zweiter Emulator –
oder abmelden und ein zweites Konto):

1. **A** registrieren → Kopplungsseite → „Einladungscode erzeugen" → Code merken.
2. **B** registrieren → Code eingeben → „Beitreten". Jetzt seid ihr ein Duo.
3. **A**: „Hälfte starten" → Prompt wählen, Foto machen, **Versiegeln & senden**.
   → A sieht *nur* die eigene Hälfte, Status „wartet".
4. **B**: Post öffnen → sieht **nur den Prompt**, *nicht* As Foto (blind) →
   Foto machen → **Versiegeln & enthüllen**.
5. Ab jetzt sehen **beide** das zusammengesetzte Ganze. ✅

> Prüfen, dass die Regel hält: Solange der Post `AwaitingPartner` ist, liefert
> `GET /api/posts/{id}` (auch in Swagger, mit Bs Token) **keine** `partnerPhotoUrl`.
> Erst nach `complete` ist sie gesetzt.

---

## API-Überblick

| Methode | Pfad | Auth | Zweck |
|---|---|---|---|
| POST | `/api/auth/register` | – | Konto anlegen, Token |
| POST | `/api/auth/login` | – | Login, Token |
| GET | `/api/me` | ✔ | Profil + Partner-Status |
| POST | `/api/invites` | ✔ | Einladungscode erzeugen |
| POST | `/api/invites/accept` | ✔ | Code einlösen → Duo |
| GET | `/api/duo` | ✔ | aktuelles Duo |
| GET | `/api/prompts` | ✔ | Prompt-Vorschläge |
| GET | `/api/posts` | ✔ | private Liste (Partner-Hälften vor Reveal ausgeblendet) |
| GET | `/api/posts/{id}` | ✔ | einzelner Post (dito) |
| POST | `/api/posts` | ✔ | A startet + versiegelt (multipart: `prompt`, `photo`, `caption`) |
| POST | `/api/posts/{id}/complete` | ✔ | B ergänzt blind + Reveal (multipart: `photo`, `caption`) |
| GET | `/api/notifications` | ✔ | eigene Benachrichtigungen (neueste zuerst) |
| GET | `/api/notifications/unread-count` | ✔ | Anzahl ungelesener (Badge) |
| POST | `/api/notifications/{id}/read` | ✔ | eine als gelesen markieren |
| POST | `/api/notifications/read-all` | ✔ | alle als gelesen markieren |
| POST | `/api/devices` | ✔ | Geräte-Token registrieren (`platform`, `token`) |
| DELETE | `/api/devices/{token}` | ✔ | Geräte-Token abmelden |

---

## Benachrichtigungen

Zwei Ereignisse lösen eine Benachrichtigung an **genau eine** Person aus:

- **A startet** → **B** erhält „Eine Hälfte wartet auf dich".
- **B ergänzt (Reveal)** → **A** erhält „Euer Post ist enthüllt".

Diese Events entstehen serverseitig in `PostEndpoints` (Tabelle `Notifications`).
Der Client (`NotificationCoordinator`) **pollt** sie – beim Öffnen der Post-Liste
und der Benachrichtigungs-Seite – und:

1. zeigt für jede neue ungelesene Benachrichtigung eine **OS-Benachrichtigung**
   (via `Plugin.LocalNotification`); Antippen öffnet den passenden Post,
2. führt ein **In-App-Center** (Glocken-Icon mit Ungelesen-Badge, eigene Seite),
3. merkt sich bereits angezeigte IDs (`Preferences`), damit nichts doppelt kommt.

**Testen im Emulator:** Mit zwei Konten arbeiten. Wenn A einen Post startet und
du danach als B die Liste öffnest (bzw. Pull-to-Refresh), erscheint die
OS-Benachrichtigung und das Badge. Umgekehrt beim Reveal für A. Auf Android 13+
fragt die App beim ersten Mal die Benachrichtigungs-Berechtigung ab.

> **Grenze:** Lokale Benachrichtigungen erscheinen nur, während die App im
> Vordergrund pollt. Für Push bei **geschlossener App** siehe den nächsten
> Abschnitt – der Versand ist serverseitig bereits eingebaut.

---

## Echtes Push über den eigenen Server (APNs direkt + FCM v1)

Der Versand läuft **komplett über dein Backend** – kein Firebase-SDK, kein
Firebase-Hosting. Nur die unvermeidliche letzte Zustellung geht über Apple
(APNs) bzw. Google (FCM).

**Was schon drin ist**

- Tabelle `DeviceTokens` + Endpoints `POST/DELETE /api/devices`.
- `PushService` lädt bei „start"/„reveal" die Tokens der betroffenen Person und
  sendet:
  - **iOS → APNs direkt** (`Push/ApnsSender.cs`): HTTP/2, JWT **ES256** signiert
    mit deinem `.p8`-Key. **Kein Firebase.**
  - **Android → FCM HTTP v1** (`Push/FcmSender.cs`): Service-Account → JWT
    **RS256** → OAuth2-Access-Token → FCM-Aufruf. **Ohne Firebase-SDK**, nur HTTP.
- Alles hinter `appsettings` → `Push`. Solange `Enabled=false` (Default) oder
  Schlüssel fehlen, ist der Versand ein **No-Op** – die App baut und läuft ohne Keys.

**Aktivieren (`src/PicMe.Api/appsettings.json`)**

```jsonc
"Push": {
  "Enabled": true,
  "Apns": {
    "Enabled": true,
    "KeyPath": "/pfad/zu/AuthKey_XXXX.p8",  // Apple .p8
    "KeyId": "XXXXXXXXXX",
    "TeamId": "YYYYYYYYYY",
    "BundleId": "com.domee18.picme",
    "UseSandbox": true                       // Debug-Builds = true, Release = false
  },
  "Fcm": {
    "Enabled": true,
    "ServiceAccountPath": "/pfad/zu/service-account.json"  // Firebase-Konsole
  }
}
```

> Die Schlüssel gehören **nicht** ins Repo. Lokal per Datei/Umgebungsvariablen,
> in Produktion über einen Secret Store.

**Der letzte, key-abhängige Schritt (Client-Token abrufen)**

Damit ein Gerät Push empfängt, muss es sein Token registrieren
(`ApiService.RegisterDeviceAsync("android"/"ios", token)` ist bereits da). Das
**native Token** zu bekommen, ist plattformspezifisch und braucht deine Projekt-
Dateien – daher hier bewusst noch nicht verdrahtet (würde ohne diese Dateien den
Build brechen):

- **Android (FCM):** Firebase-Projekt anlegen, `google-services.json` ins
  Android-Projekt legen, Firebase-Messaging-Client einbinden (z. B.
  `Plugin.Firebase` oder `Xamarin.Firebase.Messaging`), Token via
  `FirebaseMessaging.GetToken()` holen → `RegisterDeviceAsync("android", token)`.
- **iOS (APNs):** Push-Notifications-Capability + Entitlement aktivieren, in
  `AppDelegate` `RegisteredForRemoteNotifications` implementieren, das
  Device-Token dort → `RegisterDeviceAsync("ios", token)`.

Sobald das Token registriert ist, sendet dein Server bei „start"/„reveal"
automatisch – auch bei geschlossener App.

---

## Weg zu App Store / Google Play

Der Code ist release-fähig strukturiert; für die Einreichung fehlen Schritte, die
eigene Accounts/Infrastruktur brauchen:

1. **Backend hosten.** `localhost` gilt nur für die Entwicklung. Backend deployen
   (z. B. Azure App Service/Container), SQLite gegen eine Server-DB tauschen
   (PostgreSQL/SQL Server), in `ApiConfig.cs` die **HTTPS**-Produktions-URL
   setzen und die Cleartext-/ATS-Ausnahmen entfernen. Fotos statt lokalem
   Dateisystem in einen Objektspeicher (z. B. Azure Blob/S3) auslagern.
2. **Signaturen & Konten.** iOS: Apple Developer Program (99 $/Jahr), Bundle-ID,
   Provisioning, Build/Upload via Mac + Xcode. Android: Google Play Console
   (einmalig 25 $), signiertes `.aab`.
3. **App-Icons/Splash** durch finale Grafiken ersetzen (`Resources/AppIcon`, `Resources/Splash`).
4. **Fonts ergänzen** (siehe `src/PicMe.App/Resources/Fonts/README.md`).
5. **Datenschutz.** Kamera-/Foto-Zugriff ist begründet; für den Store zusätzlich
   Datenschutzerklärung + Datennutzungsangaben hinterlegen.

> **Sicherheit:** Der JWT-Schlüssel in `appsettings.json` ist ein Dev-Platzhalter
> und muss vor echtem Einsatz durch ein Secret ersetzt werden
> (Umgebungsvariable/Secret Store).

---

## Bewusste Grenzen

- Benachrichtigungen laufen über Polling + lokale OS-Benachrichtigungen (siehe
  Abschnitt „Benachrichtigungen"); echtes Hintergrund-Push (FCM/APNs) ist die
  vorgesehene Erweiterung, aber noch nicht angebunden.
- Kein Zeitfenster/Ablauf – der Kern ist Seal + Blind + Reveal.
- Ein Duo ist bewusst auf **eine** Partner:in ausgelegt.
