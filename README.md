# ai200-lab — Labs pratiques Azure en C#/.NET

Préparation de la certification **Microsoft AI-200** (Développement de solutions cloud IA sur Azure), par la pratique.
Chaque jour = un lab complet sur Azure : une API **C# / ASP.NET Core (.NET 10)** conteneurisée, déployée, configurée, diagnostiquée, puis nettoyée.

Tout est fait en **Azure CLI**, en suivant les parcours **Microsoft Learn** du cursus AI-200.

---

## 🗂️ Les labs

| Jour | Thème | Ce qui est mis en pratique | Dossier |
|---|---|---|---|
| 1 | **Azure Container Registry** | Build d'images dans le cloud (`az acr build`), tags stables vs uniques, nettoyage d'images | [`jour01-acr`](jour01-acr) |
| 2 | **ACR Tasks** | Dockerfile multi-étapes avec **tests xUnit** (le push est bloqué si les tests échouent), task multi-étapes YAML, déclencheurs par commit et minuteur | [`jour02-acr-tasks`](jour02-acr-tasks) |
| 3 | **Azure App Service** | Conteneur Linux sur App Service, pull depuis ACR par **identité managée** (rôle AcrPull), App Settings, **références Key Vault**, journaux en direct | [`jour03-app-service`](jour03-app-service) |
| 4 | **Side-cars App Service** | Application à 2 conteneurs C# : API principale + faux modèle d'IA en side-car, communication via `localhost`, diagnostic d'une vraie panne de démarrage | [`jour04-sidecar`](jour04-sidecar) |
| 5 | **Azure Container Apps** | Environnement Consommation + Log Analytics, secrets (`secretref:`), **révisions**, déploiement **canary 80/20**, labels, bascule et désactivation | [`jour05-container-apps`](jour05-container-apps) |
| 6 | **Gérer et dépanner Container Apps** | Panne volontaire (mauvais port d'entrée), diagnostic par les **journaux système** (sonde de démarrage en échec, redémarrage en boucle), réparation, **sondes d'intégrité**, réglage CPU/RAM et réplicas min/max | [`jour06-gerer-container-apps`](jour06-gerer-container-apps) |
| 7 | **Mise à l'échelle Container Apps** | Règle **HTTP** testée par un outil de charge **C#** (`HttpClient` en parallèle, 1 → 5 réplicas), règle **KEDA** sur une file Azure Storage (20 messages → 4 réplicas, puis retour à 0), secret pour l'authentification du scaler | [`jour07-mise-a-echelle-container-apps`](jour07-mise-a-echelle-container-apps) |
| 8 | **Sessions dynamiques Container Apps** | Exécution isolée de code généré par l'IA (bacs à sable Hyper-V) : pool de **conteneurs personnalisés** avec une API **C#** et une **identité managée affectée par l'utilisateur**, pool **interpréteur de code Python** (exécution, fichiers, échecs), clients **C#** authentifiés par **Microsoft Entra** (rôle Session Executor), isolation et expiration des sessions, analyse d'un dépassement de budget | [`jour08-sessions-dynamiques-container-apps`](jour08-sessions-dynamiques-container-apps) |
| 9 | **Azure Kubernetes Service (AKS)** | API d'inférence **C#** déployée sur AKS : manifestes **Deployment** (réplicas, sondes liveness/readiness, requests/limits) et **Service LoadBalancer**, client de test **C#** (répartition entre pods), mise à l'échelle, mise à jour progressive et retour arrière, diagnostic de **quotas** de vCPU | [`jour09-deployer-aks`](jour09-deployer-aks) |
| 10 | **Configurer des applications sur AKS** | API **C#** configurée par Kubernetes : **ConfigMap** en variables d'environnement (relues après `rollout restart`) et en fichier monté (mis à jour sans redémarrage), clé API dans un **Secret** (jamais dans le dépôt), journal des requêtes sur un **disque persistant** (PersistentVolumeClaim), client de test **C#** | [`jour10-configurer-aks`](jour10-configurer-aks) |

Chaque dossier contient un `commands.sh` : toutes les commandes du lab, dans l'ordre, commentées (y compris les erreurs rencontrées et leur correction).

📝 Les points clés de chaque jour (concepts, pièges, coûts) sont résumés dans [**NOTES.md**](NOTES.md).

---

## 🧰 Technologies

- **C# / ASP.NET Core (.NET 10)** — API avec controllers, `IHttpClientFactory`, `IConfiguration`
- **xUnit** + `WebApplicationFactory` — tests d'intégration exécutés pendant le build de l'image
- **Dockerfile multi-étapes** (build / test / runtime, utilisateur non-root)
- **Azure CLI** — Container Registry, ACR Tasks, App Service, Container Apps, Key Vault, RBAC
- **Microsoft Entra ID** — identités managées, attributions de rôles (AcrPull, Key Vault Secrets User/Officer)

---

## ✅ Bonnes pratiques appliquées

- **Aucun secret dans le code ni dans les images** : variables d'environnement, références Key Vault, secrets Container Apps — uniquement des valeurs factices dans ce dépôt.
- **Identité managée plutôt que mots de passe** pour le pull d'images (pas d'utilisateur admin ACR).
- **Tags d'image uniques** (ID de run ACR) pour les déploiements, tags stables réservés aux images de base.
- **Tests avant publication** : l'image n'est poussée que si les tests passent.
- **Maîtrise des coûts** : un groupe de ressources par lab, supprimé en fin de séance (attributions de rôles orphelines et Key Vault en suppression réversible compris), prix vérifiés avant chaque création, budget à seuils multiples et alerte d'anomalie. Retour d'expérience sur un dépassement réel : [**COUTS.md**](COUTS.md).

---

## ▶️ Lancer une API en local

Prérequis : [.NET 10 SDK](https://dotnet.microsoft.com/download).

Les jours 3, 5 et 6 réutilisent l'image `monapp` du jour 2 et ne contiennent que des commandes Azure. Les autres jours contiennent du code C# (API et clients de test).

```bash
# Jour 1 : l'API, sur le port 8000 (le même que dans le conteneur)
cd jour01-acr/app
ASPNETCORE_HTTP_PORTS=8000 dotnet run          # PowerShell : $env:ASPNETCORE_HTTP_PORTS=8000; dotnet run
# puis : http://localhost:8000/health

# Jour 2 : les tests xUnit
dotnet test jour02-acr-tasks/tests/MonApp.Tests

# Jour 4 : l'API principale + le side-car, dans 2 terminaux
ASPNETCORE_HTTP_PORTS=5000 dotnet run --project jour04-sidecar/model-server   # le side-car
ASPNETCORE_HTTP_PORTS=8080 dotnet run --project jour04-sidecar/chat-api       # l'API principale
# puis : http://localhost:8080/chat?question=Bonjour

# Jour 10 : l'API configurée comme sur AKS (variables, fichier, clé factice, dossier du journal)
cd jour10-configurer-aks/config-api
# PowerShell :
$env:ASPNETCORE_HTTP_PORTS=8090; $env:LOG_LEVEL="Information"; $env:MODEL_NAME="sentiment-v1"
$env:API_KEY="cle-factice"; $env:SETTINGS_FILE="$PWD/settings.json"; $env:DATA_DIR="$PWD/data"
dotnet run
# puis, dans un 2e terminal, depuis la racine du dépôt :
$env:API_KEY_TEST="cle-factice"; dotnet run --project jour10-configurer-aks/config-client -- http://localhost:8090
```

Pour rejouer un lab sur Azure : suivre le `commands.sh` du dossier (un compte Azure et Azure CLI sont nécessaires ; les ressources sont payantes tant qu'elles existent).

---

## 📚 Ressources

- [Guide d'étude AI-200](https://learn.microsoft.com/fr-fr/credentials/certifications/resources/study-guides/ai-200)
- [Parcours : Implémenter l'hébergement d'applications conteneur sur Azure](https://learn.microsoft.com/fr-fr/training/paths/implement-container-app-hosting-azure/)
- [Documentation Azure Container Apps](https://learn.microsoft.com/fr-fr/azure/container-apps/)

---

*Projet en cours — de nouveaux labs sont ajoutés au fil de la préparation (Container Apps avancé, AKS, Cosmos DB, PostgreSQL, Redis, Functions, Service Bus, observabilité…).*
