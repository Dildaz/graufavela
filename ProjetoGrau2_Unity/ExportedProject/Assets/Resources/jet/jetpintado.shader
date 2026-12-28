Shader "Atlas/Jet/Pintado" {
	Properties {
		_BaseMap ("Atlas de cor (sRGB)", 2D) = "white" {}
		[NoScaleOffset] _DadosMap ("Dados (linear): R lataria, G adesivo, B liso", 2D) = "black" {}
		_CorDaLataria ("Cor da lataria", Vector) = (1,1,1,1)
		_CorDoAdesivo ("Cor do adesivo", Vector) = (1,1,1,1)
		_Brilho ("Brilho do reflexo do sol", Range(0, 1)) = 0.3
		[HideInInspector] _PainelA ("Painel vivo: velocidade, giro (x1000), neutro, ligado", Vector) = (0,0,0,0)
		[HideInInspector] _PainelB ("Painel vivo: horas, minutos, turbo", Vector) = (0,0,0,0)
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
	Fallback "Universal Render Pipeline/Simple Lit"
}