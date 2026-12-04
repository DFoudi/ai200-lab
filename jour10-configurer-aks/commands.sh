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
