# Architecture — Email Capture Pro for M-Files

## Vue d'ensemble

Solution modulaire en couches inspirée de Clean Architecture :

```mermaid
flowchart TB
    subgraph Presentation
        API[EmailCapturePro.Api]
        Worker[EmailCapturePro.Worker]
    end

    subgraph Application
        Pipeline[EmailProcessingPipeline]
        Classifier[RuleBasedDocumentClassifier]
        Detector[DomainBusinessPartyDetector]
        Services[MailboxService / DashboardService]
    end

    subgraph Infrastructure
        EF[ApplicationDbContext]
        IMAP[ImapEmailConnector]
        Graph[MicrosoftGraphEmailConnector]
        Gmail[GmailEmailConnector]
        MFiles[MockMFilesService / MFilesRestService]
        Crypto[AesSecretEncryptionService]
        Storage[LocalAttachmentStorageService]
    end

    subgraph Domain
        Entities[Entities & Enums]
    end

    API --> Services
    API --> Pipeline
    Worker --> Pipeline
    Pipeline --> Classifier
    Pipeline --> Detector
    Pipeline --> MFiles
    Pipeline --> IMAP
    Services --> EF
    Infrastructure --> Application
    Application --> Domain
```

## Modules

### 1. Connecteurs email (`IEmailConnector`)

Interface commune pour Microsoft Graph, Gmail et IMAP. Chaque connecteur gère authentification, pagination, pièces jointes, retry et marquage.

### 2. Modèle de données

Entités EF Core : `Tenant`, `MailboxConfiguration`, `EmailMessage`, `EmailAttachment`, `CaptureRule`, `ClassificationResult`, `ExtractionResult`, `MFilesMapping`, `BusinessParty`, `ProcessingJob`, `ProcessingLog`, `AuditLog`.

### 3. Pipeline (`IEmailProcessingPipeline`)

Étapes idempotentes avec corrélation `ProcessingJobId` et logs structurés par étape.

### 4. Classification (`IDocumentClassifier`)

Règles configurables + heuristiques. Point d'extension pour IA.

### 5. Détection métier (`IBusinessPartyDetector`)

Correspondance domaine email, emails connus, mots-clés, référentiel `BusinessParty`.

### 6. M-Files (`IMFilesService`)

Mock en MVP. REST API stub prêt pour intégration production.

### 7. Sécurité

- Chiffrement AES des secrets
- Multi-tenant
- Validation fichiers
- RBAC et audit (structure prête)

## Statuts de traitement

`Pending` → `Processing` → `Completed` | `Failed` | `Duplicate` | `Ignored`

## Idempotence

Clé unique : `{MessageId}:{AttachmentHash}` sur `ProcessingJob.IdempotencyKey`.

## Déploiement Docker

3 services : `postgres`, `api`, `worker`. Volume partagé pour pièces jointes temporaires.
