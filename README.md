# GymConnect

Application MVC ASP.NET Core pour la gestion d'une salle de sport et de ses espaces Administrateur, Coach et Membre.

## Démarrage local

Prérequis : .NET SDK 11.

Configurez le compte administrateur initial avec User Secrets. Le mot de passe n'est jamais stocké dans le dépôt :

```powershell
dotnet user-secrets set "BootstrapAdmin:Email" "admin@exemple.local"
$adminPassword = Read-Host "Mot de passe fort de l'administrateur"
dotnet user-secrets set "BootstrapAdmin:Password" $adminPassword
Remove-Variable adminPassword
dotnet run
```

Le mot de passe doit contenir au moins 10 caractères, une majuscule, une minuscule, un chiffre et un symbole. Au premier démarrage, l'application applique les migrations SQLite, crée les rôles et les forfaits Basic, Premium et VIP, puis crée l'administrateur si les deux valeurs `BootstrapAdmin` sont configurées.

Base locale par défaut : `campusconnect.db` dans le dossier du projet en développement et dans le dossier `publish` pour la version publiée. Le chemin est résolu depuis le dossier de l'application, quelle que soit la position depuis laquelle elle est lancée. Elle peut être déplacée en définissant `ConnectionStrings__DefaultConnection`.

Les membres peuvent créer leur compte depuis la page de connexion. L'administrateur crée les comptes Coach et enregistre les paiements reçus. Un paiement d'abonnement active le forfait sélectionné; le montant doit correspondre au tarif défini.

### Réinitialiser le mot de passe administrateur

Si le mot de passe de l'administrateur existant est perdu, arrêtez l'application puis lancez ce script local depuis le dépôt :

```powershell
.\Reset-AdminPassword.ps1
```

Lancez la commande dans le terminal PowerShell intégré de VS Code, pas via le bouton « Run Code ». Le script sélectionne automatiquement l'unique compte Administrateur de la base et demande deux saisies masquées du nouveau mot de passe; les caractères tapés restent invisibles, c'est normal : appuyez sur Entrée après chaque saisie. Il réinitialise le mot de passe avec ASP.NET Core Identity et remet à zéro le compteur de tentatives. Le mot de passe n'est ni écrit dans le code ni sauvegardé dans les User Secrets. Il doit respecter les exigences de complexité du projet. Après le message de réussite, relancez `dotnet run`.

Attention : `dotnet run` utilise `campusconnect.db` à la racine, tandis que `publish\CampusConnect.exe` utilise `publish\campusconnect.db`. Ces bases ont des comptes différents et ne se synchronisent pas. Aucun mot de passe de démonstration n'est défini par défaut. L'inscription publique crée un compte Membre; les comptes Coach sont créés par un Administrateur connecté.

### Comptes locaux de démonstration

Pour créer une fois un compte de chaque rôle dans la base de développement, lancez depuis la racine du projet :

```powershell
dotnet run --launch-profile http -- --create-demo-accounts
```

Cette commande est réservée à l'environnement `Development`. Elle crée `admin@campusconnect.test`, `coach@campusconnect.test` et `membre@campusconnect.test`, puis affiche des mots de passe aléatoires forts dans le terminal. Enregistrez-les immédiatement : ils ne sont ni sauvegardés dans le dépôt ni réaffichés. Si un compte de démonstration existe déjà, la commande s'arrête sans modifier son mot de passe. Ces comptes sont créés dans `campusconnect.db` à la racine; ils ne sont pas ajoutés à la base séparée du dossier `publish`.

## Compiler et lancer sur Windows

Depuis le dossier du projet, publiez une version Release autonome :

```powershell
dotnet publish .\CampusConnect.csproj -c Release -r win-x64 --self-contained true -o .\publish -p:PublishSingleFile=true
```

Après publication, lancez `Lancer-CampusConnect.bat` ou `publish\CampusConnect.exe`. Conservez le dossier `publish` entier : il contient les fichiers statiques et la base SQLite. L'application est accessible sur <http://localhost:5189>.

## Espaces et autorisations

- **Administrateur** (`admin@campusconnect.test` avec le compte de démonstration) : tableau de bord, gestion des comptes Membres et Coachs, forfaits et tarifs, paiements, séances, réservations, rapports et notifications.
- **Coach** (`coach@campusconnect.test` avec le compte de démonstration) : ses propres séances, planning, membres inscrits à ses séances, pointage des présences, notifications et profil.
- **Membre** (`membre@campusconnect.test` avec le compte de démonstration) : profil personnel, demandes d'abonnement, séances disponibles, réservations et annulations, historique des paiements et notifications. Chaque compte est redirigé vers son espace après connexion; l'accès aux espaces est contrôlé par rôle.

Les contrôleurs sont protégés par rôle, les formulaires POST par antiforgery token, et les services contrôlent les règles métier sensibles (abonnement actif, capacité, propriété de réservation et montant de paiement). Les données des membres et coachs sont désactivées plutôt que supprimées afin de préserver l'historique.

## Choix techniques

- Pattern **MVC** pour les routes, les contrôleurs et les vues Razor.
- **ViewModels** dédiés pour les formulaires et tableaux de bord.
- **Services applicatifs** injectés par dépendance pour réservations, paiements et notifications.
- **Proxy de protection** pour l'enregistrement des paiements : `PaymentServiceProxy` vérifie l'identité, le rôle et l'activité de l'administrateur connecté avant de déléguer à `PaymentService`.
- **Patterns GoF** : Proxy (`PaymentServiceProxy`), Chain of Responsibility (pipeline middleware ASP.NET Core), Strategy (références selon le mode de paiement), Observer (notifications déclenchées par les événements métier) et State (activation/renouvellement d'un abonnement).
- **Journal d'audit** via `IAuditService` / `AuditService` : conserve les créations, modifications, changements de mot de passe et activations/désactivations des coachs, avec l'administrateur, la date UTC et l'identifiant de requête. Les changements de compte et leur entrée d'audit partagent une transaction; les mots de passe et leurs valeurs ne sont jamais journalisés.
- **Entity Framework Core / SQLite** pour la persistance et les migrations; le `DbContext` fournit les unités de travail et accès aux entités.
- **ASP.NET Core Identity** pour les mots de passe hachés, les cookies, le verrouillage après échecs et les rôles.
- **Langages** : C# pour le backend (.NET 11 / ASP.NET Core MVC); Razor, HTML, CSS et JavaScript pour le rendu et l'interactivité du frontend.

L'historique des événements coach est consultable dans **Administration > Traçabilité**. L'accès est réservé aux administrateurs et l'écran affiche les 200 événements les plus récents.

Les paiements sont enregistrés manuellement; aucun traitement bancaire ou stockage de données de carte n'est intégré. Les tarifs initiaux sont des valeurs de départ modifiables depuis l'espace Administrateur.

## Base de données

Les migrations sont déjà incluses. Après modification des entités :

```powershell
dotnet ef migrations add NomDeLaMigration
dotnet ef database update
```
