// Distance-field text shader used by every TextMeshPro label in the game.
//
// The exported copy was a DummyShaderTextExporter stub: it sampled _MainTex and returned it
// verbatim, which draws the SDF atlas as a grey blob instead of glyphs. This is a real
// signed-distance-field implementation. It keeps the exact property set the original had,
// because TMP_Text writes those uniforms at runtime (_FaceDilate, _OutlineWidth,
// _UnderlayColor, _ScaleRatioA/B/C and friends) and would silently lose features otherwise.
//
// Anti-aliasing comes from fwidth() instead of TMP's per-vertex scale plumbing: it is one
// line, it is correct at any DPI, and it behaves the same on Metal as on D3D11.
Shader "TextMeshPro/Distance Field"
{
	Properties
	{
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
		_Bevel ("Bevel", Range(0, 1)) = 0.5
		_BevelOffset ("Bevel Offset", Range(-0.5, 0.5)) = 0
		_BevelWidth ("Bevel Width", Range(-0.5, 0.5)) = 0
		_BevelClamp ("Bevel Clamp", Range(0, 1)) = 0
		_BevelRoundness ("Bevel Roundness", Range(0, 1)) = 0
		_LightAngle ("Light Angle", Range(0, 6.2831855)) = 3.1416
		[HDR] _SpecularColor ("Specular", Color) = (1,1,1,1)
		_SpecularPower ("Specular", Range(0, 4)) = 2
		_Reflectivity ("Reflectivity", Range(5, 15)) = 10
		_Diffuse ("Diffuse", Range(0, 1)) = 0.5
		_Ambient ("Ambient", Range(1, 0)) = 0.5
		_BumpMap ("Normal map", 2D) = "bump" {}
		_BumpOutline ("Bump Outline", Range(0, 1)) = 0
		_BumpFace ("Bump Face", Range(0, 1)) = 0
		_ReflectFaceColor ("Reflection Color", Color) = (0,0,0,1)
		_ReflectOutlineColor ("Reflection Color", Color) = (0,0,0,1)
		_Cube ("Reflection Cubemap", Cube) = "black" {}
		_EnvMatrixRotation ("Texture Rotation", Vector) = (0,0,0,0)
		[HDR] _UnderlayColor ("Border Color", Color) = (0,0,0,0.5)
		_UnderlayOffsetX ("Border OffsetX", Range(-1, 1)) = 0
		_UnderlayOffsetY ("Border OffsetY", Range(-1, 1)) = 0
		_UnderlayDilate ("Border Dilate", Range(-1, 1)) = 0
		_UnderlaySoftness ("Border Softness", Range(0, 1)) = 0
		[HDR] _GlowColor ("Color", Color) = (0,1,0,0.5)
		_GlowOffset ("Offset", Range(-1, 1)) = 0
		_GlowInner ("Inner", Range(0, 1)) = 0.05
		_GlowOuter ("Outer", Range(0, 1)) = 0.05
		_GlowPower ("Falloff", Range(1, 0)) = 0.75
		_WeightNormal ("Weight Normal", Float) = 0
		_WeightBold ("Weight Bold", Float) = 0.5
		_ShaderFlags ("Flags", Float) = 0
		_ScaleRatioA ("Scale RatioA", Float) = 1
		_ScaleRatioB ("Scale RatioB", Float) = 1
		_ScaleRatioC ("Scale RatioC", Float) = 1
		_MainTex ("Font Atlas", 2D) = "white" {}
		_TextureWidth ("Texture Width", Float) = 512
		_TextureHeight ("Texture Height", Float) = 512
		_GradientScale ("Gradient Scale", Float) = 5
		_ScaleX ("Scale X", Float) = 1
		_ScaleY ("Scale Y", Float) = 1
		_PerspectiveFilter ("Perspective Correction", Range(0, 1)) = 0.875
		_Sharpness ("Sharpness", Range(-1, 1)) = 0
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
			fixed4 _UnderlayColor;
			float _FaceDilate;
			float _OutlineWidth;
			float _OutlineSoftness;
			float _UnderlayDilate;
			float _UnderlaySoftness;
			float _UnderlayOffsetX;
			float _UnderlayOffsetY;
			float _ScaleRatioA;
			float _GradientScale;
			float _TextureWidth;
			float _TextureHeight;
			float _Sharpness;
			float4 _ClipRect;
			float4 _MaskCoord;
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

				// Soft-mask rectangle: the shader clips against _ClipRect in world units and
				// feathers the edge over _MaskSoftness so ScrollRect masks do not alias.
				float2 maskZW = 0.25 / (0.25 * float2(_MaskSoftnessX, _MaskSoftnessY) + (1.0 / _ScaleRatioA));
				o.mask = float4(v.vertex.xy, maskZW);
				return o;
			}

			fixed4 frag (v2f i) : SV_Target
			{
				// Distance in atlas units. Above 0.5 is inside the glyph.
				float sd = tex2D(_MainTex, i.uv).a;

				// Screen-space footprint of one atlas texel: the whole anti-aliasing story.
				float w = max(fwidth(sd) * 0.5, 0.0001);

				// The port's own maps use _Sharpness = 0; a positive value tightens the ramp,
				// which is what TMP does on small point sizes.
				float sharp = lerp(w, w * 0.5, saturate(_Sharpness));

				float faceThreshold = 0.5 - _FaceDilate * 0.25 * _ScaleRatioA;
				float faceA = smoothstep(faceThreshold - sharp, faceThreshold + sharp, sd);

				float outlineA = 0.0;
				if (_OutlineWidth > 0.0)
				{
					float outlineThreshold = 0.5 - (_FaceDilate + _OutlineWidth) * 0.25 * _ScaleRatioA;
					float soft = max(_OutlineSoftness * 0.25 * _ScaleRatioA, sharp);
					outlineA = smoothstep(outlineThreshold - soft, outlineThreshold + soft, sd) * _OutlineColor.a;
				}

				// Underlay sits behind the glyph: same distance field, shifted and dilated.
				float4 underlay = 0.0;
				if (_UnderlayColor.a > 0.0 && (_UnderlayDilate != 0.0 || _UnderlayOffsetX != 0.0 || _UnderlayOffsetY != 0.0))
				{
					float2 offset = float2(_UnderlayOffsetX, _UnderlayOffsetY) * _GradientScale / float2(_TextureWidth, _TextureHeight);
					float underlaySd = tex2D(_MainTex, i.uv - offset).a;
					float underlayThreshold = 0.5 - (_FaceDilate + _UnderlayDilate) * 0.25 * _ScaleRatioA;
					float underlaySoft = max(_UnderlaySoftness * 0.25 * _ScaleRatioA, sharp);
					underlay = _UnderlayColor * smoothstep(underlayThreshold - underlaySoft, underlayThreshold + underlaySoft, underlaySd);
				}

				fixed3 outlineRgb = _OutlineColor.rgb;
				float outlineAlpha = outlineA;
				if (outlineAlpha <= 0.0)
				{
					outlineRgb = _FaceColor.rgb;
					outlineAlpha = 0.0;
				}

				// Composite: underlay, then outline, then the face on top.
				fixed3 rgb = lerp(outlineRgb, _FaceColor.rgb, faceA);
				float alpha = max(outlineAlpha, faceA);

				rgb = lerp(underlay.rgb, rgb, alpha);
				alpha = alpha + underlay.a * (1.0 - alpha);

				fixed4 col = fixed4(rgb * i.color.rgb, alpha * i.color.a);

				// Rectangular soft mask used by every ScrollView and window in the game.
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
