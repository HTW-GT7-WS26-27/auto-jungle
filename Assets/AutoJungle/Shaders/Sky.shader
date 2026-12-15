Shader "AutoJungle/Sky"
{
    Properties
    {
        _Top ("Top", Color) = (.44,.66,.93,1)
        _Horizon ("Horizon", Color) = (.73,.80,.96,1)
        _Cloud ("Cloud", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            half4 _Top, _Horizon, _Cloud;
            struct v2f { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; };
            v2f vert (float4 v : POSITION) { v2f o; o.pos = TransformObjectToHClip(v.xyz); o.dir = v.xyz; return o; }
            float hash (float3 p) { p = frac(p * .3183099 + .1); p *= 17; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }
            float noise (float3 x)
            {
                float3 i = floor(x), f = frac(x); f = f * f * (3 - 2 * f);
                return lerp(lerp(lerp(hash(i), hash(i + float3(1,0,0)), f.x), lerp(hash(i + float3(0,1,0)), hash(i + float3(1,1,0)), f.x), f.y),
                            lerp(lerp(hash(i + float3(0,0,1)), hash(i + float3(1,0,1)), f.x), lerp(hash(i + float3(0,1,1)), hash(i + float3(1,1,1)), f.x), f.y), f.z);
            }
            half4 frag (v2f i) : SV_Target
            {
                float3 d = normalize(i.dir);
                half3 c = lerp(_Horizon.rgb, _Top.rgb, smoothstep(-.9, .55, d.y));
                float3 p = d * float3(2.2, 5, 2.2) + float3(_Time.y * .012, 0, 0);
                float n = noise(p) * .55 + noise(p * 2.1) * .28 + noise(p * 4.3) * .17;
                return half4(lerp(c, _Cloud.rgb, smoothstep(.5, .78, n) * .7), 1);
            }
            ENDHLSL
        }
    }
}
