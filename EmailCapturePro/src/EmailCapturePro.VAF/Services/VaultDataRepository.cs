using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using EmailCapturePro.VAF.Models;
using MFilesAPI;
using Newtonsoft.Json;

namespace EmailCapturePro.VAF.Services
{
	public class VaultDataRepository
	{
		private const string NamespaceName = "EmailCapturePro";
		private const string StoreKey = "DataStore";

		private readonly Vault _vault;

		public VaultDataRepository(Vault vault)
		{
			_vault = vault;
		}

		public VaultDataStore Load()
		{
			try
			{
				var json = _vault.NamedValueStorageOperations.GetNamedValueJSON(NamespaceName, StoreKey);
				if (string.IsNullOrWhiteSpace(json))
					return CreateDefaultStore();

				return JsonConvert.DeserializeObject<VaultDataStore>(json) ?? CreateDefaultStore();
			}
			catch
			{
				return CreateDefaultStore();
			}
		}

		public void Save(VaultDataStore store)
		{
			var json = JsonConvert.SerializeObject(store);
			_vault.NamedValueStorageOperations.SetNamedValueJSON(NamespaceName, StoreKey, json);
		}

		private static VaultDataStore CreateDefaultStore()
		{
			return new VaultDataStore
			{
				BusinessParties =
				{
					new BusinessPartyModel
					{
						Name = "Acme Supplies",
						Type = "Supplier",
						EmailDomains = "acme-supplies.com,acme.com",
						Keywords = "acme,facture"
					},
					new BusinessPartyModel
					{
						Name = "Contoso Client",
						Type = "Client",
						EmailDomains = "contoso.com",
						Keywords = "contoso"
					}
				}
			};
		}
	}

	public class SecretEncryption
	{
		private readonly byte[] _key;

		public SecretEncryption(string keyMaterial)
		{
			_key = SHA256.Create().ComputeHash(Encoding.UTF8.GetBytes(keyMaterial ?? string.Empty));
		}

		public string Encrypt(string plainText)
		{
			using (var aes = Aes.Create())
			{
				aes.Key = _key;
				aes.GenerateIV();
				using (var encryptor = aes.CreateEncryptor())
				{
					var plainBytes = Encoding.UTF8.GetBytes(plainText);
					var cipherBytes = encryptor.TransformFinalBlock(plainBytes, 0, plainBytes.Length);
					var result = new byte[aes.IV.Length + cipherBytes.Length];
					Buffer.BlockCopy(aes.IV, 0, result, 0, aes.IV.Length);
					Buffer.BlockCopy(cipherBytes, 0, result, aes.IV.Length, cipherBytes.Length);
					return Convert.ToBase64String(result);
				}
			}
		}

		public string Decrypt(string cipherText)
		{
			var fullCipher = Convert.FromBase64String(cipherText);
			using (var aes = Aes.Create())
			{
				aes.Key = _key;
				var iv = new byte[aes.BlockSize / 8];
				var cipher = new byte[fullCipher.Length - iv.Length];
				Buffer.BlockCopy(fullCipher, 0, iv, 0, iv.Length);
				Buffer.BlockCopy(fullCipher, iv.Length, cipher, 0, cipher.Length);
				aes.IV = iv;
				using (var decryptor = aes.CreateDecryptor())
				{
					var plainBytes = decryptor.TransformFinalBlock(cipher, 0, cipher.Length);
					return Encoding.UTF8.GetString(plainBytes);
				}
			}
		}
	}
}
