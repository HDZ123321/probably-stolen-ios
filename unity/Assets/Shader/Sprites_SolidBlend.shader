Shader "Sprites/SolidBlend"
{
	Properties
	{
		[PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
		_Color ("Tint", Color) = (1,1,1,1)
		_SolidColor ("Solid Color", Color) = (0,0,0,1)
		_SolidBlend ("Solid Blend", Range(0,1)) = 0
		[MaterialToggle] PixelSnap ("Pixel snap", Float) = 0
		[HideInInspector] _RendererColor ("RendererColor", Color) = (1,1,1,1)
		[HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
		[PerRendererData] _AlphaTex ("External Alpha", 2D) = "white" {}
		[PerRendererData] _EnableExternalAlpha ("Enable External Alpha", Float) = 0
	}

	SubShader
	{
		Tags
		{
			"Queue" = "Transparent"
			"IgnoreProjector" = "True"
			"RenderType" = "Transparent"
			"PreviewType" = "Plane"
			"CanUseSpriteAtlas" = "True"
		}

		Cull Off
		Lighting Off
		ZWrite Off
		Blend One OneMinusSrcAlpha

		Pass
		{
			CGPROGRAM
			#pragma vertex SpriteVert
			#pragma fragment SpriteFrag
			#pragma target 2.0
			#pragma multi_compile_instancing
			#pragma multi_compile_local _ PIXELSNAP_ON
			#pragma multi_compile _ ETC1_EXTERNAL_ALPHA
			#include "UnitySprites.cginc"

			float4 _SolidColor;
			float _SolidBlend;

			fixed4 SampleSpriteTexture(float2 uv)
			{
				fixed4 color = tex2D(_MainTex, uv);
				#if ETC1_EXTERNAL_ALPHA
				color.a = tex2D(_AlphaTex, uv).r;
				#endif
				return color;
			}

			v2f SpriteVert(appdata_t IN)
			{
				v2f OUT;
				UNITY_SETUP_INSTANCE_ID(IN);
				UNITY_TRANSFER_INSTANCE_ID(IN, OUT);

				#ifdef PIXELSNAP_ON
				OUT.vertex = UnityPixelSnap(UnityObjectToClipPos(IN.vertex));
				#else
				OUT.vertex = UnityObjectToClipPos(IN.vertex);
				#endif

				OUT.texcoord = IN.texcoord;
				OUT.color = IN.color * _Color * _RendererColor;
				return OUT;
			}

			fixed4 SpriteFrag(v2f IN) : SV_Target
			{
				UNITY_SETUP_INSTANCE_ID(IN);
				fixed4 c = SampleSpriteTexture(IN.texcoord) * IN.color;
				fixed3 solid = _SolidColor.rgb;
				fixed blend = saturate(_SolidBlend);
				fixed alphaMask = step(0.001, c.a);
				fixed3 rgb = lerp(c.rgb, solid, blend * alphaMask);
				c.rgb = rgb * c.a;
				return c;
			}
			ENDCG
		}
	}

	Fallback "Sprites/Default"
}
