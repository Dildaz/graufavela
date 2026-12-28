Shader "Atlas/Mar/Espuma na Areia Mobile" {
	Properties {
		_WaterDetail ("Ondulacao e espuma", 2D) = "gray" {}
		_CoastMask ("Costa e pedras", 2D) = "white" {}
		_BeachMask ("Praia detalhada", 2D) = "white" {}
		_CoastRect ("Area da costa", Vector) = (0,0,1,1)
		_BeachRect ("Area da praia", Vector) = (0,0,1,1)
		_DeepColor ("Agua profunda", Vector) = (0.025,0.16,0.22,1)
		_ShallowColor ("Agua rasa", Vector) = (0.08,0.5,0.43,1)
		_FoamColor ("Espuma", Vector) = (0.87,0.94,0.9,1)
		_WaveHeight ("Altura", Float) = 0.18
		_Speed ("Velocidade", Float) = 1
		_FoamWidth ("Largura da espuma", Float) = 2.4
		_FoamStrength ("Espuma", Float) = 0.85
		_NormalStrength ("Relevo", Float) = 0.7
		_Runup ("Avanco na areia", Float) = 3.4
		_ReflectionStrength ("Reflexo do ceu", Range(0, 1)) = 0.38
	}
	//DummyShaderTextExporter
	SubShader{
		Tags { "RenderType" = "Opaque" }
		LOD 200

		Pass
		{
			HLSLPROGRAM
			#pragma vertex vert
			#pragma fragment frag

			float4x4 unity_ObjectToWorld;
			float4x4 unity_MatrixVP;

			struct Vertex_Stage_Input
			{
				float4 pos : POSITION;
			};

			struct Vertex_Stage_Output
			{
				float4 pos : SV_POSITION;
			};

			Vertex_Stage_Output vert(Vertex_Stage_Input input)
			{
				Vertex_Stage_Output output;
				output.pos = mul(unity_MatrixVP, mul(unity_ObjectToWorld, input.pos));
				return output;
			}

			float4 frag(Vertex_Stage_Output input) : SV_TARGET
			{
				return float4(1.0, 1.0, 1.0, 1.0); // RGBA
			}

			ENDHLSL
		}
	}
}