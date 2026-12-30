# Résumé des patterns de conception — CampusConnect

## Tableau de guidage pendant la discussion avec l'encadrante

Gardez ce tableau ouvert pendant la présentation. Les chemins sont indiqués depuis la
racine du projet (`CampusConnect`) : dans l'explorateur VS Code, ouvrez le dossier puis
le fichier et la méthode mentionnés.

| Étape et phrase de transition | Où guider l'encadrante dans le code | Ce qu'il faut lui montrer | Valeur ajoutée à expliquer |
|---|---|---|---|
| **1. Strategy —** « Je commence par le choix du comportement selon le mode de paiement. » | `Services/IPaymentMethodStrategy.cs` → `Services/PaymentMethodStrategies.cs` → `Services/PaymentService.cs`, méthode `RecordAsync` | L'interface, les stratégies `CashPaymentStrategy`, `CardPaymentStrategy`, `BankTransferPaymentStrategy`, puis la recherche de la stratégie selon `payment.Method`. | Ajouter un mode de paiement sans multiplier les conditions dans le service. Préciser que les stratégies créent une référence, mais ne traitent pas réellement de paiement bancaire. |
| **2. Proxy —** « Avant le traitement, l'accès à l'enregistrement du paiement est contrôlé. » | `Services/PaymentServiceProxy.cs`, méthode `RecordAsync` → `Program.cs`, enregistrements de `IPaymentService` et `IPaymentProcessor` | Les contrôles de connexion, compte actif, rôle administrateur et correspondance d'identifiant; ensuite, l'appel au service cible. | Vérifier les droits avant l'opération et séparer la protection de la logique métier du paiement. |
| **3. State —** « Une fois le paiement validé, le renouvellement dépend de l'état de l'abonnement. » | `Models/Entities/MemberSubscription.cs`, méthode `ActivateFromPayment` → `Models/Entities/MemberSubscriptionState.cs`, méthode `From` et états → appel dans `Services/PaymentService.cs` | La sélection de l'état `Pending`, `Active`, `Expired` ou `Cancelled`; l'état actif prolonge l'échéance, les autres recommencent à la date courante. | Regrouper les règles propres à chaque statut au lieu de disperser des conditions dans le code de paiement. |
| **4. Observer —** « Enfin, une réservation réussie déclenche une notification sans mettre cette logique dans le service de réservation. » | `Services/BookingService.cs`, méthode `ReserveAsync` → `Services/Events/ApplicationEvents.cs` → `ApplicationEventPublisher.cs` → `NotificationEventObserver.cs` | La publication de `BookingCreatedEvent`, puis sa prise en charge par l'observateur qui notifie le coach. | Découpler l'action métier de la notification et faciliter l'ajout d'autres réactions. La publication actuelle est en mémoire, pas dans une file de messages durable. |

**Fil conducteur à annoncer :** Strategy choisit la référence du paiement, Proxy protège son enregistrement, State applique la règle de renouvellement et Observer déclenche les notifications liées aux événements métier.

## Autres concepts architecturaux

| Concept | Emplacement | Utilité |
|---|---|---|
| **MVC** | `Controllers/`, `Models/`, `Views/` | Sépare les requêtes, les données et l'affichage. |
| **ViewModel** | `Models/ViewModels/` | Adapte les données aux formulaires et aux pages sans exposer directement les entités. |
| **Injection de dépendances** | Enregistrements dans `Program.cs` | Fournit les services aux contrôleurs et facilite leur remplacement et leurs tests. |
| **Service Layer** | `Services/` | Centralise les règles métier de réservation, paiement, notification et audit. |
| **Unit of Work / transactions** | `Data/ApplicationDbContext.cs`, `Services/PaymentService.cs` | EF Core suit et sauvegarde les changements; une transaction protège les opérations liées au paiement et à l'abonnement. |
| **Middleware** | `Middleware/ActiveUserMiddleware.cs` | Déconnecte un utilisateur dont le compte est inactif. Il s'insère dans le pipeline HTTP ASP.NET Core. |

## À retenir pour l'oral

- Les quatre patterns GoF principaux sont **Strategy, Proxy, Observer et State**.
- **Strategy** choisit comment générer la référence d'un paiement.
- **Proxy** contrôle les droits avant l'enregistrement d'un paiement.
- **Observer** déclenche des notifications après des événements métier.
- **State** adapte le renouvellement à l'état de l'abonnement.
- Le projet n'a pas de Repository personnalisé; il utilise directement EF Core.
- Les paiements sont saisis manuellement : aucune passerelle bancaire n'est intégrée.
