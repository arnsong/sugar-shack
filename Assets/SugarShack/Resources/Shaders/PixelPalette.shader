// Snaps the low-resolution game image to a 16-color palette with ordered
// dithering, for the 8-bit look. Used on the full-screen image the world is
// drawn into (see PixelRenderer.cs).
Shader "SugarShack/PixelPalette"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Dither ("Dither strength", Range(0, 0.25)) = 0.07
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "PreviewType"="Plane" }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float _Dither;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

            // PICO-8 style palette (sRGB).
            static const float3 PAL[16] =
            {
                float3(0.000, 0.000, 0.000), float3(0.114, 0.169, 0.325), float3(0.494, 0.145, 0.325), float3(0.000, 0.529, 0.318),
                float3(0.671, 0.322, 0.212), float3(0.373, 0.341, 0.310), float3(0.761, 0.765, 0.780), float3(1.000, 0.945, 0.910),
                float3(1.000, 0.000, 0.302), float3(1.000, 0.639, 0.000), float3(1.000, 0.925, 0.153), float3(0.000, 0.894, 0.212),
                float3(0.161, 0.678, 1.000), float3(0.514, 0.463, 0.612), float3(1.000, 0.467, 0.659), float3(1.000, 0.800, 0.667)
            };

            static const float BAYER[16] = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float3 c = tex2D(_MainTex, i.uv).rgb;
            #ifndef UNITY_COLORSPACE_GAMMA
                c = LinearToGammaSpace(c);
            #endif
                int2 px = int2(floor(i.uv * _MainTex_TexelSize.zw)) % 4;
                c += (BAYER[px.y * 4 + px.x] / 16.0 - 0.5) * _Dither;

                float best = 1e9;
                float3 outc = c;
                [unroll]
                for (int k = 0; k < 16; k++)
                {
                    float3 d = c - PAL[k];
                    float dist = dot(d * d, float3(0.30, 0.59, 0.11));
                    if (dist < best) { best = dist; outc = PAL[k]; }
                }
            #ifndef UNITY_COLORSPACE_GAMMA
                outc = GammaToLinearSpace(outc);
            #endif
                return fixed4(outc, 1);
            }
            ENDCG
        }
    }
}
