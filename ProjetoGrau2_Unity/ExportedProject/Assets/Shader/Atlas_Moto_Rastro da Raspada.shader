Shader "Atlas/Moto/Rastro da Raspada" {
	Properties {
		_Clareia ("Po e riscos: quanto clareiam o asfalto (x)", Range(1, 2)) = 1.9
		_Escurece ("Mancha: quanto escurece o asfalto (x)", Range(0, 1)) = 0.55
		_Forca ("Forca", Range(0, 1)) = 0.85
		_LarguraDoRisco ("Largura de cada risco (m)", Float) = 0.009
		_Vida ("Segundos ate sumir", Float) = 90
		_Agora ("Hora atual (o script manda)", Float) = 0
		_Cabeca ("Segmento mais novo (o script manda)", Float) = 0
		_Segmentos ("Segmentos no anel (o script manda)", Float) = 512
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