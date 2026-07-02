# Email Capture Pro for M-Files

Extension **M-Files native** (VAF + MFAppX) pour capturer automatiquement les emails IMAP, extraire les PDF, classifier les documents et les créer dans le coffre M-Files.

## Architecture M-Files

```
EmailCapturePro/
├── src/EmailCapturePro.VAF/          # Application serveur (Vault Application Framework)
│   ├── appdef.xml                    # Manifest serveur (schema v5)
│   ├── VaultApplication.cs           # Point d'entrée + installation UIX
│   └── VaultExtensionMethods.cs      # API appelée par le dashboard UIX
├── UIX/                              # Application cliente MFAppX
│   ├── appdef.xml                    # Manifest client (schema v5, master-application-guid)
│   ├── main.js                       # Module ShellUI
│   └── dashboards/admin.html         # Dashboard admin dans M-Files Desktop/Web
├── build/
│   ├── Build-UixMfAppx.ps1           # Génère EmailCapturePro.UIX.mfappx
│   └── Install-VaultApplication.ps1  # Build + installation dans un coffre
└── src/EmailCapturePro.Api/          # (Optionnel) API externe pour déploiement hybride
```

### Composants

| Composant | Type | Rôle |
|-----------|------|------|
| **EmailCapturePro.VAF** | Application coffre (.dll + appdef serveur) | Sync IMAP, pipeline, vault extension methods |
| **EmailCapturePro.UIX.mfappx** | Application cliente enfant | Dashboard admin dans M-Files Desktop / Web |
| **EmailCapturePro.Api** | ASP.NET Core (optionnel) | Déploiement cloud / Docker hors serveur M-Files |

### GUIDs applications

| Application | GUID |
|-------------|------|
| Serveur VAF | `7c85558a-05b3-45a2-84c4-6cacfec14971` |
| Client UIX (MFAppX) | `66760f58-1257-45b6-a597-d1ff57b1efa0` |

## Installation dans M-Files (recommandé)

### Prérequis

- M-Files 22.3+ (Desktop/Web moderne, schema UIX v5)
- Visual Studio 2022 ou `dotnet build` avec .NET Framework 4.7.2 targeting pack
- Serveur M-Files avec droits d'installation d'applications coffre

### 1. Build

```powershell
cd EmailCapturePro
dotnet build src/EmailCapturePro.VAF/EmailCapturePro.VAF.csproj -c Release
powershell -File build/Build-UixMfAppx.ps1
```

Le build produit dans `src/EmailCapturePro.VAF/bin/Release/` :

- `EmailCapturePro.VAF.dll`
- `appdef.xml`
- `EmailCapturePro.UIX.mfappx` (installé automatiquement comme application enfant)

### 2. Installation dans le coffre

**Option A — Script PowerShell :**

```powershell
.\build\Install-VaultApplication.ps1 -VaultName "MonCoffre"
```

**Option B — M-Files Admin :**

1. Ouvrir **M-Files Admin** → **Applications** → **Install**
2. Sélectionner le dossier `bin/Release` de `EmailCapturePro.VAF`
3. L'application **Email Capture Pro** apparaît avec son enfant **Email Capture Pro (UI)**

### 3. Configuration (M-Files Admin)

Dans **Other applications → Email Capture Pro → Configuration** :

- Activer la capture email
- Intervalle de synchronisation
- **Modules UX et fonctionnels** — configurateur qui active/désactive chaque module pour l'interface UIX :
  - Connecteurs : IMAP, Microsoft 365, Gmail
  - Interface : dashboard, configurateur, boîtes mail, historique
  - Traitement : classification, détection fournisseur/client, doublons
  - Sync : manuelle / automatique
- Alias classe document (`CL.Document`)
- Alias type objet (`OT.Document`)
- Clé de chiffrement IMAP

L'UIX lit cette configuration via `EmailCapturePro_GetUxConfiguration` et affiche uniquement les modules actifs.

### 4. Utilisation dans M-Files

1. Ouvrir M-Files Desktop ou Web
2. Menu **Email Capture Pro** → ouvrir le dashboard
3. Ajouter une boîte IMAP, tester la connexion, lancer une synchronisation
4. Consulter l'historique de traitement

## Communication UIX ↔ VAF

Le dashboard MFAppX appelle les **Vault Extension Methods** :

| Méthode | Description |
|---------|-------------|
| `EmailCapturePro_GetUxConfiguration` | **Configurateur** — modules actifs pour l'UIX |
| `EmailCapturePro_GetModuleDescriptors` | Liste des modules avec libellés et statut |
| `EmailCapturePro_GetDashboardSummary` | Statistiques dashboard |
| `EmailCapturePro_GetMailboxes` | Liste des boîtes IMAP |
| `EmailCapturePro_SaveMailbox` | Ajouter/modifier une boîte |
| `EmailCapturePro_TestMailboxConnection` | Test IMAP |
| `EmailCapturePro_SyncMailboxNow` | Sync manuelle |
| `EmailCapturePro_GetProcessingJobs` | Historique |

## MVP fonctionnel (dans M-Files)

- Boîte IMAP configurable depuis le dashboard MFAppX
- Test connexion IMAP
- Lecture emails non lus + extraction PDF
- Dédoublonnage par hash SHA-256
- Classification par règles simples
- Détection fournisseur/client par domaine email
- Création document M-Files (API native — à finaliser selon aliases du coffre)
- Historique et journalisation dans le dashboard

## Déploiement optionnel Docker (API externe)

Pour un déploiement **hors serveur M-Files** (hybride) :

```bash
docker compose up --build
```

- Dashboard web : http://localhost:8080/Index
- Swagger : http://localhost:8080/swagger

Configurez `ExternalApiBaseUrl` dans la config VAF pour déléguer à cette API.

## Développement

```powershell
# Générer uniquement le MFAppX client
powershell -File build/Build-UixMfAppx.ps1

# Build solution complète
dotnet build EmailCapturePro.slnx
```

## Évolutions

- [ ] Microsoft Graph / Gmail (OAuth2)
- [ ] Création document M-Files complète avec propriétés custom du coffre
- [ ] Classification IA / OCR
- [ ] Intégration Power Automate

## Licence

Projet interne — Email Capture Pro for M-Files.
