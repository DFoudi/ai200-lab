// Client de test de l'API d'inférence déployée sur AKS : équivalent C# du client Python de l'exercice MS Learn.
//   1. vérification d'intégrité (/health) ; 2. préparation (/ready) ; 3. N requêtes d'inférence (/predict)
//   -> affiche le POD qui a répondu à chaque requête : on VOIT le Service répartir le trafic entre les réplicas.
//
// Utilisation : dotnet run --project jour09-deployer-aks/inference-client -- http://<EXTERNAL-IP> [nombre=10]

using System.Net.Http.Json;
using System.Text.Json;

if (args.Length < 1)
{
    Console.WriteLine("Usage : dotnet run -- http://<EXTERNAL-IP> [nombre=10]");
    return 1;
}

var baseUrl = args[0].TrimEnd('/');
var count = args.Length > 1 ? int.Parse(args[1]) : 10;
using var http = new HttpClient { BaseAddress = new Uri(baseUrl), Timeout = TimeSpan.FromSeconds(10) };

// Une NOUVELLE connexion TCP par requête : l'équilibreur répartit par CONNEXION, pas par requête.
// Sans cela, HttpClient réutilise la même connexion et toutes les requêtes arrivent sur le même pod.
http.DefaultRequestHeaders.ConnectionClose = true;

// 1. Intégrité (même point que la sonde liveness)
var health = await http.GetAsync("/health");
Console.WriteLine($"/health  -> HTTP {(int)health.StatusCode}");

// 2. Préparation (même point que la sonde readiness)
var ready = await http.GetAsync("/ready");
Console.WriteLine($"/ready   -> HTTP {(int)ready.StatusCode} {await ready.Content.ReadAsStringAsync()}");

// 3. Inférence : alternance de textes positifs / négatifs / neutres
string[] texts = ["Ce produit est super, je l'adore", "Service lent et horrible, très déçu", "La livraison est arrivée mardi"];
var podCounts = new Dictionary<string, int>();

for (var i = 0; i < count; i++)
{
    var response = await http.PostAsJsonAsync("/predict", new { texte = texts[i % texts.Length] });
    if (!response.IsSuccessStatusCode)
    {
        Console.WriteLine($"#{i + 1,2} HTTP {(int)response.StatusCode} {await response.Content.ReadAsStringAsync()}");
        continue;
    }

    var json = await response.Content.ReadFromJsonAsync<JsonElement>();
    var pod = json.GetProperty("pod").GetString() ?? "?";
    podCounts[pod] = podCounts.GetValueOrDefault(pod) + 1;
    Console.WriteLine($"#{i + 1,2} {json.GetProperty("sentiment").GetString(),-8} " +
                      $"confiance {json.GetProperty("confiance").GetDouble():0.0}  " +
                      $"version {json.GetProperty("version").GetString()}  pod {pod}");
}

Console.WriteLine();
Console.WriteLine("Répartition des requêtes par pod :");
foreach (var (pod, n) in podCounts)
    Console.WriteLine($"  {pod} : {n}");
return 0;
