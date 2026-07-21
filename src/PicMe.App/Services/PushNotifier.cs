using PicMe.Shared;
using Plugin.LocalNotification;

namespace PicMe.Services;

/// <summary>
/// Dünner Wrapper um lokale OS-Benachrichtigungen (Plugin.LocalNotification).
/// Zeigt Benachrichtigungen an, während die App im Vordergrund pollt.
/// (Für Push bei geschlossener App später FCM/APNs anbinden – siehe PICME.md.)
/// </summary>
public class PushNotifier
{
    public async Task<bool> RequestPermissionAsync()
    {
        try
        {
            return await LocalNotificationCenter.Current.RequestNotificationPermission();
        }
        catch
        {
            return false;
        }
    }

    public async Task ShowAsync(NotificationDto notification)
    {
        var title = notification.Type == NotificationType.PartnerWaiting
            ? "Eine Hälfte wartet auf dich"
            : "Enthüllt 💜";

        var request = new NotificationRequest
        {
            NotificationId = Math.Abs(notification.Id.GetHashCode()),
            Title = title,
            Description = notification.Message,
            ReturningData = notification.PostId
        };

        try
        {
            await LocalNotificationCenter.Current.Show(request);
        }
        catch
        {
            // OS-Benachrichtigung fehlgeschlagen (z. B. Berechtigung fehlt) –
            // das In-App-Center zeigt den Eintrag trotzdem an.
        }
    }
}
