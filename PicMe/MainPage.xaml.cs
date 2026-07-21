namespace PicMe;

public partial class MainPage : ContentPage
{
	public MainPage()
	{
		InitializeComponent();
	}

	private async void OnTakePhotoClicked(object sender, EventArgs e)
	{
		if (!MediaPicker.Default.IsCaptureSupported)
		{
			await DisplayAlert("Nicht unterstützt", "Auf diesem Gerät ist keine Kamera verfügbar.", "OK");
			return;
		}

		try
		{
			FileResult? photo = await MediaPicker.Default.CapturePhotoAsync();
			await LoadPhotoAsync(photo);
		}
		catch (Exception ex)
		{
			await DisplayAlert("Fehler", $"Foto konnte nicht aufgenommen werden: {ex.Message}", "OK");
		}
	}

	private async void OnPickPhotoClicked(object sender, EventArgs e)
	{
		try
		{
			FileResult? photo = await MediaPicker.Default.PickPhotoAsync();
			await LoadPhotoAsync(photo);
		}
		catch (Exception ex)
		{
			await DisplayAlert("Fehler", $"Foto konnte nicht ausgewählt werden: {ex.Message}", "OK");
		}
	}

	private async Task LoadPhotoAsync(FileResult? photo)
	{
		if (photo is null)
		{
			// Benutzer hat den Vorgang abgebrochen.
			return;
		}

		// Kopiere das Foto in den lokalen App-Datenordner, damit es dauerhaft verfügbar ist.
		string localPath = Path.Combine(FileSystem.CacheDirectory, photo.FileName);

		await using Stream sourceStream = await photo.OpenReadAsync();
		await using FileStream localStream = File.OpenWrite(localPath);
		await sourceStream.CopyToAsync(localStream);

		SelectedImage.Source = ImageSource.FromFile(localPath);
	}
}
