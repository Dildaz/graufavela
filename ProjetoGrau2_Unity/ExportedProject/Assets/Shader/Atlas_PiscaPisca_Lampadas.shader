Shader "Atlas/PiscaPisca/Lampadas" {
	Properties {
		_Halo ("Raio do brilho em volta (m)", Float) = 0.055
		_Nucleo ("Raio do nucleo, fracao do brilho", Range(0.05, 0.6)) = 0.19
		_MinPorMetro ("Raio minimo do nucleo por metro de distancia", Float) = 0.00065
		_MaxVezes ("Engorda no maximo (vezes)", Float) = 5
		_Puxa ("Vem para a camera (m), para a chapa nao cortar", Float) = 0.012
		_PuxaDeLonge ("Vem para a camera quando o carro e a casca de longe (m)", Float) = 0.3
		_Velocidade ("Velocidade do pisca", Float) = 1
		_Modo ("Modo: 0 automatico, 1 aceso, 2 por cor, 3 onda, 4 cintila", Float) = 0
		_NucleoDeDia ("Forca do nucleo de dia", Float) = 1.3
		_HaloDeDia ("Forca do brilho em volta de dia", Float) = 0.1
		_HaloDeNoite ("Forca do brilho em volta a noite", Float) = 0.42
		_Apagada ("Quanto a lampada apagada ainda aparece", Range(0, 1)) = 0.25
		_Miolo ("Miolo branco da lampada acesa", Range(0, 2)) = 0.9
		_CorteDeDia ("Brilho em volta mais fraco que isto nao e desenhado, de dia", Float) = 0.001
		_CorteDeNoite ("Brilho em volta mais fraco que isto nao e desenhado, a noite", Float) = 0.0005
		_CorteNoLeve ("No Modo Leve o corte vale tantas vezes", Float) = 6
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