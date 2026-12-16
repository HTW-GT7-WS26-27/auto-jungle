Shader "AutoJungle/Sky"
{
    // Draws a 360 x 180 degree panorama. The camera looks down at the island, so the panorama is tilted to bring its clouds into view.
    Properties
    {
        [NoScaleOffset] _MainTex ("Panorama", 2D) = "white" {}
        _Tilt ("Tilt (degrees)", Range(-90, 90)) = 62
        _Yaw ("Yaw (degrees)", Range(-180, 180)) = 0
        _Drift ("Drift (degrees per second)", Float) = .25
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
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            float _Tilt, _Yaw, _Drift;
            struct v2f { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; };
            v2f vert (float4 v : POSITION)
            {
                v2f o; o.pos = TransformObjectToHClip(v.xyz);
                float s, c; sincos(radians(_Tilt), s, c);
                o.dir = float3(v.x, v.y * c + v.z * s, v.z * c - v.y * s); return o;
            }
            half4 frag (v2f i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float u = atan2(d.x, d.z) / TWO_PI + .5 + (_Yaw + _Time.y * _Drift) / 360, v = asin(clamp(d.y, -1, 1)) / PI + .5;
                // An explicit level avoids a seam where u wraps round.
                return half4(SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, float2(u, v), 0).rgb, 1);
            }
            ENDHLSL
        }
    }
}
