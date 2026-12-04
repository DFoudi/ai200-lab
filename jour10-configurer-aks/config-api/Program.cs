// API d'inférence FACTICE configurée par Kubernetes (jour 10) : équivalent C# de l'API de l'exercice MS Learn.
// Elle montre les 3 sources de configuration d'un pod sur AKS :
//
//   1. ConfigMap -> VARIABLES D'ENVIRONNEMENT : LOG_LEVEL, MODEL_NAME     (lues au DÉMARRAGE : figées jusqu'au redémarrage du pod)
//   2. ConfigMap -> FICHIER MONTÉ             : /app/config/settings.json (relu à CHAQUE requête : suit les modifications du ConfigMap)
//   3. Secret    -> VARIABLE D'ENVIRONNEMENT  : API_KEY                   (jamais affichée : on dit seulement si elle est présente)
//   + PersistentVolumeClaim -> dossier /app/data : journal des requêtes qui SURVIT à la suppression du pod
//
//   GET  /health  -> sonde liveness
//   GET  /config  -> ce que le pod voit de sa configuration
//   POST /predict -> inférence, exige l'en-tête X-Api-Key = API_KEY ; écrit une ligne dans le journal
//   GET  /logs    -> dernières lignes du journal persistant

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

var podName = Environment.MachineName;

// 1. Variables d'environnement : lues UNE FOIS, au démarrage du processus
var logLevel  = builder.Configuration["LOG_LEVEL"]  ?? "non defini";
var modelName = builder.Configuration["MODEL_NAME"] ?? "non defini";

// 3. Secret : la valeur reste en mémoire, on ne l'écrit jamais dans une réponse ni dans le journal
var apiKey = builder.Configuration["API_KEY"];

// 2. et +. Chemins du fichier monté et du dossier persistant (modifiables pour le test en local)
var settingsFile = builder.Configuration["SETTINGS_FILE"] ?? "/app/config/settings.json";
var dataDir      = builder.Configuration["DATA_DIR"]      ?? "/app/data";
var logFile      = Path.Combine(dataDir, "requests.log");

string ReadSettingsFile() => File.Exists(settingsFile) ? File.ReadAllText(settingsFile).Trim() : "fichier absent";

app.MapGet("/health", () => Results.Ok(new { statut = "vivant" }));

app.MapGet("/config", () => Results.Ok(new
{
    pod = podName,
    variablesEnvironnement = new { logLevel, modelName },
    fichierMonte = new { chemin = settingsFile, contenu = ReadSettingsFile() },
    secret = new { apiKey = string.IsNullOrEmpty(apiKey) ? "absente" : "presente (valeur masquee)" },
    journal = new { chemin = logFile, existe = File.Exists(logFile) }
}));

string[] positiveWords = ["super", "excellent", "parfait", "bien", "adore"];
string[] negativeWords = ["nul", "mauvais", "horrible", "lent", "decu", "déçu"];

app.MapPost("/predict", async (HttpRequest request, PredictRequest body) =>
{
    // Authentification simple par clé API (valeur venant du Secret Kubernetes)
    if (string.IsNullOrEmpty(apiKey) || request.Headers["X-Api-Key"] != apiKey)
        return Results.Json(new { erreur = "cle API absente ou invalide" }, statusCode: StatusCodes.Status401Unauthorized);

    var text = body.Texte.ToLowerInvariant();
    var score = positiveWords.Count(text.Contains) - negativeWords.Count(text.Contains);
    var sentiment = score > 0 ? "positif" : score < 0 ? "negatif" : "neutre";

    // Journal persistant : une ligne par requête (horodatage, pod, modèle, résultat)
    Directory.CreateDirectory(dataDir);
    await File.AppendAllTextAsync(logFile, $"{DateTimeOffset.UtcNow:O} pod={podName} modele={modelName} sentiment={sentiment}{Environment.NewLine}");

    return Results.Ok(new { sentiment, modele = modelName, pod = podName });
});

app.MapGet("/logs", async () =>
{
    if (!File.Exists(logFile)) return Results.Ok(new { lignes = 0, dernieres = Array.Empty<string>() });
    var lines = await File.ReadAllLinesAsync(logFile);
    return Results.Ok(new { lignes = lines.Length, dernieres = lines.TakeLast(10) });
});

app.Run();

record PredictRequest(string Texte);
