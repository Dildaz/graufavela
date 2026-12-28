Shader "Atlas/Policia/Brilho do Giroflex" {
	Properties {
		_CorA ("Cor da lampada 1 (linear)", Vector) = (1,0.05,0.04,1)
		_CorB ("Cor da lampada 2 (linear)", Vector) = (0.1,0.28,1,1)
		_Forcas ("Forca (x = lampada 1, y = lampada 2)", Vector) = (1,1,0,0)
		_Meia ("Meia distancia entre as lampadas (m)", Float) = 0.34
		_Tamanho ("Tamanho em m (x = lente, y = halo)", Vector) = (0.15,0.46,0,0)
		_PorMetro ("Tamanho minimo por metro de distancia (x = lente, y = halo)", Vector) = (0.003,0.0075,0,0)
		_Recuo ("Puxa o quad para a camera (m)", Float) = 0.12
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