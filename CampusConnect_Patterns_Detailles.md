# Patterns de conception dans CampusConnect

## Tableau détaillé

| Pattern / concept | Classe ou fichier | Emplacement exact | Fonctionnement dans l'application | Exemple concret | Valeur ajoutée | Questions possibles du professeur |
|---|---|---|---|---|---|---|
| **MVC** | Contrôleurs | `Controllers/` | Reçoivent les requêtes HTTP | `AdminController`, `CoachController`, `MemberController`, `AccountController` | Sépare les requêtes de l'affichage | Quelle est la fonction du contrôleur ? |
|  | Modèles | `Models/` | Contiennent les données et règles métier | `User`, `Payment`, `Reservation`, `MemberSubscription` | Représentent les informations métier | Où sont les entités ? |
|  | Vues | `Views/` | Affichent les pages en HTML Razor | Pages du membre, du coach et de l'administrateur | Séparent l'affichage de la logique | Que fait une vue Razor ? |
| **ViewModel** | ViewModels | `Models/ViewModels/` | Représentent les données d'un formulaire ou d'une page | `PaymentFormViewModel`, modèles de profil | Évitent d'exposer directement les entités | Pourquoi utiliser un ViewModel ? |
| **Injection de dépendances** | Configuration | `Program.cs`, lignes 57 à 74 | ASP.NET Core crée et fournit les dépendances | `IBookingService`, `IPaymentService`, `IAuditService` | Réduit le couplage | Comment les dépendances sont-elles injectées ? |
| **Scoped** | Enregistrement des services | `Program.cs` | Une instance est créée pour chaque requête HTTP | `BookingService`, `PaymentServiceProxy` | Respecte le cycle de vie d'une requête | Pourquoi utilise-t-on `Scoped` ? |
| **Strategy** | Interface | `Services/IPaymentMethodStrategy.cs` | Définit `Method` et `CreateReference()` | Implémentations communes | Permet d'ajouter facilement une stratégie | Quel est le rôle de l'interface ? |
|  | Implémentations | `Services/PaymentMethodStrategies.cs` | Fournissent les modes de paiement | Espèces, carte, virement | Évite une longue condition `switch` | Citez les trois stratégies |
|  | Sélection | `Services/PaymentService.cs` | Recherche la stratégie correspondant au mode | `Cash`, `Card`, `BankTransfer` | Sélectionne dynamiquement le comportement | Comment la stratégie est-elle choisie ? |
|  | Espèces | `Services/PaymentMethodStrategies.cs`, classe `CashPaymentStrategy` | Génère une référence | `CC-CASH-GUID` | Identifie le paiement en espèces | Quel format produit Cash ? |
|  | Carte | `Services/PaymentMethodStrategies.cs`, classe `CardPaymentStrategy` | Génère une référence | `CC-CARD-GUID` | Identifie le paiement par carte | Quel format produit Card ? |
|  | Virement | `Services/PaymentMethodStrategies.cs`, classe `BankTransferPaymentStrategy` | Génère une référence | `CC-BANK-GUID` | Identifie le paiement par virement | Quel format produit BankTransfer ? |
| **Proxy** | Classe principale | `Services/PaymentServiceProxy.cs` | Intercepte `RecordAsync()` | Vérification avant appel du service réel | Protège l'enregistrement des paiements | Quel est le rôle du Proxy ? |
|  | Interface commune | `Services/IPaymentService.cs` | Relie le Proxy au service réel | `IPaymentService` | Rend les implémentations interchangeables | Pourquoi utiliser une interface ? |
|  | Service réel | `Services/PaymentService.cs` | Contient la logique métier du paiement | Transaction, abonnement et paiement | Sépare protection et traitement | Que fait PaymentService ? |
|  | Contrôle | `Services/PaymentServiceProxy.cs` | Vérifie l'utilisateur connecté | Authentifié, actif, administrateur | Bloque les accès interdits | Quels contrôles sont effectués ? |
|  | Correspondance d'identifiant | `Services/PaymentServiceProxy.cs` | Vérifie l'identifiant administrateur | L'identifiant doit correspondre à l'utilisateur connecté | Empêche l'usurpation d'identité | Pourquoi comparer les identifiants ? |
|  | Enregistrement | `Program.cs`, ligne 61 | Injecte le Proxy dans `IPaymentService` | `IPaymentService` reçoit `PaymentServiceProxy` | Masque le service réel | Quelle classe est injectée ? |
| **Observer / publish-subscribe** | Événements | `Services/Events/ApplicationEvents.cs` | Définissent les changements métier | Réservation, annulation, paiement, abonnement | Transportent les informations des événements | Quels événements existent ? |
|  | Publisher | `Services/Events/ApplicationEventPublisher.cs` | Publie un événement | `PublishAsync()` | Découple l'action métier de la notification | Que fait le Publisher ? |
|  | Observer | `Services/Events/NotificationEventObserver.cs` | Réagit aux événements | Crée des notifications | Sépare les notifications de la logique métier | Que fait l'Observer ? |
|  | Interface Observer | `Services/Events/IApplicationEventObserver.cs` | Définit `HandleAsync()` | Observer générique typé | Permet plusieurs réactions | Peut-on ajouter un autre observer ? |
|  | Réservation créée | `Services/BookingService.cs`, ligne 61 | Publie `BookingCreatedEvent` | Nouvelle réservation | Informe le coach | Quel événement suit une réservation ? |
|  | Réservation annulée | `Services/BookingService.cs`, ligne 87 | Publie `BookingCancelledEvent` | Annulation de réservation | Informe le coach | Quel événement suit une annulation ? |
|  | Paiement enregistré | `Services/PaymentService.cs`, ligne 48 | Publie `PaymentRecordedEvent` | Paiement d'un membre | Informe le membre | Quel événement suit un paiement ? |
|  | Demande d'abonnement | `Controllers/MemberController.cs`, ligne 187 | Publie `SubscriptionRequestedEvent` | Demande d'un forfait | Informe les administrateurs | Quel événement suit une demande d'abonnement ? |
| **State** | Classe abstraite | `Models/Entities/MemberSubscriptionState.cs`, ligne 5 | Définit les états possibles | Pending, Active, Expired, Cancelled | Centralise le comportement | Pourquoi utiliser le State ? |
|  | État Pending | `Models/Entities/MemberSubscriptionState.cs`, ligne 32 | Fixe `StartsAtUtc` à maintenant | Premier paiement | Réinitialise la période | Que fait l'état Pending ? |
|  | État Active | `Models/Entities/MemberSubscriptionState.cs`, ligne 38 | Prolonge depuis l'ancien `ExpiresAtUtc` | Renouvellement anticipé | Conserve les jours restants | Que fait l'état Active ? |
|  | État Expired | `Models/Entities/MemberSubscriptionState.cs`, ligne 44 | Recommence depuis maintenant | Abonnement expiré | Réactive l'abonnement proprement | Que fait l'état Expired ? |
|  | État Cancelled | `Models/Entities/MemberSubscriptionState.cs`, ligne 50 | Recommence depuis maintenant | Abonnement annulé | Permet une nouvelle activation | Que fait l'état Cancelled ? |
|  | Sélection d'état | `Models/Entities/MemberSubscription.cs`, ligne 16 | `MemberSubscriptionState.From(Status)` | Statut en `Active` → `ActiveSubscriptionState` | Relie l'état à l'abonnement | Où est appelé le State ? |
| **Service Layer** | Services | `Services/` | Contiennent les règles métier hors des contrôleurs | Paiement, réservation, audit | Contrôleurs plus simples | Pourquoi ne pas mettre les règles dans le contrôleur ? |
|  | Réservation | `Services/BookingService.cs` | Vérifie abonnement, capacité, double réservation et date | Réserve une séance | Centralise les règles de réservation | Quelles règles vérifie le service ? |
|  | Paiement | `Services/PaymentService.cs` | Vérifie montant, forfait, membre et abonnement | Enregistre un paiement | Centralise les règles de paiement | Quelles règles vérifie PaymentService ? |
|  | Notification | `Services/NotificationService.cs` | Crée une notification pour un utilisateur ou un rôle | Notification membre ou administrateur | Sépare création et événement | Quel service crée les notifications ? |
|  | Audit | `Services/AuditService.cs` | Enregistre les actions administratives | Modification d'un coach | Fournit une traçabilité | À quoi sert l'audit ? |
| **Unit of Work** | DbContext | `Data/ApplicationDbContext.cs` | Suit les modifications EF Core | Paiement, abonnement, réservation | Coordonne les modifications | Qu'est-ce que `DbContext` ? |
|  | Sauvegarde | `SaveChangesAsync()` | Applique les modifications à la base | Après réservation ou paiement | Enregistre les modifications suivies | Que fait `SaveChangesAsync()` ? |
|  | Transaction | `Services/PaymentService.cs`, ligne 20 | Regroupe le paiement et l'abonnement | `BeginTransactionAsync()` puis `CommitAsync()` | Évite un état incomplet | Pourquoi utiliser une transaction ? |
| **Middleware / Pipeline** | Middleware personnalisé | `Middleware/ActiveUserMiddleware.cs` | Vérifie les utilisateurs actifs | Déconnecte un compte désactivé | Bloque les sessions obsolètes | Que fait ActiveUserMiddleware ? |
|  | Ordre HTTP | `Program.cs`, lignes 85 à 89 | Définit le pipeline HTTP | HTTPS, routage, authentification, autorisation | Applique les contrôles dans l'ordre | Quel est l'ordre du pipeline ? |
| **Repository — absent** | Accès direct | `Data/ApplicationDbContext.cs` | Les services utilisent directement les `DbSet` | `db.MemberSubscriptions`, `db.Payments`, `db.Reservations` | Simplicité | Pourquoi n'y a-t-il pas de Repository ? |
| **Factory — partiel** | Création d'états | `Models/Entities/MemberSubscriptionState.cs`, ligne 7 | `From(status)` crée l'état correspondant | Active → `ActiveSubscriptionState` | Simplifie la création d'un état | Est-ce une véritable Factory ? |
| **Singleton — absent** | Services métier | `Program.cs` | Les services sont principalement enregistrés en `Scoped` | Une instance par requête | Évite les problèmes de concurrence | Pourquoi ne pas utiliser Singleton ? |

## Les quatre principaux patterns GoF présents

| Rang | Pattern | Classes principales | Exemple d'utilisation |
|---|---|---|---|
| 1 | **Strategy** | `IPaymentMethodStrategy`, `CashPaymentStrategy`, `CardPaymentStrategy`, `BankTransferPaymentStrategy` | Génère une référence selon le moyen de paiement |
| 2 | **Proxy** | `IPaymentService`, `PaymentServiceProxy`, `PaymentService` | Vérifie les droits avant d'enregistrer un paiement |
| 3 | **Observer** | `IApplicationEventPublisher`, `IApplicationEventObserver`, `NotificationEventObserver` | Transforme les événements métier en notifications |
| 4 | **State** | `MemberSubscriptionState`, `PendingSubscriptionState`, `ActiveSubscriptionState`, `ExpiredSubscriptionState`, `CancelledSubscriptionState` | Change le comportement selon le statut de l'abonnement |

## Fonctionnement détaillé du Strategy

```text
PaymentService
    |
    | 1. Lit payment.Method
    v
IEnumerable<IPaymentMethodStrategy>
    |
    | 2. Compare item.Method avec payment.Method
    v
CashPaymentStrategy / CardPaymentStrategy / BankTransferPaymentStrategy
    |
    | 3. Appelle CreateReference()
    v
CC-CASH-GUID / CC-CARD-GUID / CC-BANK-GUID
```

## Fonctionnement détaillé du Proxy

```text
AdminController
    |
    v
IPaymentService.RecordAsync()
    |
    v
PaymentServiceProxy
    |
    | Vérifications :
    | - utilisateur authentifié
    | - utilisateur trouvé
    | - compte actif
    | - rôle Administrator
    | - identifiant correspondant
    v
PaymentService.RecordAsync()
```

## Fonctionnement détaillé de l'Observer

```text
Réservation / annulation / paiement / demande d'abonnement
    |
    v
ApplicationEventPublisher.PublishAsync()
    |
    v
IApplicationEventObserver correspondant
    |
    v
NotificationEventObserver
    |
    v
INotificationService
    |
    v
Table des notifications
```

## Fonctionnement détaillé du State

```text
MemberSubscription.Status
    |
    v
MemberSubscriptionState.From(Status)
    |
    +--> PendingSubscriptionState
    +--> ActiveSubscriptionState
    +--> ExpiredSubscriptionState
    +--> CancelledSubscriptionState
    |
    v
ActivateFromPayment()
    |
    v
Modification de StartsAtUtc / ExpiresAtUtc / Status
```

## Limites à expliquer au professeur

| Pattern ou technologie | Précision importante |
|---|---|
| Strategy | Les stratégies produisent seulement des références. Aucun paiement bancaire réel n'est effectué. |
| Proxy | Le Proxy ajoute une sécurité supplémentaire au niveau du service. |
| Observer | La publication est en mémoire et séquentielle. Ce n'est pas RabbitMQ, Kafka ou Azure Service Bus. |
| State | L'état intervient surtout lors de l'enregistrement d'un paiement ou du renouvellement d'un abonnement. |
| Repository | Aucun Repository personnalisé n'est implémenté. Le projet utilise directement `ApplicationDbContext`. |
| Factory | `From(status)` est une petite méthode de fabrication, mais le projet n'a pas de Factory complet. |
| Singleton | Les services métier sont enregistrés en `Scoped`, pas en `Singleton`. |
| Chain of Responsibility | Le pipeline ASP.NET Core utilise une chaîne de middleware, mais l'application ne contient pas une implémentation complète GoF de ce pattern. |

## Réponses courtes à retenir

**Qu'est-ce que le pattern Strategy ?**  
Le pattern Strategy permet de choisir dynamiquement un comportement parmi plusieurs algorithmes. Dans CampusConnect, il choisit la génération de référence selon Cash, Card ou BankTransfer.

**Qu'est-ce que le pattern Proxy ?**  
Le Proxy représente et protège un autre objet. `PaymentServiceProxy` vérifie les droits avant d'appeler `PaymentService`.

**Qu'est-ce que le pattern Observer ?**  
L'Observer permet à plusieurs objets de réagir à un événement. Dans CampusConnect, les événements créent des notifications.

**Qu'est-ce que le pattern State ?**  
Le State permet à un objet d'utiliser des comportements différents selon son état. Dans CampusConnect, l'abonnement active ou prolonge sa durée selon son statut.

**Quels sont les patterns GoF réellement présents ?**  
Strategy, Proxy, Observer et State.

**Quels sont les concepts architecturaux présents ?**  
MVC, ViewModel, injection de dépendances, Service Layer, Unit of Work, middleware et pipeline HTTP.
