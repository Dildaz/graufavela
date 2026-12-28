Shader "Atlas/Luzes/Poste - Lampada e Cone" {
	Properties {
		_CorBrilho ("Luz da lampada (linear)", Vector) = (0,0,0,0)
		_CorCone ("Cone de luz (linear)", Vector) = (0,0,0,0)
		_Noite ("Noite (0 de dia, 1,42 na noite plena)", Float) = 0
		_Raio ("Raio do halo (m)", Float) = 0.55
		_RaioPorMetro ("Raio minimo do halo por metro de distancia", Float) = 0.0035
		_Recuo ("Puxa o halo para a camera (m)", Float) = 0.45
		_ForcaDaLente ("Forca da lente acesa", Float) = 2.2
		_ForcaDoHalo ("Forca do halo", Float) = 0.45
		_ConePerto ("Cone some com a camera a menos de (m do eixo)", Float) = 4.5
		_ConeLonge ("Cone some alem de (m)", Float) = 110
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