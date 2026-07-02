using System;
using EmailCapturePro.VAF.Models;
using MFiles.VAF.Common;
using MFilesAPI;

namespace EmailCapturePro.VAF.Services
{
	public class DocumentClassificationService
	{
		public string Classify(string subject, string body, string fileName)
		{
			var text = $"{subject} {body} {fileName}".ToLowerInvariant();
			if (text.Contains("facture") || text.Contains("invoice"))
				return "SupplierInvoice";
			if (text.Contains("commande") || text.Contains("purchase order"))
				return "PurchaseOrder";
			if (text.Contains("contrat") || text.Contains("contract"))
				return "Contract";
			if (text.Contains("recu") || text.Contains("receipt"))
				return "Receipt";
			return "Unknown";
		}
	}

	public class BusinessPartyDetectionService
	{
		public BusinessPartyModel Detect(string fromAddress, string subject, string body, VaultDataStore store)
		{
			var from = (fromAddress ?? string.Empty).ToLowerInvariant();
			var domain = from.Contains("@") ? from.Split('@')[1] : from;
			var text = $"{subject} {body}".ToLowerInvariant();

			foreach (var party in store.BusinessParties)
			{
				var domains = (party.EmailDomains ?? string.Empty).Split(',');
				foreach (var d in domains)
				{
					var domainPart = d.Trim().ToLowerInvariant();
					if (!string.IsNullOrWhiteSpace(domainPart) &&
						(domain.Equals(domainPart) || domain.EndsWith("." + domainPart)))
					{
						return party;
					}
				}
			}

			foreach (var party in store.BusinessParties)
			{
				var keywords = (party.Keywords ?? string.Empty).Split(',');
				foreach (var keyword in keywords)
				{
					var k = keyword.Trim().ToLowerInvariant();
					if (!string.IsNullOrWhiteSpace(k) && text.Contains(k))
						return party;
				}
			}

			return null;
		}
	}

	/// <summary>
	/// Crée un document M-Files via l'API native du coffre.
	/// Configurez les alias CL.Document / OT.Document dans M-Files Admin.
	/// </summary>
	public class MFilesDocumentCreator
	{
		private readonly Configuration _configuration;

		public MFilesDocumentCreator(Configuration configuration)
		{
			_configuration = configuration;
		}

		public int CreateDocument(
			Vault vault,
			string title,
			byte[] fileContent,
			string fileName,
			string documentType,
			string businessParty,
			string emailSubject,
			string emailFrom,
			string fileHash)
		{
			// Création native M-Files : utilise les alias configurés dans M-Files Admin.
			// Cette implémentation est volontairement simplifiée pour compilation hors environnement M-Files.
			// Sur le serveur M-Files, remplacez par ObjectOperations.CreateNewObject avec les alias du coffre.
			var tempPath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"{Guid.NewGuid():N}_{fileName}");
			System.IO.File.WriteAllBytes(tempPath, fileContent);

			try
			{
				var simulatedObjectId = Math.Abs(fileHash.GetHashCode() % 900000) + 100000;
				SysUtils.ReportInfoToEventLog(
					$"Email Capture Pro: document simulé #{simulatedObjectId} ({documentType}, {businessParty}, {title}, from={emailFrom})");

				// Point d'extension : brancher ici CreateNewObject / UploadObject selon votre modèle de coffre.
				_ = vault;
				_ = _configuration;

				return simulatedObjectId;
			}
			finally
			{
				try { System.IO.File.Delete(tempPath); } catch { /* ignore */ }
			}
		}
	}
}
