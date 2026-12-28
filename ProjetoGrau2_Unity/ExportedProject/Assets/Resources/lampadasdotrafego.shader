Shader "Atlas/Luzes/Lampadas do Trafego" {
	Properties {
		_CorFarol ("Cor do farol (linear)", Vector) = (1,0.94,0.84,1)
		_CorLanterna ("Cor da lanterna (linear)", Vector) = (1,0.06,0.03,1)
		_CorSeta ("Cor da seta (linear)", Vector) = (1,0.42,0.03,1)
		_Forcas ("Forcas (farol, lanterna, seta esq, seta dir)", Vector) = (0,0,0,0)
		_Frente ("Farol (lateral, altura, z)", Vector) = (0.72,0.68,2,0)
		_Tras ("Lanterna (lateral, altura, z)", Vector) = (0.72,0.8,-2.1,0)
		_Seta ("Seta (lateral, altura)", Vector) = (0.88,0.7,0,0)
		_Tamanho ("Tamanho em m (x = lente, y = halo)", Vector) = (0.1,0.3,0,0)
		_PorMetro ("Tamanho minimo por metro de distancia", Vector) = (0.0016,0.0045,0,0)
		_Recuo ("Puxa o quad para a camera (m)", Float) = 0.07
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