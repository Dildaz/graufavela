Shader "Atlas/CorridaDeJet/Pecas" {
	Properties {
		_BaseMap ("Atlas (so cor)", 2D) = "white" {}
		_Onda ("Onda: altura (m), velocidade, tem grade (0/1), balanco miudo (m)", Vector) = (0.24,1,0,0.03)
		_Grade0 ("Grade do mar: x0, z0, vertices por lado", Vector) = (0,0,65,0)
		_GradeU ("Grade do mar: passo u (x, z) e passo v (x, z)", Vector) = (58,0,0,58)
		_GradeInv ("Grade do mar: a inversa (a, b, c, d)", Vector) = (0.01724,0,0,0.01724)
		_Pano ("Pano: tamanho da onda (m), ritmo", Vector) = (0.2,1,0,0)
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