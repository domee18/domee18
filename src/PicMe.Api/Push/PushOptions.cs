namespace PicMe.Api.Push;

public class PushOptions
{
    /// <summary>Globaler Hauptschalter. Solange false, wird nichts versendet.</summary>
    public bool Enabled { get; set; }

    public ApnsOptions Apns { get; set; } = new();
    public FcmOptions Fcm { get; set; } = new();
}

/// <summary>Apple Push Notification service – direkter Versand ohne Firebase.</summary>
public class ApnsOptions
{
    public bool Enabled { get; set; }

    /// <summary>Pfad zur .p8-Auth-Key-Datei aus dem Apple-Developer-Account.</summary>
    public string KeyPath { get; set; } = string.Empty;

    /// <summary>Key-ID des .p8-Schlüssels.</summary>
    public string KeyId { get; set; } = string.Empty;

    /// <summary>Apple Team-ID.</summary>
    public string TeamId { get; set; } = string.Empty;

    /// <summary>Bundle-ID der App (apns-topic).</summary>
    public string BundleId { get; set; } = "com.domee18.picme";

    /// <summary>true = Sandbox (Debug-Builds), false = Produktion.</summary>
    public bool UseSandbox { get; set; } = true;
}

/// <summary>Firebase Cloud Messaging (HTTP v1) – Versand vom eigenen Server.</summary>
public class FcmOptions
{
    public bool Enabled { get; set; }

    /// <summary>Pfad zur Service-Account-JSON aus der Firebase-Konsole.</summary>
    public string ServiceAccountPath { get; set; } = string.Empty;
}
