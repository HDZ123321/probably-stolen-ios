Shader "Emporium/ScratchBrushPixel"
{
	Properties
	{
		_Coord ("Coord", Vector) = (0,0,0,0)
		_Radius ("Radius", Float) = 10
		_TexSize ("TexSize", Vector) = (56,56,0,0)
		_EdgeSoftness ("Edge Softness", Float) = 2
		_BrushTex ("Brush Texture (optional)", 2D) = "white" {}
		_UseTexture ("Use Texture", Float) = 0
		_ScratchCount ("Number of Scratches", Float) = 3
	}

	SubShader
	{
		Tags
		{
			"Queue" = "Transparent"
			"RenderType" = "Transparent"
			"IgnoreProjector" = "True"
		}

		Cull Off
		Lighting Off
		ZWrite Off
		ZTest Always
		Blend One One

		Pass
		{
			CGPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#pragma target 2.0

			float4 _Coord;
			float _Radius;
			float4 _TexSize;
			float _EdgeSoftness;
			sampler2D _BrushTex;
			float _UseTexture;
			float _ScratchCount;

			struct appdata_t
			{
				float4 vertex : POSITION;
			};

			struct v2f
			{
				float4 pos : SV_POSITION;
				float2 pixel : TEXCOORD0;
			};

			v2f vert(appdata_t v)
			{
				v2f OUT;
				OUT.pos = UnityObjectToClipPos(v.vertex);
				OUT.pixel = v.vertex.xy * _TexSize.xy;
				return OUT;
			}

			fixed4 frag(v2f IN) : SV_Target
			{
				float2 delta = IN.pixel - _Coord.xy;
				float dist = length(delta);
				float softness = max(_EdgeSoftness, 0.001);
				float shape = 1.0 - smoothstep(_Radius - softness, _Radius, dist);

				if (_UseTexture > 0.5)
				{
					float2 brushUV = delta / max(_Radius * 2.0, 0.001) + 0.5;
					float4 brush = tex2D(_BrushTex, brushUV);
					shape *= brush.a * brush.r;
				}

				shape = saturate(shape);
				return fixed4(shape, shape, shape, shape);
			}
			ENDCG
		}
	}

	Fallback Off
}
