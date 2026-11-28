// Jelly Siege: candy sea. Gentle vertex waves, shallow colour and breathing foam rings around every island,
// drifting foam streaks and sparkles.
Shader "Jelly/Sea"
{
    Properties
    {
        _Deep ("Deep", Color) = (0.1,0.55,0.85,1)
        _Shallow ("Shallow", Color) = (0.3,0.9,0.85,1)
        _Foam ("Foam", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Pass
        {
            Name "Forward"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Deep; half4 _Shallow; half4 _Foam;
            CBUFFER_END
            float4 _Isl[16];
            float _IslN;
            struct A { float4 pos : POSITION; };
            struct V { float4 pos : SV_POSITION; float3 wp : TEXCOORD0; float h : TEXCOORD1; };
            float Wave(float2 p, float t)
            {
                return sin(p.x * 0.6 + t * 1.3) * 0.05 + sin(p.y * 0.75 - t * 1.1 + p.x * 0.3) * 0.045 + sin((p.x + p.y) * 1.9 + t * 2.2) * 0.02;
            }
            V vert (A i)
            {
                V o;
                float3 wp = TransformObjectToWorld(i.pos.xyz);
                float h = Wave(wp.xz, _Time.y);
                wp.y += h;
                o.wp = wp; o.h = h;
                o.pos = TransformWorldToHClip(wp);
                return o;
            }
            half4 frag (V i) : SV_Target
            {
                float t = _Time.y;
                float dmin = 99;
                float2 near = 0;
                int n = (int)_IslN;
                for (int k = 0; k < 16; k++)
                {
                    if (k >= n) break;
                    float d = length(i.wp.xz - _Isl[k].xz) - _Isl[k].w;
                    if (d < dmin) { dmin = d; near = i.wp.xz - _Isl[k].xz; }
                }
                float shore = saturate(1 - dmin / 2.6);
                half3 c = lerp(_Deep.rgb, _Shallow.rgb, shore * shore);
                c += i.h * 2.0 * half3(0.45, 0.55, 0.55);
                float ang = atan2(near.y, near.x);
                float fr = dmin - 0.12 - sin(t * 1.7 + ang * 4) * 0.06;
                float foam = saturate(1 - abs(fr) * 7.0);
                foam += saturate(1 - abs(dmin - 0.6 - sin(t * 1.3) * 0.12) * 12.0) * 0.4;
                float s = sin(i.wp.x * 1.4 + sin(i.wp.z * 0.9 + t * 0.8) * 1.5 + t * 0.6) * sin(i.wp.z * 1.2 - t * 0.5);
                foam += smoothstep(0.93, 0.99, s) * 0.22;
                float sp = sin(i.wp.x * 9.1 + t * 2.3) * sin(i.wp.z * 8.3 - t * 1.9);
                foam += smoothstep(0.985, 1.0, sp) * 0.8;
                c = lerp(c, _Foam.rgb, saturate(foam));
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
