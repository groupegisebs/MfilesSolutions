using System;
using System.Linq;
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
				var domains = (party.EmailDomains ?? string.Empty)
					.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
					.Select(d => d.Trim().ToLowerInvariant());

				if (domains.Any(d => domain.Equals(d) || domain.EndsWith("." + d)))
					return party;
			}

			foreach (var party in store.BusinessParties)
			{
				var keywords = (party.Keywords ?? string.Empty)
					.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
					.Select(k => k.Trim().ToLowerInvariant());

				if (keywords.Any(k => text.Contains(k)))
					return party;
			}

			return null;
		}
	}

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
			var objectTypeId = vault.ClassOperations.GetObjectTypeID(_configuration.DocumentObjectTypeAlias);
			var classId = vault.ClassOperations.GetObjectClassID(_configuration.DocumentClassAlias);

			var objectType = vault.ObjectPropertyOperations.GetPropertyDefID("Class");
			var propertyValues = new PropertyValues();

			var classProperty = new PropertyValue
			{
				PropertyDef = objectType
			};
			classProperty.TypedValue.SetValue(MFDataType.MFDatatypeLookup, classId);
			propertyValues.Add(-1, classProperty);

			AddTextProperty(vault, propertyValues, "Name or title", title);
			AddTextProperty(vault, propertyValues, "EmailCapturePro.DocumentType", documentType);
			AddTextProperty(vault, propertyValues, "EmailCapturePro.BusinessParty", businessParty);
			AddTextProperty(vault, propertyValues, "EmailCapturePro.EmailSubject", emailSubject);
			AddTextProperty(vault, propertyValues, "EmailCapturePro.EmailFrom", emailFrom);
			AddTextProperty(vault, propertyValues, "EmailCapturePro.FileHash", fileHash);

			ObjectCreationInfo creationInfo = new ObjectCreationInfo
			{
				PropertyValues = propertyValues,
				AccessControlList = vault.AccessControlListOperations.GetDefaultAccessControlList(),
				ObjVer = new ObjVer { Type = objectTypeId }
			};

			var objVer = vault.ObjectOperations.CreateNewObjectEx(
				objectTypeId,
				creationInfo,
				out var results);

			var sourceFiles = new SourceObjectFiles();
			var sourceFile = new SourceObjectFile
			{
				Extension = System.IO.Path.GetExtension(fileName).TrimStart('.'),
				SourceFilePath = WriteTempFile(fileContent, fileName),
				Title = fileName,
				LogicalSize = fileContent.LongLength
			};
			sourceFiles.Add(-1, sourceFile);

			vault.ObjectOperations.UploadObject(0, objVer, sourceFiles, "Email capture", out _);

			TryStartWorkflow(vault, objVer);

			return objVer.ID;
		}

		private void TryStartWorkflow(Vault vault, ObjVer objVer)
		{
			if (string.IsNullOrWhiteSpace(_configuration.WorkflowAlias))
				return;

			try
			{
				var workflowId = vault.WorkflowOperations.GetWorkflowID(_configuration.WorkflowAlias);
				var stateId = string.IsNullOrWhiteSpace(_configuration.WorkflowStateAlias)
					? vault.WorkflowOperations.GetWorkflowStates(workflowId).Cast<WorkflowState>().First().ID
					: vault.WorkflowOperations.GetWorkflowStateID(workflowId, _configuration.WorkflowStateAlias);

				vault.ObjectOperations.SetWorkflowState(objVer, stateId);
			}
			catch (Exception ex)
			{
				SysUtils.ReportToEventLog(ex, "Email Capture Pro: impossible de démarrer le workflow.");
			}
		}

		private static void AddTextProperty(Vault vault, PropertyValues propertyValues, string alias, string value)
		{
			if (string.IsNullOrWhiteSpace(value))
				return;

			try
			{
				var propertyDefId = vault.ObjectPropertyOperations.GetPropertyDefID(alias);
				var propertyValue = new PropertyValue { PropertyDef = propertyDefId };
				propertyValue.TypedValue.SetValue(MFDataType.MFDatatypeText, value);
				propertyValues.Add(-1, propertyValue);
			}
			catch
			{
				// Propriété optionnelle — ignorer si alias absent du coffre.
			}
		}

		private static string WriteTempFile(byte[] content, string fileName)
		{
			var path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"{Guid.NewGuid():N}_{fileName}");
			System.IO.File.WriteAllBytes(path, content);
			return path;
		}
	}
}
