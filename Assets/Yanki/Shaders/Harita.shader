// Ninenin haritası. Kâğıdın iki çizimi vardır: bu gecenin mürekkep hâli ve 1971'in renkli hâli.
// Yanan her lambanın çevresi renklenir; lambaların yerini dünyayla aynı değişkenlerden okur (World/MemoryField.cs).
Shader "Yanki/Harita"
{
    Properties
    {
        [PerRendererData] _MainTex ("Bu gece", 2D) = "white" {}
        _PastTex ("1971", 2D) = "white" {}
        _Area ("Alan: kose x, kose z, en, boy", Vector) = (0, 0, 1, 1)
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" }
        Stencil { Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask] }
        Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex, _PastTex;
            float4 _Area;
            float4 _YankiLamps[8];     // xyz: dünya konumu, w: yarıçap
            int _YankiLampCount;

            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                o.uv = v.uv;
                return o;
            }

            float hash(float2 p) { p = frac(p * float2(0.1031, 0.1137)); p += dot(p, p.yx + 33.3); return frac((p.x + p.y) * p.x * 7.13); }
            float noise(float2 x)
            {
                float2 i = floor(x), f = frac(x);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(hash(i), hash(i + float2(1, 0)), f.x), lerp(hash(i + float2(0, 1)), hash(i + float2(1, 1)), f.x), f.y);
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 now = tex2D(_MainTex, i.uv);
                float2 metre = _Area.xy + i.uv * _Area.zw;
                float d = 1000;
                for (int k = 0; k < _YankiLampCount; k++) d = min(d, distance(metre, _YankiLamps[k].xz) - _YankiLamps[k].w);
                // Sulu boya gibi: sınır dalgalı, boya kenarda biraz koyulaşır.
                d += (noise(metre * 0.45) - 0.5) * 4 + (noise(metre * 1.7) - 0.5) * 1.6;
                fixed3 c = lerp(now.rgb, tex2D(_PastTex, i.uv).rgb, smoothstep(0.9, -0.9, d));
                c *= lerp(fixed3(1, 1, 1), fixed3(0.86, 0.66, 0.42), 0.6 * exp(-d * d * 0.7));
                return fixed4(c, now.a) * i.color;
            }
            ENDCG
        }
    }
}
