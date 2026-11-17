// Bitmap-font variant of the TMP shader. Used by the four "handwriting" materials
// (BMREA, Notebook, Paskowy, Sunset-Friday) whose atlases are 1-bit masks rather than SDFs,
// so the alpha channel is already binary and only needs a bilinear-friendly threshold.
Shader "TextMeshPro/Bitmap"
{
	Properties
	{
		_MainTex ("Font Atlas", 2D) = "white" {}
		_FaceTex ("Face Texture", 2D) = "white" {}
		_FaceUVSpeedX ("Face UV Speed X", Range(-5, 5)) = 0
		_FaceUVSpeedY ("Face UV Speed Y", Range(-5, 5)) = 0
		[HDR] _FaceColor ("Face Color", Color) = (1,1,1,1)
		_FaceDilate ("Face Dilate", Range(-1, 1)) = 0
		[HDR] _OutlineColor ("Outline Color", Color) = (0,0,0,1)
		_OutlineTex ("Outline Texture", 2D) = "white" {}
		_OutlineUVSpeedX ("Outline UV Speed X", Range(-5, 5)) = 0
		_OutlineUVSpeedY ("Outline UV Speed Y", Range(-5, 5)) = 0
		_OutlineWidth ("Outline Thickness", Range(0, 1)) = 0
		_OutlineSoftness ("Outline Softness", Range(0, 1)) = 0
		_WeightNormal ("Weight Normal", Float) = 0
		_WeightBold ("Weight Bold", Float) = 0.5
		_ShaderFlags ("Flags", Float) = 0
		_ScaleRatioA ("Scale RatioA", Float) = 1
		_ScaleRatioB ("Scale RatioB", Float) = 1
		_ScaleRatioC ("Scale RatioC", Float) = 1
		_TextureWidth ("Texture Width", Float) = 512
		_TextureHeight ("Texture Height", Float) = 512
		_GradientScale ("Gradient Scale", Float) = 5
		_ScaleX ("Scale X", Float) = 1
		_ScaleY ("Scale Y", Float) = 1
		_Sharpness ("Sharpness", Range(-1, 1)) = 0
		_PerspectiveFilter ("Perspective Correction", Range(0, 1)) = 0.875
		_VertexOffsetX ("Vertex OffsetX", Float) = 0
		_VertexOffsetY ("Vertex OffsetY", Float) = 0
		_MaskCoord ("Mask Coordinates", Vector) = (0,0,32767,32767)
		_ClipRect ("Clip Rect", Vector) = (-32767,-32767,32767,32767)
		_MaskSoftnessX ("Mask SoftnessX", Float) = 0
		_MaskSoftnessY ("Mask SoftnessY", Float) = 0
		_StencilComp ("Stencil Comparison", Float) = 8
		_Stencil ("Stencil ID", Float) = 0
		_StencilOp ("Stencil Operation", Float) = 0
		_StencilWriteMask ("Stencil Write Mask", Float) = 255
		_StencilReadMask ("Stencil Read Mask", Float) = 255
		_CullMode ("Cull Mode", Float) = 0
		_ColorMask ("Color Mask", Float) = 15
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

		Stencil
		{
			Ref [_Stencil]
			Comp [_StencilComp]
			Pass [_StencilOp]
			ReadMask [_StencilReadMask]
			WriteMask [_StencilWriteMask]
		}

		Cull [_CullMode]
		Lighting Off
		ZWrite Off
		ZTest [unity_GUIZTestMode]
		Blend SrcAlpha OneMinusSrcAlpha
		ColorMask [_ColorMask]

		Pass
		{
			CGPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#pragma target 3.0
			#include "UnityCG.cginc"

			struct appdata_t
			{
				float4 vertex : POSITION;
				float4 color : COLOR;
				float2 texcoord0 : TEXCOORD0;
				UNITY_VERTEX_INPUT_INSTANCE_ID
			};

			struct v2f
			{
				float4 vertex : SV_POSITION;
				fixed4 color : COLOR;
				float2 uv : TEXCOORD0;
				float4 worldPosition : TEXCOORD1;
				float4 mask : TEXCOORD2;
				UNITY_VERTEX_OUTPUT_STEREO
			};

			sampler2D _MainTex;
			float4 _MainTex_ST;
			fixed4 _FaceColor;
			fixed4 _OutlineColor;
			float _FaceDilate;
			float _OutlineWidth;
			float _OutlineSoftness;
			float _ScaleRatioA;
			float _TextureWidth;
			float _TextureHeight;
			float4 _ClipRect;
			float _MaskSoftnessX;
			float _MaskSoftnessY;

			v2f vert (appdata_t v)
			{
				v2f o;
				UNITY_SETUP_INSTANCE_ID(v);
				UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
				o.worldPosition = v.vertex;
				o.vertex = UnityObjectToClipPos(v.vertex);
				o.uv = TRANSFORM_TEX(v.texcoord0, _MainTex);
				o.color = v.color;
				float2 maskZW = 0.25 / (0.25 * float2(_MaskSoftnessX, _MaskSoftnessY) + (1.0 / _ScaleRatioA));
				o.mask = float4(v.vertex.xy, maskZW);
				return o;
			}

			fixed4 frag (v2f i) : SV_Target
			{
				float a = tex2D(_MainTex, i.uv).a;

				// Bitmap atlases have no gradient to interpolate, so the only softening comes
				// from the screen-space derivative. Dilation is applied by biasing the
				// threshold instead of remapping the distance, which is what TMP does here.
				float w = max(fwidth(a) * 0.5, 0.0001);
				float threshold = 0.5 - _FaceDilate * 0.25 * _ScaleRatioA;
				float faceA = smoothstep(threshold - w, threshold + w, a);

				float outlineA = 0.0;
				if (_OutlineWidth > 0.0)
				{
					float outlineThreshold = 0.5 - (_FaceDilate + _OutlineWidth) * 0.25 * _ScaleRatioA;
					float soft = max(_OutlineSoftness * 0.25 * _ScaleRatioA, w);
					outlineA = smoothstep(outlineThreshold - soft, outlineThreshold + soft, a) * _OutlineColor.a;
				}

				fixed3 outlineRgb = _OutlineColor.rgb;
				float outlineAlpha = outlineA;
				if (outlineAlpha <= 0.0)
				{
					outlineRgb = _FaceColor.rgb;
					outlineAlpha = 0.0;
				}

				fixed3 rgb = lerp(outlineRgb, _FaceColor.rgb, faceA);
				float alpha = max(outlineAlpha, faceA);
				fixed4 col = fixed4(rgb * i.color.rgb, alpha * i.color.a);

				float2 inside = float2(
					step(_ClipRect.x, i.worldPosition.x) * step(i.worldPosition.x, _ClipRect.z),
					step(_ClipRect.y, i.worldPosition.y) * step(i.worldPosition.y, _ClipRect.w));
				float2 softness = max(_MaskSoftnessX, _MaskSoftnessY) * 0.5 + 0.0001;
				float2 feathered = saturate((inside - 0.5) / softness + 0.5);
				col.a *= feathered.x * feathered.y;

				col.a *= step(0.0001, _FaceColor.a);
				return col;
			}
			ENDCG
		}
	}

	Fallback "TextMeshPro/Mobile/Distance Field"
}
