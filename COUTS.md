# Maîtrise des coûts Azure : retour d'expérience

Tous les labs de ce dépôt tournent sur un abonnement **paiement à l'utilisation** personnel.
Règle de base : un groupe de ressources par lab, **supprimé le soir même**. Ce document raconte le seul dérapage et ce qui a été mis en place ensuite.

---

## 1. L'incident (novembre 2026)

| Service | Coût HT de novembre |
|---|---|
| **Azure Container Apps** | **102,83 €** |
| Container Registry (Basic) | 3,92 € |
| App Service | 2,79 € |
| Tout le reste (Key Vault, stockage, réseau, Log Analytics…) | ≈ 0 € |
| **Total** | **109,51 €** |

Sans l'incident, le mois aurait coûté **≈ 8 €**.

**Cause** : jour 8, un pool de **sessions dynamiques à conteneur personnalisé** laissé actif 3 jours, entre deux séances.
- Un pool **interpréteur de code** (Python, Node…) est facturé **à la session allouée** : quelques centimes.
- Un pool **à conteneur personnalisé** tourne sur un **profil de charge de travail dédié** : de grosses instances facturées **à l'heure**, en continu, tant qu'une **session prête** (`--ready-sessions`) est maintenue, même sans aucun appel.

Le coût avait été estimé « par analogie » avec le pool interpréteur de code, **sans vérifier la grille tarifaire**.

**Pourquoi le budget n'a pas suffi** :
1. Un seul niveau d'alerte, proche du montant total (80 % et 100 % de 15 €).
2. Les données de coût arrivent **8 à 24 h** après la consommation, et les budgets sont évalués **une fois par jour**.
3. **Un budget ne bloque rien** : il envoie un e-mail, les ressources continuent de tourner.
4. L'e-mail (en anglais, regroupé avec d'autres messages Microsoft) est passé inaperçu : **plus de 80 € ont été dépensés après l'alerte**.

---

## 2. Les protections mises en place

| Protection | Réglage | Ce qu'elle apporte |
|---|---|---|
| **Budget** (Cost Management, portée abonnement) | 20 €/mois ; seuils **réels** 25 %, 50 %, 80 %, 100 % ; seuil **prévu** 100 % | prévient dès 5 € consommés, et dès que la tendance du mois dépasse le budget |
| **Alerte d'anomalie** (portée abonnement uniquement) | quotidienne, par groupe de ressources | prévient d'une **journée anormale**, sans attendre le cumul du mois |
| **Langue des alertes** | français | e-mails reconnaissables immédiatement |
| **Filtre de messagerie** | étoile, important, jamais en spam, libellé dédié | l'alerte ne peut plus passer inaperçue |
| **Règle d'équipe** | alerte reçue = `az group list` et suppression **le jour même** | l'alerte déclenche une action, pas seulement une lecture |

À savoir : l'alerte sur le coût **prévu** peut se déclencher juste après un mois exceptionnel. La prévision s'appuie sur l'historique, donc le pic de novembre gonfle la prévision de décembre. Il faut alors comparer avec le coût **réel** dans l'analyse des coûts.

---

## 3. La liste de contrôle avant chaque création de ressource

1. **Prix vérifié** sur l'API publique des prix (`https://prices.azure.com/api/retail/prices`, région `francecentral`, devise EUR) : unité de facturation (heure, session, Go…) et ce qui est facturé **même sans trafic**.
2. **Fournisseur de ressources** enregistré (`az provider show --namespace …`).
3. **Quota** de vCPU de la famille de machines (`az vm list-usage --location francecentral`).
4. **Taille autorisée** pour le service (ex. AKS refuse certaines tailles).
5. **Suppression prévue** dans la même séance : groupe de ressources **et** attributions de rôles créées hors du groupe (ex. AcrPull sur le registre partagé).

---

## 4. Comment retrouver le coupable dans le portail

1. **Gestion des coûts** → choisir l'étendue (compte de facturation ou abonnement) → **Analyse des coûts**.
2. Période personnalisée sur le mois concerné, granularité **quotidienne**.
3. **Grouper par** : *Nom du service*, puis *Ressource*, puis *Compteur* (meter) pour voir quelle unité de facturation a explosé.

Pièges rencontrés : le portail était ouvert sur un **autre annuaire** (liste d'étendues vide → *Paramètres du portail* → *Répertoires + abonnements* → changer d'annuaire). Au niveau du **compte de facturation**, les montants peuvent s'afficher en **dollars** ; au niveau de l'**abonnement**, en euros.

Sources :
- [Analyser les frais inattendus](https://learn.microsoft.com/fr-fr/azure/cost-management-billing/understand/analyze-unexpected-charges)
- [Créer et gérer des budgets](https://learn.microsoft.com/fr-fr/azure/cost-management-billing/costs/tutorial-acm-create-budgets)
- [Alertes de coût](https://learn.microsoft.com/fr-fr/azure/cost-management-billing/costs/cost-mgt-alerts-monitor-usage-spending)
