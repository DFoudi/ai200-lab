#!/usr/bin/env bash
# =============================================================================
# Jour 9 : déployer des applications sur Azure Kubernetes Service (parcours 3, module 1)
# Commandes tapées le 2 décembre 2026, dans l'ordre.
# Terminal : Windows PowerShell, depuis C:\Dev\ai200-lab
# Ce fichier est un aide-mémoire : ne pas l'exécuter d'un bloc.
# Module : https://learn.microsoft.com/fr-fr/training/modules/deploy-apps-azure-kubernetes-service/
# Doc    : https://learn.microsoft.com/fr-fr/azure/aks/learn/quick-kubernetes-deploy-cli
# =============================================================================

# -----------------------------------------------------------------------------
# 1. Image de l'API d'inférence (inference-api/, C#, port 8080, /health /ready /predict)
# -----------------------------------------------------------------------------
az acr build --registry acrai200david --image "inference-api:{{.Run.ID}}" jour09-deployer-aks/inference-api
#   -> Run ID: ddd  => acrai200david.azurecr.io/inference-api:ddd (tag utilisé dans k8s/deployment.yaml)

# -----------------------------------------------------------------------------
# 2. Prérequis (liste de contrôle AVANT toute ressource : fournisseur, quota, tailles autorisées, prix)
# -----------------------------------------------------------------------------
kubectl version --client                                                     # déjà installé (sinon : az aks install-cli)
az provider show --namespace Microsoft.ContainerService --query registrationState   # "NotRegistered"
az provider register --namespace Microsoft.ContainerService --wait
#   Quotas de vCPU par famille de machines dans la région (limite en texte -> to_number)
az vm list-usage --location francecentral --query '[?to_number(limit) > `0`].{famille:name.localizedValue, utilise:currentValue, limite:limit}' --output table
#   PIÈGES rencontrés :
#   - Standard_B2als_v2 : quota famille Basv2 = 0 -> "az aks create" BLOQUÉ 1 h sur "CreatingAgentPools 0/1",
#     AUCUNE erreur dans le journal d'activité -> Ctrl+C + az group delete
#   - Standard_B2s : quota BS = 10 MAIS taille NON AUTORISÉE pour AKS sur cet abonnement (BadRequest + liste des tailles)
#   => taille dans la liste AKS ET famille avec quota >= 2 : Standard_D2als_v7 (Dalsv7 = 10), 0,086 €/h (prices.azure.com)

# -----------------------------------------------------------------------------
# 3. Cluster AKS : plan de contrôle Free (gratuit, sans SLA), 1 nœud, rattaché à l'ACR
# -----------------------------------------------------------------------------
az group create --name rg-ai200-jour09b --location francecentral --query properties.provisioningState
#   --attach-acr : attribue AcrPull à l'identité KUBELET sur l'ACR (à retirer au nettoyage)
az aks create --resource-group rg-ai200-jour09b --name aks-ai200-jour09 --location francecentral --tier free --node-count 1 --node-vm-size Standard_D2als_v7 --node-osdisk-size 30 --attach-acr acrai200david --generate-ssh-keys --query provisioningState
#   AKS crée aussi le groupe MC_rg-ai200-jour09b_aks-ai200-jour09_francecentral (VM, disque, réseau, IP publique)
az aks get-credentials --resource-group rg-ai200-jour09b --name aks-ai200-jour09   # -> C:\Users\<moi>\.kube\config
kubectl get nodes                                                                  # 1 nœud Ready (…-vmss000000)

# -----------------------------------------------------------------------------
# 4. Déploiement et vérification
# -----------------------------------------------------------------------------
kubectl apply -f jour09-deployer-aks/k8s/
kubectl get deployments,pods,services
#   d'abord : pods Running MAIS READY 0/1 (sonde readiness : /ready = 503 pendant 10 s), EXTERNAL-IP <pending>
#   ensuite : Deployment 2/2, pods 1/1, EXTERNAL-IP = IP publique du Service LoadBalancer
dotnet run --project jour09-deployer-aks/inference-client -- http://<EXTERNAL-IP> 10
#   -> /health 200, /ready 200, 10 prédictions ; répartition 4 / 6 entre les 2 pods (équilibreur par connexion)

# -----------------------------------------------------------------------------
# 5. Mise à l'échelle, mise à jour progressive, retour arrière
# -----------------------------------------------------------------------------
kubectl scale deployment inference-api --replicas=3
kubectl get pods                                       # 3e pod en READY 0/1 puis 1/1
kubectl set env deployment/inference-api APP_VERSION=v2
kubectl rollout status deployment/inference-api        # pods remplacés UN PAR UN, sans coupure
dotnet run --project jour09-deployer-aks/inference-client -- http://<EXTERNAL-IP> 3   # version v2, nouveaux noms de pods
kubectl rollout undo deployment/inference-api          # retour à v1
kubectl rollout status deployment/inference-api
#   Warning : modification en direct d'un objet géré par "kubectl apply" -> le fichier YAML n'est plus la référence
#   (en production : modifier le manifeste puis kubectl apply)

# -----------------------------------------------------------------------------
# 6. Nettoyage LE SOIR MÊME : AcrPull de l'identité kubelet sur l'ACR, puis le groupe
# -----------------------------------------------------------------------------
$kubeletId = az aks show --resource-group rg-ai200-jour09b --name aks-ai200-jour09 --query identityProfile.kubeletidentity.objectId --output tsv
$registryId = az acr show --name acrai200david --query id --output tsv
az role assignment delete --assignee $kubeletId --role AcrPull --scope $registryId
az group delete --name rg-ai200-jour09b --yes --no-wait     # supprime aussi le groupe MC_…
az role assignment list --scope $registryId --query "[].{role:roleDefinitionName, principal:principalId}" --output table   # vide
az group list --query "[].{nom:name, etat:properties.provisioningState}" --output table
