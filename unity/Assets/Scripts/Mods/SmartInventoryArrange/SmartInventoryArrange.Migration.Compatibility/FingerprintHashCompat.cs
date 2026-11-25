using System;
using System.Security.Cryptography;

namespace SmartInventoryArrange.Migration.Compatibility;

internal static class FingerprintHashCompat
{
	internal static byte[] Sha256(byte[] bytes)
	{
		if (bytes == null)
		{
			throw new ArgumentNullException("bytes");
		}
		using SHA256 sHA = SHA256.Create();
		return sHA.ComputeHash(bytes);
	}

	internal static string UpperHex(byte[] bytes)
	{
		if (bytes == null)
		{
			throw new ArgumentNullException("bytes");
		}
		char[] array = new char[checked(bytes.Length * 2)];
		for (int i = 0; i < bytes.Length; i++)
		{
			array[2 * i] = "0123456789ABCDEF"[bytes[i] >> 4];
			array[2 * i + 1] = "0123456789ABCDEF"[bytes[i] & 0xF];
		}
		return new string(array);
	}
}
