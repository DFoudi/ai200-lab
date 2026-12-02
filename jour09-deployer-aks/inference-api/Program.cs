// API d'inférence FACTICE déployée sur AKS (jour 9) : équivalent C# de l'API FastAPI de l'exercice MS Learn.
// Pas de vrai modèle (aucun coût Microsoft Foundry) : un "modèle" de sentiment par mots-clés.
//
//   GET  /health  -> sonde LIVENESS  : le processus est-il vivant ?            (sinon Kubernetes redémarre le pod)
//   GET  /ready   -> sonde READINESS : le modèle est-il chargé, prêt à servir ? (sinon le Service n'envoie pas de trafic)
//   POST /predict -> inférence : {"texte": "..."} -> {"sentiment": "...", "confiance": ..., "pod": "..."}
//
// "pod" = nom de la machine = nom du pod Kubernetes : permet de VOIR la répartition des requêtes entre les réplicas.

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

var podName = Environment.MachineName;
var version = builder.Configuration["APP_VERSION"] ?? "v1";   // variable d'environnement du manifeste (env:)
var startedAt = DateTimeOffset.UtcNow;
var modelLoadingTime = TimeSpan.FromSeconds(10);                // simule le chargement d'un modèle en mémoire

bool ModelReady() => DateTimeOffset.UtcNow - startedAt >= modelLoadingTime;

app.MapGet("/", () => Results.Ok(new { service = "inference-api", version, pod = podName, pret = ModelReady() }));

app.MapGet("/health", () => Results.Ok(new { statut = "vivant" }));

app.MapGet("/ready", () => ModelReady()
    ? Results.Ok(new { statut = "pret" })
    : Results.Json(new { statut = "chargement du modele" }, statusCode: StatusCodes.Status503ServiceUnavailable));

string[] positiveWords = ["genial", "génial", "super", "excellent", "parfait", "bien", "adore"];
string[] negativeWords = ["nul", "mauvais", "horrible", "decu", "déçu", "lent", "deteste", "déteste"];

app.MapPost("/predict", (PredictRequest request) =>
{
    if (!ModelReady())
        return Results.Json(new { erreur = "Modele en cours de chargement" }, statusCode: StatusCodes.Status503ServiceUnavailable);
    if (string.IsNullOrWhiteSpace(request.Texte))
        return Results.BadRequest(new { erreur = "Le champ 'texte' est obligatoire." });

    var text = request.Texte.ToLowerInvariant();
    var positives = positiveWords.Count(text.Contains);
    var negatives = negativeWords.Count(text.Contains);

    var (sentiment, confidence) = (positives, negatives) switch
    {
        _ when positives > negatives => ("positif", 0.6 + 0.1 * Math.Min(positives, 3)),
        _ when negatives > positives => ("negatif", 0.6 + 0.1 * Math.Min(negatives, 3)),
        _ => ("neutre", 0.5)
    };

    return Results.Ok(new { texte = request.Texte, sentiment, confiance = confidence, modele = "sentiment-factice", version, pod = podName });
});

app.Run();

record PredictRequest(string Texte);
