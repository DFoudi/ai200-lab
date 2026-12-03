# Jour 10 : configurer des applications sur Azure Kubernetes Service (AKS)

> Parcours MS Learn 3 : **Déployer et surveiller des applications sur Azure Kubernetes Service**
> https://learn.microsoft.com/fr-fr/training/paths/deploy-monitor-apps-azure-kubernetes-service/
> Module 2 : **Configurer des applications sur Azure Kubernetes Service** (72 min)
> https://learn.microsoft.com/fr-fr/training/modules/configure-apps-azure-kubernetes-service/
> Unités : 1. Présentation · 2. Définir des ConfigMaps pour les paramètres d'application · 3. Implémenter des secrets pour les données sensibles ·
> 4. Attacher un stockage persistant à une application · 5. Exercice - Configurer des applications sur AKS · 6. Évaluation du module · 7. Résumé
> (Module suivant du parcours : Surveiller et dépanner des applications sur AKS)

Objectifs du module : sortir la configuration de l'image avec des **ConfigMaps** (variables d'environnement ou fichiers montés),
mettre les valeurs sensibles dans des **Secrets** (`secretKeyRef`), attacher un **stockage persistant** (PersistentVolumeClaim + StorageClass),
vérifier le tout avec `kubectl`.

Équivalent C# de l'exercice MS Learn (unité 5 : API + client Python, ConfigMap, Secret, PVC, Service LoadBalancer, journaux sur volume persistant) :
- `config-api` : API C# qui lit ses paramètres dans des **variables d'environnement** (ConfigMap), un **fichier monté** (ConfigMap en volume),
  une **clé API** (Secret, valeur factice) et **écrit un journal des requêtes** dans `/app/data` (volume persistant) ;
- `k8s/` : `configmap.yaml`, `pvc.yaml`, `deployment.yaml`, `service.yaml` ; le Secret est créé avec `kubectl create secret` (**jamais de manifeste Secret avec une valeur dans le dépôt**) ;
- `config-client` : client console C# (configuration lue, appel avec / sans clé API, lecture du journal persistant).

Règles de la séance :
- Je tape toutes les commandes `az`, `kubectl` et `git push` ; le guide explique chaque paramètre et vérifie sur Microsoft Learn (lien fourni).
- **Liste de contrôle avant le cluster** : fournisseur enregistré, quota de la famille (Dalsv7 = 10), taille autorisée pour AKS, prix vérifié (prices.azure.com), suppression prévue.
- **Cluster supprimé le soir même.** ~5 commits par jour complet, messages sans accents.

## Coût prévu (à revérifier sur prices.azure.com juste avant la séance 2)

| Élément | Prix |
|---|---|
| Plan de contrôle AKS niveau **Free** | gratuit |
| 1 nœud **Standard_D2als_v7** (même configuration qu'au jour 9, qui a fonctionné) | 0,086 €/h |
| Adresse IP publique + équilibreur de charge du Service | quelques centimes par heure |
| Disque managé du PVC (classe `managed-csi`, 1 Gio demandé) | à vérifier, quelques centimes pour la séance |
| **Total estimé** | **≈ 0,15 €/h → ≈ 0,20 € pour la séance 2** |

## Séance 1 : théorie, code et manifestes (≈ 45 min, 0 €)

| # | Étape | Durée |
|---|---|---|
| 1.1 | Théorie unités 1 à 3 en clair : **ConfigMap** (variables d'environnement vs fichier monté, mise à jour, `immutable`), **Secret** (`kubectl create secret`, `secretKeyRef`, base64 n'est pas du chiffrement, Key Vault via le pilote CSI) | 12 min |
| 1.2 | Théorie unité 4 : **PersistentVolume / PersistentVolumeClaim**, **StorageClass** (`managed-csi` = disque, `azurefile-csi` = partage), modes d'accès ReadWriteOnce / ReadWriteMany | 8 min |
| 1.3 | `config-api` (C#) + Dockerfile, test en local, `az acr build` (tag unique) + commit | 13 min |
| 1.4 | Manifestes `configmap.yaml`, `pvc.yaml`, `deployment.yaml`, `service.yaml` expliqués ligne par ligne + commit | 12 min |

## Séance 2 : cluster, configuration, persistance, SUPPRESSION (≈ 60 min, ≈ 0,20 €)

| # | Étape | Durée |
|---|---|---|
| 2.1 | Liste de contrôle (fournisseur, quota, prix) + `az group create` + `az aks create` (Free, 1 nœud D2als_v7, `--attach-acr`) | 12 min |
| 2.2 | `get-credentials`, `kubectl create secret generic` (valeur factice), `kubectl apply -f k8s/`, `get pvc,pods,services` | 8 min |
| 2.3 | Vérifications : `kubectl exec … -- printenv`, fichier monté, `describe secret` (valeurs masquées), client C# | 10 min |
| 2.4 | Modifier le ConfigMap : le **fichier** se met à jour seul, la **variable** non → `kubectl rollout restart` | 8 min |
| 2.5 | Persistance : supprimer le pod, le journal est toujours là dans le nouveau pod | 6 min |
| 2.6 | **Nettoyage** : AcrPull de l'identité kubelet, `az group delete`, vérifications | 8 min |
| 2.7 | `commands.sh`, commit et push | 8 min |

## Séance 3 : fin du jour 10 (≈ 20 min)

| # | Étape | Durée |
|---|---|---|
| 3.1 | Section « Jour 10 » de NOTES.md (5 points clés, pièges, coûts) + ligne du README | 7 min |
| 3.2 | Quiz : 3 questions + évaluation du module (unité 6) | 10 min |
| 3.3 | Commit et push final | 3 min |

**Total ≈ 2 h 05, en 3 séances.**
