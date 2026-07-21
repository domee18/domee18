namespace PicMe.Api.Endpoints;

public static class PromptEndpoints
{
    private static readonly string[] Prompts =
    {
        "Zeig, wo du gerade bist.",
        "Dein Blick genau jetzt.",
        "Etwas Blaues in deiner Nähe.",
        "Woran du heute denken musstest.",
        "Deine linke Hand.",
        "Das Erste, was du morgens siehst.",
        "Ein kleines Glück von heute.",
        "Der Himmel über dir.",
        "Was gerade auf deinem Tisch liegt.",
        "Deine Schuhe von oben.",
        "Etwas, das dich an uns erinnert.",
        "Deine aktuelle Stimmung als Bild."
    };

    public static void MapPromptEndpoints(this WebApplication app)
    {
        // Vorschläge für Prompts. Auth nötig, damit nur eingeloggte Nutzer zugreifen.
        app.MapGet("/api/prompts", () => Results.Ok(Prompts))
            .WithTags("Prompts")
            .RequireAuthorization();
    }
}
