using System;
using System.IO;
using EmailCapturePro.VAF.Models;
using Newtonsoft.Json;

namespace EmailCapturePro.VAF.Services
{
	public class VaultDataRepository
	{
		private static string GetStorePath()
		{
			return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "emailcapture-data.json");
		}

		public VaultDataStore Load()
		{
			try
			{
				var path = GetStorePath();
				if (!File.Exists(path))
					return CreateDefaultStore();

				var json = File.ReadAllText(path);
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
			File.WriteAllText(GetStorePath(), json);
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
			_key = System.Security.Cryptography.SHA256.Create()
				.ComputeHash(System.Text.Encoding.UTF8.GetBytes(keyMaterial ?? string.Empty));
		}

		public string Encrypt(string plainText)
		{
			using (var aes = System.Security.Cryptography.Aes.Create())
			{
				aes.Key = _key;
				aes.GenerateIV();
				using (var encryptor = aes.CreateEncryptor())
				{
					var plainBytes = System.Text.Encoding.UTF8.GetBytes(plainText);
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
			using (var aes = System.Security.Cryptography.Aes.Create())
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
					return System.Text.Encoding.UTF8.GetString(plainBytes);
				}
			}
		}
	}
}
