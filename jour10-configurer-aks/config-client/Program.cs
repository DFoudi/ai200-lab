// Client de test de config-api déployée sur AKS (jour 10) : équivalent C# du client Python de l'exercice MS Learn.
//   1. /config  : ce que le pod voit (variables du ConfigMap, fichier monté, présence du Secret, journal)
//   2. /predict SANS clé API -> 401 attendu
//   3. /predict AVEC la clé  -> N prédictions, chacune écrite dans le journal persistant
//   4. /logs    : dernières lignes du journal (stocké sur le disque du PersistentVolumeClaim)
//
// La clé est lue dans la variable d'environnement API_KEY_TEST (jamais en argument, jamais dans le code).
// Utilisation (PowerShell) :
//   $env:API_KEY_TEST = "<même valeur factice que le Secret app-secrets>"
//   dotnet run --project jour10-configurer-aks/config-client -- http://<EXTERNAL-IP> [nombre=3]

using System.Net.Http.Json;
using System.Text.Json;

if (args.Length < 1)
{
    Console.WriteLine("Usage : dotnet run -- http://<EXTERNAL-IP> [nombre=3]   (cle dans $env:API_KEY_TEST)");
    return 1;
}

var apiKey = Environment.GetEnvironmentVariable("API_KEY_TEST");
if (string.IsNullOrEmpty(apiKey))
{
    Console.WriteLine("Variable d'environnement API_KEY_TEST absente.");
    return 1;
}

var count = args.Length > 1 ? int.Parse(args[1]) : 3;
using var http = new HttpClient { BaseAddress = new Uri(args[0].TrimEnd('/')), Timeout = TimeSpan.FromSeconds(10) };
var indented = new JsonSerializerOptions { WriteIndented = true };

async Task ShowJson(string title, HttpResponseMessage response)
{
    Console.WriteLine($"--- {title} -> HTTP {(int)response.StatusCode}");
    var body = await response.Content.ReadAsStringAsync();
    try { Console.WriteLine(JsonSerializer.Serialize(JsonSerializer.Deserialize<JsonElement>(body), indented)); }
    catch (JsonException) { Console.WriteLine(body); }
    Console.WriteLine();
}

// 1. Configuration vue par le pod
await ShowJson("GET /config", await http.GetAsync("/config"));

// 2. Sans clé : l'API doit refuser
await ShowJson("POST /predict SANS cle", await http.PostAsJsonAsync("/predict", new { texte = "test" }));

// 3. Avec la clé (en-tête X-Api-Key)
string[] texts = ["Ce produit est super", "Service lent et horrible", "Livraison mardi"];
for (var i = 0; i < count; i++)
{
    using var request = new HttpRequestMessage(HttpMethod.Post, "/predict")
    {
        Content = JsonContent.Create(new { texte = texts[i % texts.Length] })
    };
    request.Headers.Add("X-Api-Key", apiKey);
    await ShowJson($"POST /predict AVEC cle #{i + 1}", await http.SendAsync(request));
}

// 4. Journal persistant
await ShowJson("GET /logs", await http.GetAsync("/logs"));
return 0;
