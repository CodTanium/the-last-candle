

Shader "EffekseerMaterial/mat_eff_hit_himatsu" {

Properties{
	[Enum(UnityEngine.Rendering.BlendMode)] _BlendSrc("Blend Src", Float) = 0
	[Enum(UnityEngine.Rendering.BlendMode)] _BlendDst("Blend Dst", Float) = 0
	_BlendOp("Blend Op", Float) = 0
	_Cull("Cull", Float) = 0
	[Enum(UnityEngine.Rendering.CompareFunction)] _ZTest("ZTest Mode", Float) = 0
	[Toggle] _ZWrite("ZWrite", Float) = 0

	_efk_texture_275_Tex("Color (RGBA)", 2D) = "white" {}
_efk_texture_278_Tex("Color (RGBA)", 2D) = "white" {}
_efk_texture_461_Tex("Color (RGBA)", 2D) = "white" {}

}

SubShader{

Blend[_BlendSrc][_BlendDst]
BlendOp[_BlendOp]
ZTest[_ZTest]
ZWrite[_ZWrite]
Cull[_Cull]

	Pass {

		CGPROGRAM

		#define FLT_EPSILON 1.192092896e-07f
		
		float convertColorSpace;

		float3 PositivePow(float3 base, float3 power)
		{
			return pow(max(abs(base), float3(FLT_EPSILON, FLT_EPSILON, FLT_EPSILON)), power);
		}
		
		// based on http://chilliant.blogspot.com/2012/08/srgb-approximations-for-hlsl.html?m=1
		float3 SRGBToLinear(float3 c)
		{
			return min(c, c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878));
		}
		
		float4 SRGBToLinear(float4 c)
		{
			return float4(SRGBToLinear(c.rgb), c.a);
		}
		
		float3 LinearToSRGB(float3 c)
		{
			return max(1.055 * PositivePow(c, 0.416666667) - 0.055, 0.0);
		}
		
		float4 LinearToSRGB(float4 c)
		{
			return float4(LinearToSRGB(c.rgb), c.a);
		}
		
		float4 ConvertFromSRGBTexture(float4 c)
		{
		#if defined(UNITY_COLORSPACE_GAMMA)
			return c;
		#else
			if (convertColorSpace == 0.0f)
			{
				return c;
			}
			return LinearToSRGB(c);
		#endif
		}
		
		float4 ConvertToScreen(float4 c)
		{
		#if defined(UNITY_COLORSPACE_GAMMA)
			return c;
		#else
			if (convertColorSpace == 0.0f)
			{
				return c;
			}
			return SRGBToLinear(c);
		#endif
		}

		#define MOD fmod
		#define FRAC frac
		#define LERP lerp

		#pragma target 5.0
		#pragma vertex vert
		#pragma fragment frag
		#pragma multi_compile _ _MODEL_
		//PRAGMA_REFRACTION_FLAG
		//PRAGMA_LIT_FLAG

		#include "UnityCG.cginc"

		#if _MATERIAL_REFRACTION_
		sampler2D _BackTex;
		#endif
		sampler2D _depthTex;

		sampler2D _efk_texture_275_Tex;
sampler2D _efk_texture_278_Tex;
sampler2D _efk_texture_461_Tex;


		float4 efk_uniform_624;
float4 efk_uniform_1637;


		#if _MODEL_

		struct SimpleVertex
		{
			float3 Pos;
			float3 Normal;
			float3 Binormal;
			float3 Tangent;
			float2 UV;
			float4 Color;
		};
	
		struct ModelParameter
		{
			float4x4 Mat;
			float4 UV;
			float4 Color;
			int Time;
		};

		struct ModelParameter2
		{
			float4 AlphaUV;
			float4 DistortionUV;
			float4 BlendUV;
			float4 BlendAlphaUV;
			float4 BlendDistortionUV;
			float FlipbookIndexAndNextRate;
			float AlphaThreshold;
			float ViewOffsetDistance;
			float2 ParticleTime;
		};
	
		StructuredBuffer<float4> buf_customData1;
		//%CUSTOM_BUF2%

		StructuredBuffer<SimpleVertex> buf_vertex;
		StructuredBuffer<int> buf_index;
	
		StructuredBuffer<ModelParameter> buf_model_parameter;
		StructuredBuffer<ModelParameter2> buf_model_parameter2;
		StructuredBuffer<int> buf_vertex_offsets;
		StructuredBuffer<int> buf_index_offsets;

		#else

		struct Vertex
		{
			float3 Pos;
			float4 Color;
			float3 Normal;
			float3 Tangent;
			float2 UV1;
			float2 UV2;
			float2 ParticleTime;
			float CustomData1;
			//%CUSTOM_VS_INPUT2%
		};

		StructuredBuffer<Vertex> buf_vertex;
		float buf_offset;

		#endif

		struct ps_input
		{
			float4 Position		: SV_POSITION;
			float4 VColor		: COLOR;
			float2 UV1		: TEXCOORD0;
			float2 UV2		: TEXCOORD1;
			float3 WorldP	: TEXCOORD2;
			float3 WorldN : TEXCOORD3;
			float3 WorldT : TEXCOORD4;
			float3 WorldB : TEXCOORD5;
			float4 PosP : TEXCOORD6;
			float2 ParticleTime : TEXCOORD7;
			//float2 ScreenUV : TEXCOORD6;
			float CustomData1 : TEXCOORD8;
			//%CUSTOM_VSPS_INOUT2%
		};

		float4 lightDirection;
		float4 lightColor;
		float4 lightAmbientColor;
		float4 predefined_uniform;
		float4 reconstructionParam1;
		float4 reconstructionParam2;

		float2 GetUV(float2 uv)
		{
			uv.y = 1.0 - uv.y;
			return uv;
		}
		
		float2 GetUVBack(float2 uv)
		{
			uv.y = uv.y;
			return uv;
		}

		float CalcDepthFade(float2 screenUV, float meshZ, float softParticleParam)
		{
			float backgroundZ = tex2D(_depthTex, GetUVBack(screenUV)).x;
			float distance = softParticleParam * predefined_uniform.y;
			float2 rescale = reconstructionParam1.xy;
			float4 params = reconstructionParam2;

			float2 zs = float2(backgroundZ * rescale.x + rescale.y, meshZ);

			float2 depth = (zs * params.w - params.y) / (params.x - zs* params.z);
			float dir = sign(depth.x);
			depth *= dir;
			return min(max((depth.x - depth.y) / distance, 0.0), 1.0);
		}

		

		ps_input vert(uint id : SV_VertexID, uint inst : SV_InstanceID)
		{
			// Unity
			float4 cameraPosition = float4(UNITY_MATRIX_V[3].xyzw);

			#if _MODEL_

			uint v_id = id;
	
			float4x4 buf_matrix = buf_model_parameter[inst].Mat;
			float4 buf_uv = buf_model_parameter[inst].UV;
			float4 buf_color = buf_model_parameter[inst].Color;
			float2 particleTime = buf_model_parameter2[inst].ParticleTime;
			float buf_vertex_offset = buf_vertex_offsets[buf_model_parameter[inst].Time];
			float buf_index_offset = buf_index_offsets[buf_model_parameter[inst].Time];
	
			SimpleVertex Input = buf_vertex[buf_index[v_id + buf_index_offset] + buf_vertex_offset];


			float3 localPos = Input.Pos;
			

			#else

			int qind = (id) / 6;
			int vind = (id) % 6;

			int v_offset[6];
			v_offset[0] = 2;
			v_offset[1] = 1;
			v_offset[2] = 0;
			v_offset[3] = 1;
			v_offset[4] = 2;
			v_offset[5] = 3;

			Vertex Input = buf_vertex[buf_offset + qind * 4 + v_offset[vind]];

			#endif

			ps_input Output;

			#if _MODEL_
			float3x3 matRotModel = (float3x3)buf_matrix;
			float3 worldPos = mul(buf_matrix, float4(localPos, 1.0f)).xyz;
			float3 worldNormal = normalize(mul(matRotModel, Input.Normal));
			float3 worldTangent = normalize(mul(matRotModel, Input.Tangent));
			float3 worldBinormal = cross(worldNormal, worldTangent);
			#else
			float3 worldPos = Input.Pos;
			float3 worldNormal = Input.Normal;
			float3 worldTangent = Input.Tangent;
			float3 worldBinormal = cross(worldNormal, worldTangent);
			#endif
		
			#if _MODEL_
			float3 objectScale = float3(1.0, 1.0, 1.0);
			objectScale.x = length(mul(matRotModel, float3(1.0, 0.0, 0.0)));
			objectScale.y = length(mul(matRotModel, float3(0.0, 1.0, 0.0)));
			objectScale.z = length(mul(matRotModel, float3(0.0, 0.0, 1.0)));
			#else
			float3 objectScale = float3(1.0, 1.0, 1.0);
			#endif

			// UV
			#if _MODEL_
			float2 uv1 = Input.UV.xy * buf_uv.zw + buf_uv.xy;
			float2 uv2 = Input.UV.xy * buf_uv.zw + buf_uv.xy;
			#else
			float2 uv1 = Input.UV1;
			float2 uv2 = Input.UV2;
			#endif

			// NBT
			Output.WorldN = worldNormal;
			Output.WorldB = worldBinormal;
			Output.WorldT = worldTangent;
		
			float3 pixelNormalDir = worldNormal;

			#if _MODEL_
			float4 vcolor = Input.Color * buf_color;
			#else
			float4 vcolor = Input.Color;
			Output.ParticleTime = Input.ParticleTime;
			float2 particleTime = Input.ParticleTime;
			#endif

			// Dummy
			bool isFrontFace = false;
			float2 screenUV = float2(0.0, 0.0);
			float meshZ =  0.0f;

			#if _MODEL_
float customData1 = buf_customData1[inst].x;
#else
float customData1 = Input.CustomData1;
#endif


float val0=customData1.x;
float val1=(val0*float(-1.0));
float val2=0.25;
float2 temp_2 = uv1;
float2 temp_1 = float2(0.5,0.5);
float temp_0 = val2;
float temp_3 = float(6.28318);
float temp_4 = (temp_3*temp_0);
float temp_5 = sin(temp_4);
float temp_6 = (temp_3*temp_0);
float temp_7 = cos(temp_6);
float temp_8 = float(0.0);
float temp_9 = (temp_8-temp_5);
float2 temp_10 = float2(temp_7,temp_9);
float2 temp_11 = float2(temp_5,temp_7);
float2 temp_12 = (temp_2-temp_1);
float temp_13 = dot(temp_10,temp_12);
float2 temp_14 = (temp_2-temp_1);
float temp_15 = dot(temp_11,temp_14);
float2 temp_16 = float2(temp_13,temp_15);
float2 val3 = (temp_16+temp_1);
float4 val10 = ConvertFromSRGBTexture(tex2Dlod(_efk_texture_275_Tex,float4(GetUV(val3),0,0)));
float val6=val10.x;
float3 val5=val10.xyz;
float val11=0.75;
float2 temp_19 = uv1;
float2 temp_18 = float2(0.5,0.5);
float temp_17 = val11;
float temp_20 = float(6.28318);
float temp_21 = (temp_20*temp_17);
float temp_22 = sin(temp_21);
float temp_23 = (temp_20*temp_17);
float temp_24 = cos(temp_23);
float temp_25 = float(0.0);
float temp_26 = (temp_25-temp_22);
float2 temp_27 = float2(temp_24,temp_26);
float2 temp_28 = float2(temp_22,temp_24);
float2 temp_29 = (temp_19-temp_18);
float temp_30 = dot(temp_27,temp_29);
float2 temp_31 = (temp_19-temp_18);
float temp_32 = dot(temp_28,temp_31);
float2 temp_33 = float2(temp_30,temp_32);
float2 val12 = (temp_33+temp_18);
float4 val18 = ConvertFromSRGBTexture(tex2Dlod(_efk_texture_275_Tex,float4(GetUV(val12),0,0)));
float val14=val18.x;
float3 val13=val18.xyz;
float val19=(val14*val6);
float val20=(val19*float(3.0));
float2 val21=float2(3.13,-2.01);
float val22=0.5;
float2 temp_36 = uv1;
float2 temp_35 = float2(0.5,0.5);
float temp_34 = val22;
float temp_37 = float(6.28318);
float temp_38 = (temp_37*temp_34);
float temp_39 = sin(temp_38);
float temp_40 = (temp_37*temp_34);
float temp_41 = cos(temp_40);
float temp_42 = float(0.0);
float temp_43 = (temp_42-temp_39);
float2 temp_44 = float2(temp_41,temp_43);
float2 temp_45 = float2(temp_39,temp_41);
float2 temp_46 = (temp_36-temp_35);
float temp_47 = dot(temp_44,temp_46);
float2 temp_48 = (temp_36-temp_35);
float temp_49 = dot(temp_45,temp_48);
float2 temp_50 = float2(temp_47,temp_49);
float2 val23 = (temp_50+temp_35);
float4 val29 = ConvertFromSRGBTexture(tex2Dlod(_efk_texture_275_Tex,float4(GetUV(val23),0,0)));
float3 val24=val29.xyz;
float4 val30_CompMask=float4(val24.x,val24.y,val24.z, 1.0);
float2 val30=val30_CompMask.xy;
float2 val31=(val30+float(0.1));
float2 val32=float2(0.0,1.03);
float2 val33=float2(2.0,0.005);
float2 val34=uv1;
float2 val35=(val34*val33);
float2 val36=(val35+val32);
float4 val43 = ConvertFromSRGBTexture(tex2Dlod(_efk_texture_278_Tex,float4(GetUV(val36),0,0)));
float3 val38=val43.xyz;
float4 val44_CompMask=float4(val38.x,val38.y,val38.z, 1.0);
float2 val44=val44_CompMask.xy;
float2 val45=(val44*val31);
float2 val46=(val45*float(2.5));
float2 val47=(val46*float2(val20,val20));
float2 val48=float2(1.0,3.0);
float2 val49=uv1;
float2 val50=(val49*val48);
float2 val51=(val50+val47);
float2 val52=(val51+val21);
float4 val59 = ConvertFromSRGBTexture(tex2Dlod(_efk_texture_461_Tex,float4(GetUV(val52),0,0)));
float3 val54=val59.xyz;
float temp_51 = float(1.0);
float temp_52=float4(temp_51,temp_51,temp_51,temp_51).x;
float3 val60 = pow(val54,float3(temp_52,temp_52,temp_52));
float3 val61=(val60*float3(val20,val20,val20));
float3 val62=(val61+float(-0.19));
float3 val63= clamp(val62,float(0.0),float(10.0));
float3 val64=(val63+float3(val1,val1,val1));
float3 val65= clamp(val64,float(0.0),float(1.0));
float val66=efk_uniform_624.x;
float3 val67= vcolor.xyz;
float3 val72=efk_uniform_1637.xyz;
float3 val73=(val72/float(255.0));
float3 val74=(val73*val67);
float3 val75=(val74*float3(val66,val66,val66));
float3 normalDir = float3(0.5,0.5,1.0);
float3 worldPositionOffset = float3(0.0,0.0,0.0);
float3 baseColor = float3(0.0,0.0,0.0);
float3 emissive = val75;
float metallic = float(0.5);
float roughness = float(0.5);
float ambientOcclusion = float(1.0);
float opacity = val65.x;
float opacityMask = float(1.0);
float refraction = float(0.0);


Output.CustomData1 = customData1;

			worldPos = worldPos + worldPositionOffset;

			// Unity Ext
			float4 cameraPos = mul(UNITY_MATRIX_V, float4(worldPos, 1.0f));
			cameraPos = cameraPos / cameraPos.w;
			Output.Position = mul(UNITY_MATRIX_VP, float4(worldPos, 1.0f));
		
			Output.WorldP = worldPos;
			Output.VColor = vcolor;
			Output.UV1 = uv1;
			Output.UV2 = uv2;
			Output.PosP = Output.Position;
			Output.ParticleTime = particleTime;
			// Output.ScreenUV = Output.Position.xy / Output.Position.w;
			// Output.ScreenUV.xy = float2(Output.ScreenUV.x + 1.0, 1.0 - Output.ScreenUV.y) * 0.5;
		
			return Output;
		}
		
		#ifdef _MATERIAL_LIT_
		
		#define lightScale 3.14
		
		float calcD_GGX(float roughness, float dotNH)
		{
			float alpha = roughness*roughness;
			float alphaSqr = alpha*alpha;
			float pi = 3.14159;
			float denom = dotNH * dotNH *(alphaSqr-1.0) + 1.0;
			return (alpha / denom) * (alpha / denom) / pi;
		}
		
		float calcF(float F0, float dotLH)
		{
			float dotLH5 = pow(1.0-dotLH,5.0);
			return F0 + (1.0-F0)*(dotLH5);
		}
		
		float calcG_Schlick(float roughness, float dotNV, float dotNL)
		{
			// UE4
			float k = (roughness + 1.0) * (roughness + 1.0) / 8.0;
			// float k = roughness * roughness / 2.0;
		
			float gV = dotNV*(1.0 - k) + k;
			float gL = dotNL*(1.0 - k) + k;
		
			return 1.0 / (gV * gL);
		}
		
		float calcLightingGGX(float3 N, float3 V, float3 L, float roughness, float F0)
		{
			float3 H = normalize(V+L);
		
			float dotNL = saturate( dot(N,L) );
			float dotLH = saturate( dot(L,H) );
			float dotNH = saturate( dot(N,H) ) - 0.001;
			float dotNV = saturate( dot(N,V) ) + 0.001;
		
			float D = calcD_GGX(roughness, dotNH);
			float F = calcF(F0, dotLH);
			float G = calcG_Schlick(roughness, dotNV, dotNL);
		
			return dotNL * D * F * G / 4.0;
		}
		
		float3 calcDirectionalLightDiffuseColor(float3 diffuseColor, float3 normal, float3 lightDir, float ao)
		{
			float3 color = float3(0.0,0.0,0.0);
		
			float NoL = dot(normal,lightDir);
			color.xyz = lightColor.xyz * lightScale * max(NoL,0.0) * ao / 3.14;
			color.xyz = color.xyz * diffuseColor.xyz;
			return color;
		}
		
		#endif
		
		float4 frag(ps_input Input, bool face : SV_IsFrontFace) : COLOR
		{
			// Unity
			float4 cameraPosition = float4(_WorldSpaceCameraPos, 1.0);
			float4x4 cameraMat = UNITY_MATRIX_V;

			float2 uv1 = Input.UV1;
			float2 uv2 = Input.UV2;
			float3 worldPos = Input.WorldP;
			float3 worldNormal = Input.WorldN;
			float3 worldBinormal = Input.WorldB;
			float3 worldTangent = Input.WorldT;
		
			float3 pixelNormalDir = worldNormal;
			float4 vcolor = Input.VColor;
			float2 screenUV = Input.PosP.xy / Input.PosP.w;
			float meshZ =  Input.PosP.z / Input.PosP.w;
			screenUV.xy = float2(screenUV.x + 1.0, 1.0 - screenUV.y) * 0.5;
			float2 particleTime = Input.ParticleTime;
			bool isFrontFace = face;

			float3 objectScale = float3(1.0, 1.0, 1.0);
		
			float customData1 = Input.CustomData1;

float val0=customData1.x;
float val1=(val0*float(-1.0));
float val2=0.25;
float2 temp_2 = uv1;
float2 temp_1 = float2(0.5,0.5);
float temp_0 = val2;
float temp_3 = float(6.28318);
float temp_4 = (temp_3*temp_0);
float temp_5 = sin(temp_4);
float temp_6 = (temp_3*temp_0);
float temp_7 = cos(temp_6);
float temp_8 = float(0.0);
float temp_9 = (temp_8-temp_5);
float2 temp_10 = float2(temp_7,temp_9);
float2 temp_11 = float2(temp_5,temp_7);
float2 temp_12 = (temp_2-temp_1);
float temp_13 = dot(temp_10,temp_12);
float2 temp_14 = (temp_2-temp_1);
float temp_15 = dot(temp_11,temp_14);
float2 temp_16 = float2(temp_13,temp_15);
float2 val3 = (temp_16+temp_1);
float4 val10 = ConvertFromSRGBTexture(tex2D(_efk_texture_275_Tex,GetUV(val3)));
float val6=val10.x;
float3 val5=val10.xyz;
float val11=0.75;
float2 temp_19 = uv1;
float2 temp_18 = float2(0.5,0.5);
float temp_17 = val11;
float temp_20 = float(6.28318);
float temp_21 = (temp_20*temp_17);
float temp_22 = sin(temp_21);
float temp_23 = (temp_20*temp_17);
float temp_24 = cos(temp_23);
float temp_25 = float(0.0);
float temp_26 = (temp_25-temp_22);
float2 temp_27 = float2(temp_24,temp_26);
float2 temp_28 = float2(temp_22,temp_24);
float2 temp_29 = (temp_19-temp_18);
float temp_30 = dot(temp_27,temp_29);
float2 temp_31 = (temp_19-temp_18);
float temp_32 = dot(temp_28,temp_31);
float2 temp_33 = float2(temp_30,temp_32);
float2 val12 = (temp_33+temp_18);
float4 val18 = ConvertFromSRGBTexture(tex2D(_efk_texture_275_Tex,GetUV(val12)));
float val14=val18.x;
float3 val13=val18.xyz;
float val19=(val14*val6);
float val20=(val19*float(3.0));
float2 val21=float2(3.13,-2.01);
float val22=0.5;
float2 temp_36 = uv1;
float2 temp_35 = float2(0.5,0.5);
float temp_34 = val22;
float temp_37 = float(6.28318);
float temp_38 = (temp_37*temp_34);
float temp_39 = sin(temp_38);
float temp_40 = (temp_37*temp_34);
float temp_41 = cos(temp_40);
float temp_42 = float(0.0);
float temp_43 = (temp_42-temp_39);
float2 temp_44 = float2(temp_41,temp_43);
float2 temp_45 = float2(temp_39,temp_41);
float2 temp_46 = (temp_36-temp_35);
float temp_47 = dot(temp_44,temp_46);
float2 temp_48 = (temp_36-temp_35);
float temp_49 = dot(temp_45,temp_48);
float2 temp_50 = float2(temp_47,temp_49);
float2 val23 = (temp_50+temp_35);
float4 val29 = ConvertFromSRGBTexture(tex2D(_efk_texture_275_Tex,GetUV(val23)));
float3 val24=val29.xyz;
float4 val30_CompMask=float4(val24.x,val24.y,val24.z, 1.0);
float2 val30=val30_CompMask.xy;
float2 val31=(val30+float(0.1));
float2 val32=float2(0.0,1.03);
float2 val33=float2(2.0,0.005);
float2 val34=uv1;
float2 val35=(val34*val33);
float2 val36=(val35+val32);
float4 val43 = ConvertFromSRGBTexture(tex2D(_efk_texture_278_Tex,GetUV(val36)));
float3 val38=val43.xyz;
float4 val44_CompMask=float4(val38.x,val38.y,val38.z, 1.0);
float2 val44=val44_CompMask.xy;
float2 val45=(val44*val31);
float2 val46=(val45*float(2.5));
float2 val47=(val46*float2(val20,val20));
float2 val48=float2(1.0,3.0);
float2 val49=uv1;
float2 val50=(val49*val48);
float2 val51=(val50+val47);
float2 val52=(val51+val21);
float4 val59 = ConvertFromSRGBTexture(tex2D(_efk_texture_461_Tex,GetUV(val52)));
float3 val54=val59.xyz;
float temp_51 = float(1.0);
float temp_52=float4(temp_51,temp_51,temp_51,temp_51).x;
float3 val60 = pow(val54,float3(temp_52,temp_52,temp_52));
float3 val61=(val60*float3(val20,val20,val20));
float3 val62=(val61+float(-0.19));
float3 val63= clamp(val62,float(0.0),float(10.0));
float3 val64=(val63+float3(val1,val1,val1));
float3 val65= clamp(val64,float(0.0),float(1.0));
float val66=efk_uniform_624.x;
float3 val67= vcolor.xyz;
float3 val72=efk_uniform_1637.xyz;
float3 val73=(val72/float(255.0));
float3 val74=(val73*val67);
float3 val75=(val74*float3(val66,val66,val66));
float3 normalDir = float3(0.5,0.5,1.0);
float3 worldPositionOffset = float3(0.0,0.0,0.0);
float3 baseColor = float3(0.0,0.0,0.0);
float3 emissive = val75;
float metallic = float(0.5);
float roughness = float(0.5);
float ambientOcclusion = float(1.0);
float opacity = val65.x;
float opacityMask = float(1.0);
float refraction = float(0.0);




			#if _MATERIAL_REFRACTION_
			float airRefraction = 1.0;
			float3 dir = mul((float3x3)cameraMat, pixelNormalDir);
			dir.y = -dir.y;

			float2 distortUV = 	dir.xy * (refraction - airRefraction);

			distortUV += screenUV;
			distortUV = GetUVBack(distortUV);	

			float4 bg = tex2D(_BackTex, distortUV);
			float4 Output = bg;

			if(opacityMask <= 0.0) discard;
			if(opacity <= 0.0) discard;

			return Output;

			#elif defined(_MATERIAL_LIT_)
			float3 viewDir = normalize(cameraPosition.xyz - worldPos);
			float3 diffuse = calcDirectionalLightDiffuseColor(baseColor, pixelNormalDir, lightDirection.xyz, ambientOcclusion);
			float3 specular = lightColor.xyz * lightScale * calcLightingGGX(pixelNormalDir, viewDir, lightDirection.xyz, roughness, 0.9);
		
			float4 Output =  float4(metallic * specular + (1.0 - metallic) * diffuse + baseColor * lightAmbientColor.xyz * ambientOcclusion, opacity);
			Output.xyz = Output.xyz + emissive.xyz;
		
			if(opacityMask <= 0.0) discard;
			if(opacity <= 0.0) discard;
		
			return ConvertToScreen(Output);

			#else

			float4 Output = float4(emissive, opacity);
		
			if(opacityMask <= 0.0f) discard;
			if(opacity <= 0.0) discard;
		
			return ConvertToScreen(Output);
			#endif
		}

		ENDCG
	}

}

Fallback Off

}

