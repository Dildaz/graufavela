Shader "Atlas/Moto/Para-barro com Dano" {
	Properties {
		_BaseMap ("Textura", 2D) = "white" {}
		_BaseColor ("Cor", Vector) = (1,1,1,1)
		_Metallic ("Metalico", Range(0, 1)) = 0
		_Smoothness ("Suavidade", Range(0, 1)) = 0.5
		[Header(Dano enviado pelo script)] _Dano ("Dano", Range(0, 1)) = 0
		_Pressao ("Pressao contra o chao", Range(0, 1)) = 0
		[Header(Ponta em metros no espaco do objeto)] _EixoDaPonta ("Eixo da ponta", Vector) = (0,-0.472,-0.881,0)
		_InicioDaPonta ("Inicio do trecho que entorta", Float) = 0.2091
		_FimDaPonta ("Ponta", Float) = 0.4125
		[Header(Dobra)] _DirecaoDaDobra ("Direcao da dobra", Vector) = (0,0.881,-0.472,0)
		_ForcaDaDobra ("Dobra no dano 1 em radianos", Range(0, 2)) = 0.9
		_DobraAoRaspar ("Dobra extra raspando em radianos", Range(0, 1)) = 0.35
		_Amassado ("Amassado em metros", Range(0, 0.05)) = 0.012
		_EscalaDoAmassado ("Escala do amassado", Float) = 22
		_FibraNeutra ("Fibra neutra da dobra na direcao D em metros", Float) = -0.1368
		[Header(Quebra o script manda o corte em pedacos)] _Corte ("Parte do trecho que ja quebrou", Range(0, 1)) = 0
		_Irregularidade ("Irregularidade do recorte", Range(0, 0.5)) = 0.18
		[Header(Modo plano a carenagem esmerilhada pelo asfalto)] _ModoPlano ("Modo plano", Float) = 0
		_PlanoDoCorte ("Plano do corte xyz normal w distancia em metros", Vector) = (0,0,0,1000000)
		_IrregularidadeDoPlano ("Irregularidade do plano em metros", Range(0, 0.1)) = 0.012
		_LarguraDaBordaDoPlano ("Largura da borda do plano em metros", Range(0.001, 0.1)) = 0.012
		[Header(Miolo do corte no modo plano)] _TamparBuracos ("Tampar o buraco do corte", Float) = 0
		_CostasInteiras ("Caixa oca: as costas inteiras de miolo, nao so perto do corte", Float) = 0
		_ETampa ("Este material e a placa que tampa o corte", Float) = 0
		[HideInInspector] _SemLuz ("LED: o material de antes era Unlit, a cor sai direto", Float) = 0
		_CorDoMiolo ("Cor do miolo do plastico", Vector) = (0.05,0.05,0.055,1)
		_CorDaEspuma ("Cor da espuma do banco", Vector) = (0.93,0.76,0.3,1)
		_EspumaBase ("Banco base xyz normal w em metros", Vector) = (0,0,0,1000000)
		_EspumaFrente ("Banco frente xyz centro w", Vector) = (0,0,0,0)
		_EspumaLado ("Banco lado xyz centro w", Vector) = (0,0,0,0)
		_EspumaMedidas ("Banco meio comprimento x e meia largura y", Vector) = (0,0,0,0)
		[HideInInspector] _CullDaFrente ("__cullf", Float) = 2
		_EscalaDoRecorte ("Escala do ruido do recorte", Float) = 30
		_CorDaBorda ("Cor da borda do corte", Vector) = (0.55,0.55,0.55,0.8)
		_LarguraDaBorda ("Largura da borda", Range(0.001, 0.2)) = 0.05
		[Header(Arranhao opcional)] _ArranhaoMap ("Textura de arranhao no canal R", 2D) = "black" {}
		_ArranhaoForca ("Forca do arranhao", Range(0, 1)) = 0.8
		_ArranhaoProcedural ("Riscos procedurais", Range(0, 1)) = 1
		_CorDoArranhao ("Cor do arranhao", Vector) = (0.5,0.5,0.5,1)
		[Header(Pintura da oficina modo plastico enviada por MaterialPropertyBlock)] _PinturaCor ("Cor da pintura rgb e a liga", Vector) = (1,1,1,0)
		_PinturaFaixa ("Plastico x brilho max y saturacao max z brilho medio w detalhe", Vector) = (0.06,0.35,0.012,1)
		_PinturaMapa ("Imagem projetada", 2D) = "white" {}
		_PinturaUsarMapa ("Usar a imagem", Float) = 0
		_PinturaCaixaMin ("Caixa da imagem min lado cima frente em metros", Vector) = (0,0,0,0)
		_PinturaCaixaTam ("Caixa da imagem tamanho lado cima frente em metros", Vector) = (1,1,1,0)
		_PinturaLado ("Eixo do lado no objeto", Vector) = (1,0,0,0)
		_PinturaCima ("Eixo de cima no objeto", Vector) = (0,0,1,0)
		_PinturaSoImagem ("A imagem sem tinta o transparente mostra o plastico", Float) = 0
		_PinturaAcabamento ("Acabamento no plastico x liso y metal z peso", Vector) = (0,0,0,0)
		[HideInInspector] _Cull ("__cull", Float) = 2
		[HideInInspector] _Surface ("__surface", Float) = 0
		[HideInInspector] _WorkflowMode ("__workflow", Float) = 1
		[HideInInspector] _SpecColor ("__spec", Vector) = (0.2,0.2,0.2,1)
		[HideInInspector] _SrcBlend ("__src", Float) = 1
		[HideInInspector] _DstBlend ("__dst", Float) = 0
		[HideInInspector] _ZWrite ("__zw", Float) = 1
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
	Fallback "Hidden/Universal Render Pipeline/FallbackError"
}