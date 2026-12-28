Shader "Atlas/Luz do Dia/Ceu" {
	Properties {
		_LitoralTopo ("Litoral zenite", Vector) = (0.11,0.4,0.74,1)
		_LitoralHorizonte ("Litoral horizonte", Vector) = (0.72,0.84,0.95,1)
		_LitoralClara ("Litoral nuvem clara", Vector) = (1,1,1,1)
		_LitoralEscura ("Litoral nuvem escura", Vector) = (0.5,0.6,0.7,1)
		_LitoralTempo ("Chuva, nublado, cobertura e densidade", Vector) = (0,0,0.2,0.38)
		_CorTopo ("Topo", Vector) = (0.35,0.48,0.65,1)
		_CorHorizonte ("Horizonte", Vector) = (0.72,0.76,0.78,1)
		_CorNuvemClara ("Nuvem clara", Vector) = (0.75,0.77,0.79,1)
		_CorNuvemEscura ("Nuvem escura", Vector) = (0.26,0.29,0.33,1)
		_Cobertura ("Cobertura", Range(0, 1)) = 0.65
		_Densidade ("Densidade", Range(0, 1)) = 0.7
		_EscalaNuvens ("Escala", Range(0.2, 4)) = 1.15
		_TempoNuvens ("Tempo", Float) = 0
		_Noite ("Noite", Range(0, 1)) = 0
		_Chuva ("Chuva", Range(0, 1)) = 0
		_Nublado ("Nublado", Range(0, 1)) = 0
		_ArcoIris ("Arco iris", Range(0, 1)) = 0
		_Flash ("Relampago", Range(0, 2)) = 0
		_DirecaoSol ("Sol", Vector) = (0,1,0,0)
		_DirecaoSolArco ("Sol do arco-iris", Vector) = (0,0.3,1,0)
		_NuvemTex ("Nuvens realistas", 2D) = "white" {}
		_LuaTex ("Lua realista", 2D) = "white" {}
		_FaseLua ("Fase da lua", Range(0, 1)) = 0
		_ModoLeve ("Modo muito leve", Range(0, 1)) = 0
		_Crepusculo ("Nascer ou por do sol", Range(0, 1)) = 0
		_Amanhecer ("Amanhecer", Range(0, 1)) = 0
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