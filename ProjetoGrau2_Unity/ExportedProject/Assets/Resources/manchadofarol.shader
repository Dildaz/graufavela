Shader "Atlas/Luzes/Mancha do Farol" {
	Properties {
		_Cor ("Luz a mais (por canal, linear)", Vector) = (0,0,0,0)
		_Radial ("Brilho redondo (lanterna)", Float) = 0
		_Perto ("Fracao acesa junto do veiculo", Range(0, 1)) = 0.4
		_Cheio ("Aceso por inteiro a partir de (0..1)", Range(0, 1)) = 0.3
		_Apaga ("Comeca a apagar em (0..1)", Range(0, 1)) = 0.55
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