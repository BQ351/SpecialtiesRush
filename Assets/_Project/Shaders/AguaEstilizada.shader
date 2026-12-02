// Agua estilizada low poly para URP (sin texturas ni Depth Texture).
//  · uv0.x = distancia a lo largo del flujo (m), uv0.y = distancia a lo ancho (m): las vetas de corriente se desplazan por uv0.x.
//  · uv1.y = corriente (0 = agua quieta sin vetas, 1 = río).
//  · uv1.x = profundidad del agua en ese vértice (m), calculada al generar la malla: da el color
//    (claro en la orilla, oscuro en lo hondo) y la espuma de la orilla. En la cascada es la altura sobre la poza,
//    así la espuma aparece donde el agua choca abajo.
//  · Facetas planas (normal por derivadas) y olas por vértice para el look low poly.
Shader "SpecialtiesRush/Agua Estilizada"
{
    Properties
    {
        _ShallowColor ("Color en la orilla", Color) = (0.38, 0.84, 0.86, 0.72)
        _DeepColor ("Color profundo", Color) = (0.09, 0.40, 0.70, 0.93)
        _FoamColor ("Color de la espuma", Color) = (0.96, 0.99, 1, 1)
        _DepthRange ("Profundidad del color profundo (m)", Float) = 1.3
        _FoamDepth ("Ancho de la espuma de orilla (m)", Float) = 0.3
        _FlowSpeed ("Velocidad del flujo", Float) = 0.6
        _StreakScale ("Escala de vetas (largo, ancho)", Vector) = (0.35, 1.4, 0, 0)
        _StreakAmount ("Cantidad de vetas", Range(0, 1)) = 0.4
        _StreakThreshold ("Corte de vetas", Range(0, 1)) = 0.66
        _WaveHeight ("Altura de olas (m)", Float) = 0.05
        _WaveScale ("Escala de olas", Float) = 0.7
        _WaveSpeed ("Velocidad de olas", Float) = 1.3
        _Specular ("Brillo del sol", Range(0, 1)) = 0.45
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _ShallowColor, _DeepColor, _FoamColor;
                float4 _StreakScale;
                float _DepthRange, _FoamDepth, _FlowSpeed, _StreakAmount, _StreakThreshold;
                float _WaveHeight, _WaveScale, _WaveSpeed, _Specular;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                float2 uv2 : TEXCOORD1;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float2 uv : TEXCOORD1;
                float depth : TEXCOORD2;
                float flow : TEXCOORD4;
                float fogFactor : TEXCOORD3;
            };

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float ValueNoise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = Hash21(i), b = Hash21(i + float2(1, 0)), c = Hash21(i + float2(0, 1)), d = Hash21(i + float2(1, 1));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            Varyings vert(Attributes v)
            {
                Varyings o;
                float3 ws = TransformObjectToWorld(v.positionOS.xyz);
                float t = _Time.y * _WaveSpeed;
                ws.y += sin(ws.x * _WaveScale + t) * cos(ws.z * _WaveScale * 0.83 + t * 0.71) * _WaveHeight;
                o.positionWS = ws;
                o.positionCS = TransformWorldToHClip(ws);
                o.uv = v.uv;
                o.depth = v.uv2.x;
                o.flow = v.uv2.y;
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                // Normal plana por cara (look low poly), orientada hacia la cámara (Cull Off).
                float3 n = normalize(cross(ddy(i.positionWS), ddx(i.positionWS)));
                float3 v = normalize(GetWorldSpaceViewDir(i.positionWS));
                if (dot(n, v) < 0) n = -n;

                half4 col = lerp(_ShallowColor, _DeepColor, saturate(i.depth / _DepthRange));

                // Vetas de corriente que se desplazan a lo largo del flujo.
                float2 suv = float2(i.uv.x * _StreakScale.x - _Time.y * _FlowSpeed, i.uv.y * _StreakScale.y);
                float s = ValueNoise(suv * 3.0) * 0.65 + ValueNoise(suv * 7.0 + 13.1) * 0.35;
                float streak = smoothstep(_StreakThreshold, _StreakThreshold + 0.06, s) * _StreakAmount * saturate(i.flow);
                col.rgb = lerp(col.rgb, _FoamColor.rgb, streak);

                // Espuma donde el agua es poco profunda (orilla / pie de la cascada), con borde roto animado.
                float shore = 1.0 - saturate(i.depth / max(_FoamDepth, 0.001));
                float wobble = ValueNoise(i.positionWS.xz * 1.7 + _Time.y * 0.35) - 0.5;
                float foam = step(0.5, shore + wobble * 0.6);
                col.rgb = lerp(col.rgb, _FoamColor.rgb, foam);
                col.a = max(col.a, foam * _FoamColor.a);

                // Luz principal: difusa suave + brillo especular en las facetas.
                Light sun = GetMainLight();
                float ndl = saturate(dot(n, sun.direction));
                float spec = pow(saturate(dot(n, normalize(sun.direction + v))), 48.0) * _Specular;
                col.rgb *= (0.78 + 0.22 * ndl) * sun.color; // facetas suaves: sin manchas oscuras grandes
                col.rgb += spec * sun.color;

                col.rgb = MixFog(col.rgb, i.fogFactor);
                return col;
            }
            ENDHLSL
        }
    }
    FallBack Off
}
