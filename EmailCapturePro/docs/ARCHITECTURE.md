# Architecture M-Files — Email Capture Pro

## Modèle de déploiement

Email Capture Pro est une **extension M-Files native** composée de deux packages :

```mermaid
flowchart TB
    subgraph MFilesServer["Serveur M-Files"]
        VAF[EmailCapturePro.VAF.dll]
        VAF --> NVS[(Fichier local / config)]
        VAF --> IMAP[IMAP MailKit]
        VAF --> Pipeline[Pipeline capture]
        Pipeline --> MFilesAPI[ObjectOperations M-Files]
    end

    subgraph MFilesClient["M-Files Desktop / Web"]
        UIX[EmailCapturePro.UIX.mfappx]
        Dashboard[Dashboard admin.html]
        UIX --> Dashboard
    end

    Dashboard -->|Vault Extension Methods| VAF
    VAF -->|InstallCustomApplication| UIX
```

## Package serveur (VAF)

- **appdef.xml** : schema `appdef-server-v5.xsd`
- **GUID** : `7c85558a-05b3-45a2-84c4-6cacfec14971`
- Hérite de `ConfigurableVaultApplicationBase<Configuration>`
- Installe automatiquement `EmailCapturePro.UIX.mfappx` au démarrage
- Task queue `EmailSync` pour synchronisation planifiée

## Package client (MFAppX)

- **appdef.xml** : schema `appdef-client-v5.xsd`
- **GUID** : `66760f58-1257-45b6-a597-d1ff57b1efa0`
- **master-application-guid** → GUID du VAF
- Module ShellUI (`main.js`) + dashboard HTML/JS/CSS
- Compatible M-Files Desktop et Web (2024+)

## Pipeline (côté serveur)

```
IMAP Fetch → PDF extraction → Hash/dédoublonnage
→ Classification → Détection fournisseur/client
→ CreateNewObject M-Files → Logs → Marquage email traité
```

## API externe (optionnelle)

Le projet `EmailCapturePro.Api` reste disponible pour :

- Déploiement Docker / cloud
- Tests sans serveur M-Files
- Montée en charge avec PostgreSQL

En production M-Files, le **chemin principal** est VAF + MFAppX.
