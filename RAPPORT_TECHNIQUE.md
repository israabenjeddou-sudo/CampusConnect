# Rapport technique — CampusConnect

## 1. Résumé du projet

CampusConnect est une application web de gestion de salle de sport. Elle regroupe les espaces Administrateur, Coach et Membre dans une seule application ASP.NET Core MVC. Il s'agit d'une application serveur rendue en HTML avec Razor, et non d'un frontend SPA séparé ou d'une API publique distincte.

Le nom affiché dans l'interface et dans une partie de la documentation est « GymConnect », tandis que le projet, l'assembly et le dossier de travail portent le nom « CampusConnect ».

## 2. Langages et technologies

### Backend

- **C#** : contrôleurs, règles métier, services, entités, accès aux données et initialisation.
- **.NET 11 / ASP.NET Core MVC** : hébergement web, routage, contrôleurs, vues, middleware et injection de dépendances.
- **Entity Framework Core 11** : ORM, requêtes LINQ, suivi des entités et migrations.
- **ASP.NET Core Identity** : gestion des utilisateurs, mots de passe, rôles, connexion et cookies d'authentification.
- **SQL** : les migrations EF Core définissent le schéma SQLite. L'application utilise principalement LINQ côté C# pour interroger la base.

Fichiers principaux : `CampusConnect.csproj`, `Program.cs`, `Controllers/`, `Services/`, `Models/` et `Data/`.

### Frontend

- **Razor (`.cshtml`)** : génération côté serveur des pages et liaison avec les ViewModels.
- **HTML** : structure des pages et formulaires.
- **CSS** : styles applicatifs dans `wwwroot/css/coach.css` et `wwwroot/css/site.css`.
- **JavaScript** : interactions dans `wwwroot/js/coach.js` et `wwwroot/js/site.js`.
- **Bootstrap et jQuery** sont présents dans `wwwroot/lib/`. Le layout standard `Views/Shared/_Layout.cshtml` les référence; le layout principal des espaces utilise aussi le CSS personnalisé et `coach.js`.
- Le layout des espaces inclut des polices DM Sans et Manrope depuis Google Fonts.

Il n'y a pas de TypeScript, React, Angular, Vue, ni de compilation d'un bundle frontend distinct identifiée dans le projet.

## 3. Architecture et emplacement des composants

| Dossier/fichier | Responsabilité | Valeur ajoutée |
|---|---|---|
| `Program.cs` | Configure les services, Identity, SQLite, middleware, routes et démarrage. | Point central pour comprendre l'assemblage et le cycle de vie de l'application. |
| `Controllers/` | Actions HTTP et coordination entre les services, données et vues. | Sépare les requêtes et cas d'utilisation par espace (Admin, Coach, Membre, Compte). |
| `Models/Entities/` | Modèle persistant : utilisateurs, abonnements, séances, réservations, paiements, notifications et audit. | Décrit les données et leurs relations métier. |
| `Models/ViewModels/` | Modèles dédiés aux formulaires, tableaux de bord et listes présentés par les vues. | Évite de lier directement les formulaires aux entités persistées et limite les données exposées. |
| `Models/Enums/` | Rôles, modes de paiement et statuts. | Réduit les chaînes libres et explicite les états acceptés. |
| `Services/` | Règles d'application pour paiements, réservations, audit et notifications. | Évite de concentrer les règles métier dans les contrôleurs et rend les dépendances injectables. |
| `Services/Events/` | Événements applicatifs, publication et observateur de notifications. | Découple les opérations métier des effets de notification. |
| `Data/ApplicationDbContext.cs` | DbContext EF Core, `DbSet` et configuration des relations/index. | Point d'accès aux tables et unité de travail EF Core. |
| `Data/Migrations/` | Deux migrations versionnées, dont la création initiale et l'ajout de l'audit Coach. | Permet de faire évoluer le schéma de manière reproductible. |
| `Data/DatabaseInitializer.cs` | Applique les migrations, crée les rôles et les forfaits initiaux, et peut créer l'admin initial. | Automatise la préparation minimale de la base au démarrage. |
| `Middleware/ActiveUserMiddleware.cs` | Déconnecte les utilisateurs désactivés ou introuvables. | Applique le statut actif du compte aux requêtes authentifiées. |
| `Views/` | Pages Razor pour compte, administration, coach, membre et accueil. | Présente les fonctions selon les besoins de chaque espace. |
| `wwwroot/` | CSS, JavaScript, bibliothèques, images et favicon. | Ressources statiques servies au navigateur. |
| `appsettings.json` | Configuration par défaut, dont la chaîne SQLite. | Permet de configurer l'application sans modifier le code. |

`Views/_ViewStart.cshtml` sélectionne le layout du tableau de bord; `Views/Shared/_DashboardLayout.cshtml` construit la navigation selon le rôle. Les vues de compte disposent également d'un layout dédié.

## 4. Fonctions applicatives

### Administrateur

Le `AdminController` fournit notamment un tableau de bord (membres, coachs, séances, réservations et revenus), la gestion des membres et coachs, la désactivation/réactivation de comptes, les forfaits, les paiements, les séances, les réservations, les rapports, les notifications et la traçabilité des actions coach.

### Coach

Le `CoachController` fournit le tableau de bord, les vues jour/semaine/mois du planning, les séances affectées au coach connecté, ses membres, le pointage des présences, le profil et les notifications.

### Membre

Le `MemberController` permet de consulter son tableau de bord et son profil, demander un abonnement, consulter les séances, réserver ou annuler une réservation, consulter ses paiements et notifications et marquer une notification comme lue. Un abonnement actif est nécessaire pour réserver.

### Compte et accès

`AccountController` gère connexion, inscription membre, déconnexion et accès refusé. `ASP.NET Core Identity` fournit le stockage sécurisé des mots de passe, les cookies et les rôles `Administrator`, `Coach` et `Member`.

## 5. Base de données

### Technologie et emplacement

- **SGBD : SQLite**, via `Microsoft.EntityFrameworkCore.Sqlite`.
- Chaîne par défaut dans `appsettings.json` : `Data Source=campusconnect.db`.
- Le fichier de base locale est `campusconnect.db` à la racine du projet en développement; la publication contient sa propre copie dans `publish/`.
- `Program.cs` résout le chemin de base par rapport au répertoire de l'application. Une autre connexion peut être fournie avec la configuration `ConnectionStrings__DefaultConnection`.
- Les changements de schéma sont appliqués au démarrage par `DatabaseInitializer.InitializeAsync()` avec `Database.MigrateAsync()`.

### Données métier

| Entité | Rôle |
|---|---|
| `User` | Compte Identity enrichi (prénom, nom, téléphone, spécialités et bio du coach, statut actif et date de création). |
| `MembershipPlan` | Forfait, description, prix, durée et statut actif. |
| `MemberSubscription` | Lien entre membre et forfait, période et statut `Pending`, `Active`, `Expired` ou `Cancelled`. |
| `Payment` | Paiement associé à un membre, éventuellement à un abonnement, avec montant, mode, référence et administrateur enregistreur. |
| `SportsSession` | Séance avec coach, horaire UTC, salle, capacité et statut d'annulation. |
| `Reservation` | Inscription d'un membre à une séance, état, date et informations de présence. |
| `UserNotification` | Notification ciblée, lien éventuel et date de lecture. |
| `AuditLog` | Action, entité concernée, administrateur, détails, identifiant de requête et date UTC. |

Identity ajoute également ses tables de rôles, connexions, claims et jetons (`AspNetUsers`, `AspNetRoles`, etc.).

### Relations et intégrité

Les relations et index sont configurés dans `ApplicationDbContext.OnModelCreating`. Une contrainte unique empêche deux réservations pour le même couple séance/membre. Les suppressions des membres, coachs et séances liés à l'historique sont restreintes; les notifications d'un utilisateur sont supprimées en cascade. Les prix et montants sont configurés avec une précision décimale de 10,2.

Les migrations présentes sont `20261201175115_InitialCreate` et `20261203203951_AddCoachAuditTrail`. Les rôles et les forfaits Basic, Premium et VIP sont créés si nécessaire par l'initialiseur; le compte administrateur initial ne l'est que si `BootstrapAdmin:Email` et `BootstrapAdmin:Password` sont fournis, de préférence par User Secrets ou variables d'environnement.

## 6. Patterns et concepts utilisés

| Pattern/concept | Emplacement réel | Valeur ajoutée et précision |
|---|---|---|
| **MVC** | `Controllers/`, `Views/`, `Models/` | Sépare traitement HTTP, rendu et données. C'est l'architecture structurante de l'application. |
| **ViewModel** | `Models/ViewModels/` | Modèles spécialisés pour formulaires et écrans; facilite validation et contrôle des données envoyées à la vue. |
| **Injection de dépendances** | Enregistrements dans `Program.cs`; constructeurs des contrôleurs et services | Rend les services remplaçables/testables et clarifie leurs dépendances. Les services métiers sont enregistrés en `Scoped`, cohérents avec la requête et le `DbContext`. |
| **Strategy** | `Services/IPaymentMethodStrategy.cs`, `Services/PaymentMethodStrategies.cs`, sélection dans `Services/PaymentService.cs` | Sélectionne une stratégie selon `PaymentMethod` pour produire la référence du paiement. Ici les stratégies ne traitent pas réellement un paiement bancaire : l'enregistrement est manuel et aucun prestataire bancaire n'est intégré. |
| **Proxy** | `Services/PaymentServiceProxy.cs`, interface `IPaymentService.cs`, enregistrement dans `Program.cs` | Contrôle l'identité, le rôle Administrateur, l'état actif et la correspondance d'identifiant avant d'appeler `PaymentService`. Ajoute une barrière d'accès autour de l'opération. |
| **Observer / événements applicatifs** | `Services/Events/` et enregistrements génériques dans `Program.cs` | Les événements de réservation créée/annulée, paiement enregistré et demande d'abonnement sont publiés; `NotificationEventObserver` déclenche les notifications associées. Cela limite le couplage direct entre opérations et notifications. La publication est asynchrone mais en processus et séquentielle, pas une file de messages durable. |
| **State** | `Models/Entities/MemberSubscriptionState.cs`, appelé par `MemberSubscription.ActivateFromPayment()` | Le comportement d'activation dépend du statut courant : un abonnement actif est prolongé si sa date d'expiration est encore future; les autres états réinitialisent la date de départ. Le mécanisme est principalement utilisé lors de l'enregistrement d'un paiement. |
| **Pipeline middleware** | `Program.cs`, `Middleware/ActiveUserMiddleware.cs` | Les requêtes traversent le pipeline ASP.NET Core dans un ordre défini (HTTPS, routage, authentification, contrôle du compte, autorisation). Cela ressemble à une chaîne de traitement; le middleware actif ne constitue pas à lui seul une implémentation complète du pattern GoF Chain of Responsibility. |
| **Unit of Work / accès aux données EF Core** | `Data/ApplicationDbContext.cs` | `DbContext` suit les entités et `SaveChangesAsync` applique les changements comme unité de travail. Aucun Repository dédié n'est défini; les contrôleurs et services interrogent directement le DbContext. |

### Transactions et audit

L'enregistrement d'un paiement ouvre une transaction dans `PaymentService`; si un abonnement est associé, son prix est contrôlé et son statut activé avant validation de la transaction. La création de comptes membre/coach et certaines modifications de coach utilisent également des transactions dans `AdminController`.

`AuditService` enregistre les informations de traçabilité, et `AdminController` l'utilise pour les changements de coach. L'audit donne un historique utile aux administrateurs et inclut date UTC et identifiant de requête. La documentation du projet précise que les mots de passe ne sont pas consignés.

## 7. Sécurité et règles métier repérées

- Autorisation par rôle sur les contrôleurs Admin, Coach et Membre.
- Jetons antiforgery sur les formulaires POST identifiés.
- Identity exige une longueur minimale de 10 caractères, majuscule, minuscule, chiffre et caractère spécial; verrouillage après cinq échecs pendant 15 minutes.
- Cookie d'authentification `HttpOnly`, `SameSite=Lax` et expiration glissante.
- Le middleware déconnecte les comptes désactivés.
- Les services vérifient notamment l'abonnement actif, la capacité et l'état de séance, l'appartenance de réservation, ainsi que l'égalité entre montant et tarif du forfait.
- Les membres et coachs sont désactivés plutôt que supprimés pour préserver leur historique.
- La redirection HTTPS est activée; HSTS et gestion d'exception dédiée sont activés hors développement.
- Les paiements sont saisis manuellement : aucun paiement en ligne, stockage de carte bancaire ou intégration à une banque n'a été identifié.

### Diagnostic de la connexion locale

Lors du diagnostic du 16 décembre 2026, `dotnet run` utilisait `campusconnect.db` à la racine : cette base contenait un compte Administrateur actif, aucun compte Membre ou Coach et quatre tentatives de connexion échouées. Le verrouillage intervient après cinq échecs pendant quinze minutes; évitez les essais au hasard.

La base `publish/campusconnect.db` est distincte et contient ses propres comptes. `dotnet run` ne la consulte pas. Il n'existe pas de mot de passe de démonstration par défaut. Pour réinitialiser localement le mot de passe de l'Administrateur de la base de développement, arrêtez l'application et lancez [`Reset-AdminPassword.ps1`](./Reset-AdminPassword.ps1); la saisie est masquée et le compteur d'échecs est remis à zéro.

Lors d'une vérification ultérieure, le compte Administrateur de la base racine était verrouillé après de nouveaux essais. Identity remet son compteur d'échecs à zéro au moment du verrouillage; le champ `LockoutEnd` permet de distinguer cet état d'une réinitialisation réussie.

## 8. Compilation, publication et exécution

Depuis PowerShell, à la racine du projet :

```powershell
dotnet build .\CampusConnect.csproj -c Release
```

La commande de compilation a été vérifiée dans cet environnement avec restauration désactivée :

```powershell
dotnet build .\CampusConnect.csproj -c Release --no-restore
```

Résultat constaté : génération réussie, **0 avertissement et 0 erreur**, assembly produit sous `bin\Release\net11.0\CampusConnect.dll`.

Pour publier un exécutable autonome Windows x64, la commande documentée dans `README.md` est :

```powershell
dotnet publish .\CampusConnect.csproj -c Release -r win-x64 --self-contained true -o .\publish -p:PublishSingleFile=true
```

Le script `Lancer-CampusConnect.bat` démarre `publish\CampusConnect.exe` sur `http://localhost:5189` et ouvre le navigateur. Conserver le dossier `publish` entier, y compris les ressources statiques et le fichier SQLite.

Pour créer une migration après une modification du modèle puis mettre la base à jour :

```powershell
dotnet ef migrations add NomDeLaMigration
dotnet ef database update
```

## 9. Fichiers de référence

- Projet et dépendances : `CampusConnect.csproj`
- Démarrage/configuration des services : `Program.cs`
- Modèle de données : `Data/ApplicationDbContext.cs`
- Initialisation : `Data/DatabaseInitializer.cs`
- Règles métier : `Services/`
- Contrôleurs : `Controllers/`
- Pages : `Views/`
- Ressources frontend : `wwwroot/`
- Instructions existantes : `README.md`
