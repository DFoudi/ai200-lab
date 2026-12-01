# Jour 9 : déployer des applications sur Azure Kubernetes Service (AKS)

> Parcours MS Learn 3 : **Déployer et surveiller des applications sur Azure Kubernetes Service**
> https://learn.microsoft.com/fr-fr/training/paths/deploy-monitor-apps-azure-kubernetes-service/
> Module 1 : **Déployer des applications sur Azure Kubernetes Service**
> https://learn.microsoft.com/fr-fr/training/modules/deploy-apps-azure-kubernetes-service/
> Unités : 1. Présentation · 2. Créer des manifestes de déploiement Kubernetes · 3. Exposer des applications dans AKS ·
> 4. Déployer des applications sur AKS · 5. Exercice - Déployer une API d'inférence IA sur AKS · 6. Évaluation du module · 7. Résumé
> (Modules suivants du parcours : Configurer des applications sur AKS · Surveiller et dépanner des applications sur AKS)

Objectifs du module : écrire des **manifestes** Kubernetes (Deployment, Service), **déployer** et **exposer** une application sur AKS, vérifier le résultat.

Équivalent C# de l'exercice MS Learn (unité 5, client Python + modèle Microsoft Foundry) :
- `inference-api` : API C# d'**inférence factice** (pas de modèle Foundry, pour ne rien payer de plus) avec `/health` (vivant), `/ready` (prêt) et `POST /predict` ; image construite dans l'ACR existant ;
- `k8s/deployment.yaml` et `k8s/service.yaml` : 2 réplicas, **sondes** liveness/readiness, **requests/limits** CPU-mémoire, Service **LoadBalancer** ;
- `inference-client` : client console C# (vérification d'intégrité, préparation, requêtes d'inférence).

Règles de la séance :
- Je tape toutes les commandes `az`, `kubectl` et `git push` ; le guide explique chaque paramètre et vérifie sur Microsoft Learn (lien fourni).
- Théorie de chaque unité en clair et en petits morceaux avant la pratique.
- **Coûts vérifiés AVANT de créer** (API publique prices.azure.com, francecentral, EUR) et **cluster supprimé le soir même**.
- ~5 commits par séance complète, messages sans accents.

## Coût prévu (vérifié le 01/12/2026)

| Élément | Prix |
|---|---|
| Plan de contrôle AKS niveau **Free** | gratuit (une ligne « FreeTierInfrastructureCost » à 0,046 €/h existe dans l'API : à surveiller) |
| 1 nœud **Standard_B2als_v2** (2 vCPU, 4 Gio) | 0,039 €/h |
| Adresse IP publique + équilibreur de charge du Service | quelques centimes par heure |
| **Total estimé** | **≈ 0,10 à 0,15 €/h → ≈ 0,20 € pour la séance 2** |

À ne PAS faire : niveau Standard/Premium (0,09 à 0,55 €/h), AKS Automatic, plusieurs nœuds, garder le cluster entre deux séances.

## Séance 1 : théorie, code et manifestes (≈ 40 min, 0 € de cluster)

| # | Étape | Durée |
|---|---|---|
| 1.1 | Théorie unités 1 à 3 en clair : cluster, **nœud**, **pod**, **Deployment** (nombre de réplicas voulu, mise à jour progressive), **Service** (ClusterIP / LoadBalancer), manifeste YAML, `requests`/`limits`, sondes liveness/readiness ; comparaison avec Container Apps (jours 5 à 7) | 15 min |
| 1.2 | `inference-api` (C#) + Dockerfile, test en local, `az acr build` (tag unique) + commit | 12 min |
| 1.3 | Manifestes `deployment.yaml` et `service.yaml` expliqués ligne par ligne + commit | 10 min |
| 1.4 | Commit du plan / notes | 3 min |

## Séance 2 : cluster, déploiement, test, SUPPRESSION (≈ 60 min, ≈ 0,20 €)

| # | Étape | Durée |
|---|---|---|
| 2.1 | Prérequis : `kubectl` (`az aks install-cli`), fournisseur `Microsoft.ContainerService` enregistré | 5 min |
| 2.2 | `rg-ai200-jour09` + `az aks create` : niveau Free, **1 nœud B2als_v2**, `--attach-acr acrai200david` (attribue AcrPull à l'identité kubelet **sur l'ACR**) — théorie unité 4 pendant l'attente | 12 min |
| 2.3 | `az aks get-credentials`, `kubectl get nodes` | 3 min |
| 2.4 | `kubectl apply -f k8s/`, `kubectl get deployments,pods,services`, `kubectl describe`, `kubectl logs` | 10 min |
| 2.5 | Test : adresse `EXTERNAL-IP` du Service + `inference-client` (C#) | 8 min |
| 2.6 | Mise à l'échelle (`kubectl scale`) et mise à jour progressive (`kubectl set image` / `rollout status` / `rollout undo`) | 8 min |
| 2.7 | **Nettoyage** : `az aks update --detach-acr` (supprime l'attribution AcrPull sur l'ACR), `az group delete` (supprime aussi le groupe `MC_…` des nœuds), vérification `az group list` | 8 min |
| 2.8 | `commands.sh`, commit et push | 6 min |

## Séance 3 : fin du jour 9 (≈ 20 min)

| # | Étape | Durée |
|---|---|---|
| 3.1 | Section « Jour 9 » de NOTES.md (5 points clés, pièges, coûts) + ligne du README | 7 min |
| 3.2 | Quiz : 3 questions (Deployment vs pod, types de Service, sondes et ressources) + évaluation du module (unité 6) | 10 min |
| 3.3 | Commit et push final | 3 min |

**Total ≈ 2 h, en 3 séances.**
