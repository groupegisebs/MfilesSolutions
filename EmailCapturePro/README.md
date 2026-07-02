# Email Capture Pro for M-Files

Extension professionnelle de capture email pour M-Files : surveillance IMAP / Microsoft 365 / Gmail, extraction de pièces jointes, classification, détection fournisseur/client et création automatique d'objets M-Files.

## Stack

| Composant | Technologie |
|-----------|-------------|
| Runtime | .NET 10 (ASP.NET Core) |
| API | Web API + Razor Pages admin |
| Worker | BackgroundService (sync planifiée) |
| ORM | Entity Framework Core 9 |
| Base | PostgreSQL ou SQL Server |
| Email IMAP | MailKit |
| Logs | Serilog |
| Conteneurs | Docker Linux |

> **Note :** Le SDK installé cible .NET 10. L'architecture reste compatible avec une migration vers .NET 9 si nécessaire.

## Architecture

```
EmailCapturePro/
├── src/
│   ├── EmailCapturePro.Domain/           # Entités, enums
│   ├── EmailCapturePro.Application/      # Pipeline, DTOs, interfaces métier
│   ├── EmailCapturePro.Infrastructure/   # EF Core, connecteurs, M-Files, chiffrement
│   ├── EmailCapturePro.Api/              # REST API + interface admin
│   └── EmailCapturePro.Worker/           # Synchronisation automatique
├── Dockerfile
├── docker-compose.yml
└── README.md
```

### Pipeline de traitement

```
Email reçu → Fetch IMAP → Extraction PJ → Hash/dédoublonnage
→ Classification (règles) → Détection fournisseur/client
→ Mapping M-Files → Création document → Workflow → Logs → Marquage traité
```

### Connecteurs email

| Connecteur | Statut MVP |
|------------|------------|
| `ImapEmailConnector` | ✅ Complet |
| `MicrosoftGraphEmailConnector` | 🔜 Stub (OAuth2 prévu) |
| `GmailEmailConnector` | 🔜 Stub (OAuth2 prévu) |

## Démarrage rapide (Docker)

```bash
cd EmailCapturePro
docker compose up --build
```

- **Dashboard admin :** http://localhost:8080/Index
- **Swagger API :** http://localhost:8080/swagger
- **PostgreSQL :** localhost:5432

## Démarrage local (sans Docker)

### Prérequis

- .NET 10 SDK
- PostgreSQL 16+ (ou SQL Server)

### 1. Configuration

Éditez `src/EmailCapturePro.Api/appsettings.json` :

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Port=5432;Database=emailcapturepro;Username=postgres;Password=postgres"
  },
  "Encryption": {
    "Key": "votre-cle-secrete-32-caracteres-minimum"
  },
  "MFiles": {
    "UseMockService": true
  }
}
```

### 2. Migration base de données

```bash
cd EmailCapturePro
dotnet ef migrations add InitialCreate --project src/EmailCapturePro.Infrastructure --startup-project src/EmailCapturePro.Api
dotnet ef database update --project src/EmailCapturePro.Infrastructure --startup-project src/EmailCapturePro.Api
```

> Les migrations sont appliquées automatiquement au démarrage via `EnsureDatabaseSeededAsync`.

### 3. Lancer l'API

```bash
dotnet run --project src/EmailCapturePro.Api
```

### 4. Lancer le worker (optionnel)

```bash
dotnet run --project src/EmailCapturePro.Worker
```

## MVP — Scénario IMAP

1. Ouvrir http://localhost:8080/Mailboxes/Create
2. Configurer une boîte IMAP (host, port, identifiants)
3. Tester la connexion depuis la liste des boîtes
4. Lancer une synchronisation manuelle ou attendre le worker
5. Consulter le dashboard et l'historique des jobs

### API REST principales

| Méthode | Endpoint |
|---------|----------|
| GET | `/api/mailboxes` |
| POST | `/api/mailboxes` |
| PUT | `/api/mailboxes/{id}` |
| DELETE | `/api/mailboxes/{id}` |
| POST | `/api/mailboxes/{id}/test-connection` |
| POST | `/api/mailboxes/{id}/sync-now` |
| GET | `/api/processing-jobs` |
| GET | `/api/processing-jobs/{id}` |
| GET | `/api/capture-rules` |
| POST | `/api/capture-rules` |
| GET | `/api/mfiles-mappings` |
| POST | `/api/mfiles-mappings` |
| GET | `/api/dashboard/summary` |

Header multi-tenant optionnel : `X-Tenant-Slug: default`

## Données seedées

Au premier démarrage, le système crée :

- Tenant `default`
- 3 règles de classification (facture, bon de commande, contrat)
- 2 mappings M-Files (default + facture fournisseur)
- 2 parties métier (Acme Supplies / Contoso Client)

## Exemple — Ajouter une boîte IMAP via API

```bash
curl -X POST http://localhost:8080/api/mailboxes \
  -H "Content-Type: application/json" \
  -d '{
    "provider": 2,
    "emailAddress": "capture@example.com",
    "imapHost": "imap.example.com",
    "imapPort": 993,
    "imapUsername": "capture@example.com",
    "imapPassword": "secret",
    "useSsl": true,
    "defaultMFilesVault": "default-vault",
    "pollingIntervalMinutes": 5
  }'
```

## Sécurité

- Secrets OAuth/IMAP chiffrés AES-256 (clé via `Encryption:Key` ou variable d'environnement)
- Séparation multi-tenant (`Tenant`, header `X-Tenant-Slug`)
- Validation taille/type des pièces jointes
- Idempotence : `MessageId + AttachmentHash`
- Hook antivirus prévu (`IAntivirusScanner` — à brancher)

## Évolutions prévues

- [ ] Microsoft Graph API (OAuth2)
- [ ] Gmail API (OAuth2)
- [ ] M-Files REST API réelle
- [ ] Classification IA / OCR
- [ ] Hangfire pour planification avancée
- [ ] RBAC complet + audit
- [ ] Intégration Power Automate
- [ ] Dead-letter queue persistante

## Licence

Projet interne — Email Capture Pro for M-Files.
