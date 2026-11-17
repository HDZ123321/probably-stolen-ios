using UnityEngine;

namespace MobilePort
{
	/// <summary>
	/// Adds a guaranteed-present blit material to the build.
	///
	/// <para>
	/// <c>Graphics.Blit(source, destination)</c> with no explicit material uses
	/// <c>Hidden/BlitCopy</c> from the engine's built-in resources.  When a project is
	/// rebuilt from an AssetRipper export the built-in shader is not registered in
	/// <c>GraphicsSettings.m_AlwaysIncludedShaders</c>, so the first Blit logs
	/// "Invalid pass number (1) for Graphics.Blit (Material "(Unknown material)" with 1 passes)"
	/// and copies nothing — every readback of a sprite comes back blank.
	/// </para>
	///
	/// <para>
	/// This component is created automatically and hands the caller a working copy
	/// material, so the effect code no longer depends on engine internals.
	/// </para>
	/// </summary>
	public static class MBlit
	{
		private const string SHADER_NAME = "Mobile/BlitCopy";
		private const string SHADER_RESOURCE_PATH = "Mobile/MBlit";

		private static Material copyMaterial;
		private static bool shaderResolved;
		private static Shader resolvedShader;

		/// <summary>Shader used for plain texture copies, or null when unavailable.</summary>
		public static Shader CopyShader
		{
			get
			{
				if (!shaderResolved)
				{
					shaderResolved = true;
					resolvedShader = Shader.Find(SHADER_NAME);
					if (resolvedShader == null)
					{
						resolvedShader = Resources.Load<Shader>(SHADER_RESOURCE_PATH);
					}
					if (resolvedShader == null)
					{
						Debug.LogWarning("[MBlit] No copy shader available; sprite readbacks will be blank.");
					}
				}
				return resolvedShader;
			}
		}

		/// <summary>Shared material wrapping <see cref="CopyShader"/>.</summary>
		public static Material CopyMaterial
		{
			get
			{
				if (copyMaterial == null)
				{
					Shader shader = CopyShader;
					if (shader == null)
					{
						return null;
					}
					copyMaterial = new Material(shader);
					copyMaterial.name = "MBlitCopy";
					copyMaterial.hideFlags = HideFlags.HideAndDontSave;
				}
				return copyMaterial;
			}
		}

		/// <summary>
		/// Copies <paramref name="source"/> into <paramref name="destination"/> with the
		/// explicit copy material, falling back to the implicit overload when no shader
		/// could be resolved at all.
		/// </summary>
		public static void Blit(Texture source, RenderTexture destination)
		{
			if (source == null || destination == null)
			{
				return;
			}
			Material material = CopyMaterial;
			if (material != null)
			{
				Graphics.Blit(source, destination, material);
				return;
			}
			Graphics.Blit(source, destination);
		}
	}
}
