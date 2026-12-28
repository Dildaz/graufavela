Shader "Atlas/LavaRapido/Sujeira do Veiculo" {
	Properties {
		_Estado ("Estado (r sujeira, g espuma, b molhado, a agiu)", 3D) = "black" {}
		_CorDaPoeira ("Poeira", Vector) = (0.4,0.355,0.29,1)
		_CorDaLama ("Lama", Vector) = (0.19,0.14,0.09,1)
		_Escala ("Manchas por metro", Float) = 6
		_LinhaX ("Mundo para a caixa (x)", Vector) = (0,0,0,0)
		_LinhaY ("Mundo para a caixa (y)", Vector) = (0,0,0,0)
		_LinhaZ ("Mundo para a caixa (z)", Vector) = (0,0,0,0)
		_Tamanho ("Tamanho da caixa (m)", Vector) = (1,1,1,0)
		_Mascara ("Mascara (a textura da peca)", 2D) = "white" {}
		_CorteDoAlfa ("Corte do alfa", Float) = 0.5
		_ModoDaMascara ("Modo da mascara", Float) = 0
		_AlfaDaCor ("Alfa da cor da peca", Float) = 1
		_Vistas ("Vistas de fora", 2D) = "white" {}
		_SoFora ("So o lado de fora suja", Float) = 0
		_SemPeca ("Sem a peca", Float) = 0
		_ComDano ("Com o dano da raspada", Float) = 0
		_Dano ("Dano", Range(0, 1)) = 0
		_Pressao ("Pressao contra o chao", Range(0, 1)) = 0
		_EixoDaPonta ("Eixo da ponta", Vector) = (0,-0.472,-0.881,0)
		_InicioDaPonta ("Inicio do trecho que entorta", Float) = 0.2091
		_FimDaPonta ("Ponta", Float) = 0.4125
		_DirecaoDaDobra ("Direcao da dobra", Vector) = (0,0.881,-0.472,0)
		_ForcaDaDobra ("Dobra no dano 1 em radianos", Range(0, 2)) = 0.9
		_DobraAoRaspar ("Dobra extra raspando em radianos", Range(0, 1)) = 0.35
		_Amassado ("Amassado em metros", Range(0, 0.05)) = 0.012
		_EscalaDoAmassado ("Escala do amassado", Float) = 22
		_FibraNeutra ("Fibra neutra da dobra na direcao D em metros", Float) = -0.1368
		_Corte ("Parte do trecho que ja quebrou", Range(0, 1)) = 0
		_Irregularidade ("Irregularidade do recorte", Range(0, 0.5)) = 0.18
		_ModoPlano ("Modo plano", Float) = 0
		_PlanoDoCorte ("Plano do corte xyz normal w distancia em metros", Vector) = (0,0,0,1000000)
		_IrregularidadeDoPlano ("Irregularidade do plano em metros", Range(0, 0.1)) = 0.012
		_EscalaDoRecorte ("Escala do ruido do recorte", Float) = 30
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