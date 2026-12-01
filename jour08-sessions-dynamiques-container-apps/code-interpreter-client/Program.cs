// Client d'un pool de sessions de type INTERPRÉTEUR DE CODE (PythonLTS) : équivalent C# de l'exercice
// MS Learn (unité 6, en Flask). Joue le rôle du BACK-END d'un agent d'IA qui fait exécuter du code
// Python "généré par un LLM" dans une session isolée, sans accès Internet (EgressDisabled).
//
// Authentification : jeton Microsoft Entra, audience https://dynamicsessions.io (AzureCliCredential = "az login").
// Mon compte doit avoir le rôle "Azure ContainerApps Session Executor" sur le pool. Le jeton n'est JAMAIS affiché.
//
// Utilisation (adresse du pool dans CODE_POOL_ENDPOINT = properties.poolManagementEndpoint) :
//   dotnet run -- exec <identifier> "<code python>"     -> POST   /executions          (exécution synchrone)
//   dotnet run -- envoyer <identifier> <fichier local>  -> POST   /files               (rangé dans /mnt/data)
//   dotnet run -- fichiers <identifier>                 -> GET    /files
//   dotnet run -- telecharger <identifier> <nom>        -> GET    /files/<nom>/content (enregistré dans telechargements/)
//   dotnet run -- supprimer <identifier>                -> DELETE /session             (fin explicite de la session)
//
// Unité 4 : https://learn.microsoft.com/fr-fr/training/modules/dynamic-sessions-azure-container-apps/4-execute-code-exchange-files
// Unité 5 : https://learn.microsoft.com/fr-fr/training/modules/dynamic-sessions-azure-container-apps/5-manage-lifecycle-failures
// Versions d'API reprises du module (préversions : elles peuvent changer, d'où les constantes).

using System.Net.Http.Headers;
using System.Net.Http.Json;
using Azure.Core;
using Azure.Identity;

const string DataApiVersion = "2025-10-02-preview";     // /executions et /files (unité 4)
const string SessionApiVersion = "2025-02-02-preview";  // /session (unité 5)

var endpoint = Environment.GetEnvironmentVariable("CODE_POOL_ENDPOINT")?.TrimEnd('/');
if (string.IsNullOrWhiteSpace(endpoint) || args.Length < 2)
{
    Console.WriteLine("Définir CODE_POOL_ENDPOINT puis : dotnet run -- exec|envoyer|fichiers|telecharger|supprimer <identifier> [...]");
    return 1;
}

var command = args[0];
var identifier = Uri.EscapeDataString(args[1]);
string Arg(int i) => args.Length > i ? args[i] : throw new ArgumentException($"Argument {i} manquant pour '{command}'.");

// Délai explicite (unité 5) : un délai côté client n'arrête pas forcément l'exécution côté session
using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(60) };

var credential = new AzureCliCredential();
AccessToken token = await credential.GetTokenAsync(new TokenRequestContext(["https://dynamicsessions.io/.default"]));
http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.Token);

string Url(string path, string apiVersion) => $"{endpoint}/{path}?api-version={apiVersion}&identifier={identifier}";

HttpResponseMessage response;
switch (command)
{
    case "exec":
        // Exécution synchrone de code Python fourni "en ligne".
        // 1re version avec une enveloppe { "properties": { ... } } -> 400 SessionPropertiesMissing
        // ("The required properties 'code' were not provided") : avec cette version d'API, les champs sont au 1er niveau.
        response = await http.PostAsJsonAsync(Url("executions", DataApiVersion), new
        {
            codeInputType = "inline", executionType = "synchronous", code = Arg(2)
        });
        break;

    case "envoyer":
        // Envoi multipart (champ "file") : le fichier arrive dans /mnt/data de la session
        var localPath = Arg(2);
        using (var form = new MultipartFormDataContent())
        {
            var file = new ByteArrayContent(await File.ReadAllBytesAsync(localPath));
            file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
            form.Add(file, "file", Path.GetFileName(localPath));
            response = await http.PostAsync(Url("files", DataApiVersion), form);
        }
        break;

    case "fichiers":
        response = await http.GetAsync(Url("files", DataApiVersion));
        break;

    case "telecharger":
        // Unité 4 : valider le nom AVANT d'écrire en local (pas de "..\" ni de chemin : traversée de répertoire)
        var name = Arg(2);
        if (name != Path.GetFileName(name) || name.Contains(".."))
        {
            Console.WriteLine($"Nom de fichier refusé : {name}");
            return 1;
        }
        response = await http.GetAsync(Url($"files/{Uri.EscapeDataString(name)}/content", DataApiVersion));
        if (response.IsSuccessStatusCode)
        {
            Directory.CreateDirectory("telechargements");
            var target = Path.Combine("telechargements", name);
            await File.WriteAllBytesAsync(target, await response.Content.ReadAsByteArrayAsync());
            Console.WriteLine($"HTTP {(int)response.StatusCode} : enregistré dans {target}");
            return 0;
        }
        break;

    case "supprimer":
        // Succès attendu : 204 No Content
        response = await http.DeleteAsync(Url("session", SessionApiVersion));
        break;

    default:
        Console.WriteLine($"Commande inconnue : {command}");
        return 1;
}

Console.WriteLine($"HTTP {(int)response.StatusCode} {response.StatusCode}");
Console.WriteLine(await response.Content.ReadAsStringAsync());

// Unité 5 : un HTTP 200 ne suffit pas. L'erreur Python (exception, délai dépassé) est DANS le corps de la réponse :
// il faut lire le résultat de l'exécution, pas seulement le code HTTP.
return response.IsSuccessStatusCode ? 0 : 1;
