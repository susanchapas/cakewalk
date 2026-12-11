Shader "Cakewalk/Pothole Inside"
{
    Properties
    {
        _WallColor ("Wall Color", Color) = (0.24, 0.23, 0.22, 1)
        _FloorColor ("Floor Color", Color) = (0.035, 0.033, 0.03, 1)
        _Depth ("Depth", Float) = 0.16
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+2" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            ZTest Always
            Stencil { Ref 1 ReadMask 1 Comp Equal }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _WallColor;
                half4 _FloorColor;
                float _Depth;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; float depth : TEXCOORD1; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.depth = saturate(-v.positionOS.y / _Depth);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                Light light = GetMainLight();
                half ndl = saturate(dot(normalize(i.normalWS), light.direction));
                half3 albedo = lerp(_WallColor.rgb, _FloorColor.rgb, i.depth);
                return half4(albedo * (0.45 + 0.55 * ndl * light.color), 1);
            }
            ENDHLSL
        }
    }
}
