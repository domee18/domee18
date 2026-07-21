using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Storage;
using PicMe.ViewModels;
using Plugin.LocalNotification;

namespace PicMe.Services;

/// <summary>
/// Holt Benachrichtigungen vom Backend (Polling), zeigt für neue ungelesene
/// eine OS-Benachrichtigung an und liefert die Zahl ungelesener Einträge fürs Badge.
/// Beim Antippen einer OS-Benachrichtigung wird zum passenden Post navigiert.
/// </summary>
public class NotificationCoordinator
{
    private const string DeliveredKey = "picme_delivered_notifications";
    private const int MaxRemembered = 200;

    private readonly ApiService _api;
    private readonly PushNotifier _push;
    private bool _permissionRequested;

    public NotificationCoordinator(ApiService api, PushNotifier push)
    {
        _api = api;
        _push = push;

        // Antippen einer OS-Benachrichtigung -> zum passenden Post navigieren.
        // Lambda, damit der konkrete EventArgs-Typ nicht explizit benannt werden muss.
        LocalNotificationCenter.Current.NotificationActionTapped += e =>
        {
            var postId = e.Request?.ReturningData;
            if (string.IsNullOrEmpty(postId))
                return;

            MainThread.BeginInvokeOnMainThread(async () =>
            {
                try
                {
                    await Shell.Current.GoToAsync($"{Routes.Post}?id={postId}");
                }
                catch
                {
                    // App war evtl. noch nicht bereit – Antippen öffnet dann nur die App.
                }
            });
        };
    }

    public async Task EnsurePermissionAsync()
    {
        if (_permissionRequested)
            return;
        _permissionRequested = true;
        await _push.RequestPermissionAsync();
    }

    /// <summary>Pollt Benachrichtigungen, zeigt neue an und gibt die Zahl ungelesener zurück.</summary>
    public async Task<int> SyncAsync()
    {
        try
        {
            var items = await _api.GetNotificationsAsync();
            var delivered = LoadDelivered();

            foreach (var n in items)
            {
                if (n.IsRead || delivered.Contains(n.Id))
                    continue;

                await _push.ShowAsync(n);
                delivered.Add(n.Id);
            }

            SaveDelivered(delivered, items.Select(i => i.Id));
            return items.Count(n => !n.IsRead);
        }
        catch
        {
            return 0;
        }
    }

    private static HashSet<string> LoadDelivered()
    {
        var raw = Preferences.Default.Get(DeliveredKey, string.Empty);
        return string.IsNullOrEmpty(raw)
            ? new HashSet<string>()
            : new HashSet<string>(raw.Split(',', StringSplitOptions.RemoveEmptyEntries));
    }

    private static void SaveDelivered(HashSet<string> delivered, IEnumerable<string> stillRelevant)
    {
        // Nur zuletzt relevante IDs behalten, damit der Speicher nicht wächst.
        var keep = delivered
            .Intersect(stillRelevant)
            .Take(MaxRemembered);
        Preferences.Default.Set(DeliveredKey, string.Join(',', keep));
    }
}
