namespace PicMe.Config;

/// <summary>
/// Basis-Adresse des PicMe-Backends.
/// Beim lokalen Testen läuft die API auf http://localhost:5088.
/// Der Android-Emulator erreicht den Host über die Sonderadresse 10.0.2.2.
/// </summary>
public static class ApiConfig
{
#if ANDROID
    public const string BaseUrl = "http://10.0.2.2:5088";
#else
    // iOS-Simulator, Mac Catalyst und Windows erreichen den Host direkt.
    public const string BaseUrl = "http://localhost:5088";
#endif
}
