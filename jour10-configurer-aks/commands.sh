#!/usr/bin/env bash
# =============================================================================
# Jour 10 : configurer des applications sur Azure Kubernetes Service (parcours 3, module 2)
# ConfigMap (variables d'environnement + fichier monté), Secret, PersistentVolumeClaim.
# Terminal : Windows PowerShell, depuis C:\Dev\ai200-lab
# Ce fichier est un aide-mémoire : ne pas l'exécuter d'un bloc.
# Module : https://learn.microsoft.com/fr-fr/training/modules/configure-apps-azure-kubernetes-service/
# =============================================================================

# -----------------------------------------------------------------------------
# 1. Image de l'API (config-api/, C#, port 8080, /health /config /predict /logs) — 4 décembre 2026
# -----------------------------------------------------------------------------
az acr build --registry acrai200david --image "config-api:{{.Run.ID}}" jour10-configurer-aks/config-api
#   -> Run ID: dde  => acrai200david.azurecr.io/config-api:dde (tag à utiliser dans k8s/deployment.yaml)

# -----------------------------------------------------------------------------
# 2. Liste de contrôle AVANT le cluster — 12 décembre 2026
# -----------------------------------------------------------------------------
#   Prix vérifiés (prices.azure.com, francecentral, EUR) : nœud D2als_v7 0,086 €/h ; IP publique 0,0046 €/h ;
#   disque SSD Standard E1 (PVC 1 Gio) 0,30 €/mois ; plan de contrôle Free 0 €  => ≈ 0,09 €/h
#   Fournisseur Microsoft.ContainerService : déjà enregistré (jour 9)
az vm list-usage --location francecentral --query '[?contains(name.localizedValue, `Dalsv7`)].{famille:name.localizedValue, utilise:currentValue, limite:limit}' --output table
#   -> Standard Dalsv7 Family vCPUs : 0 / 10  (1 nœud D2als_v7 = 2 vCPU)
#   Tailles existantes de la famille : D2, D4, D8, D16… (pas de D3)
az vm list-sizes --location francecentral --query '[?contains(name, `als_v7`)].{taille:name, vCPU:numberOfCores, memoireMo:memoryInMB}' --output table

# -----------------------------------------------------------------------------
# 3. Cluster AKS (même configuration que le jour 9) : ≈ 7 min
# -----------------------------------------------------------------------------
az group create --name rg-ai200-jour10 --location francecentral --query properties.provisioningState
az aks create --resource-group rg-ai200-jour10 --name aks-ai200-jour10 --location francecentral --tier free --node-count 1 --node-vm-size Standard_D2als_v7 --node-osdisk-size 30 --attach-acr acrai200david --generate-ssh-keys --query provisioningState
#   étapes vues : ProvisioningNetworkResources -> ReconcilingAddons -> "AAD role propagation" (AcrPull) -> Succeeded
az aks get-credentials --resource-group rg-ai200-jour10 --name aks-ai200-jour10
kubectl get nodes                                             # 1 nœud Ready (une ligne par nœud)
az aks show --resource-group rg-ai200-jour10 --name aks-ai200-jour10 --query "agentPoolProfiles[].{pool:name, noeuds:count, taille:vmSize}" --output table

# -----------------------------------------------------------------------------
# 4. Secret (valeur FACTICE, jamais dans le dépôt) puis manifestes
# -----------------------------------------------------------------------------
$env:API_KEY_TEST = "cle-factice-jour10"
kubectl create secret generic app-secrets --from-literal=API_KEY=$env:API_KEY_TEST   # AVANT le apply (sinon CreateContainerConfigError)
kubectl apply -f jour10-configurer-aks/k8s/
kubectl get secret,configmap,deployment,pvc,service
#   secret Opaque (1 clé) ; configmap 3 clés ; deployment 1/1 ; pvc Bound (disque Azure pvc-…, 1Gi, RWO, managed-csi) ; EXTERNAL-IP
dotnet run --project jour10-configurer-aks/config-client -- http://<EXTERNAL-IP> 2
#   -> variables Information / sentiment-v1, fichier {"seuilConfiance": 0.7}, clé présente (masquée),
#      401 sans clé, 200 avec la clé, 2 lignes dans /app/data/requests.log (fsGroup 1654 OK)

# -----------------------------------------------------------------------------
# 5. Modifier le ConfigMap : fichier mis à jour seul, variable figée jusqu'au redémarrage
# -----------------------------------------------------------------------------
#   Dans k8s/configmap.yaml : LOG_LEVEL "Information" -> "Debug" et seuilConfiance 0.7 -> 0.9 (remis à l'état initial ensuite)
kubectl apply -f jour10-configurer-aks/k8s/configmap.yaml     # configmap/app-settings configured
Invoke-RestMethod http://<EXTERNAL-IP>/config | ConvertTo-Json
#   après ~1 min, MÊME pod : fichier = 0.9 (mis à jour automatiquement), logLevel = Information (figé)
kubectl rollout restart deployment/config-api                 # nouveau pod -> relit les variables
kubectl rollout status deployment/config-api
Invoke-RestMethod http://<EXTERNAL-IP>/config | ConvertTo-Json   # nouveau pod, logLevel = Debug
Invoke-RestMethod http://<EXTERNAL-IP>/logs | ConvertTo-Json     # toujours les 2 lignes de l'ANCIEN pod : le disque a survécu

# -----------------------------------------------------------------------------
# 6. Nettoyage LE SOIR MÊME (cluster ≈ 1 h de 20h51 à ~21h50, ≈ 0,10 €)
# -----------------------------------------------------------------------------
$kubeletId = az aks show --resource-group rg-ai200-jour10 --name aks-ai200-jour10 --query identityProfile.kubeletidentity.objectId --output tsv
$registryId = az acr show --name acrai200david --query id --output tsv
az role assignment delete --assignee $kubeletId --role AcrPull --scope $registryId   # AVANT le group delete (sinon plus de $kubeletId)
az group delete --name rg-ai200-jour10 --yes --no-wait                               # supprime aussi MC_… (VM, disque du PVC, IP)
az role assignment list --scope $registryId --query "[].{role:roleDefinitionName, principal:principalId}" --output table   # vide
az group list --query "[].{nom:name, etat:properties.provisioningState}" --output table   # rg-ai200-jour10 + MC_… : Deleting
