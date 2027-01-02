// Ultra lüks saatlerin gösterisindeki ışıklar (kıvılcım, şimşek, halka, alev): üstüne bindiği rengi aydınlatır.
// Saat saydam bir dokuya çizilip arayüzde gösterilir (Watch3DViewer). Bu yüzden iki geçiş var: ilki saatin üstüne
// ışık ekler, ikincisi saatin dışında kalan boşluğa ışığın kendi rengini ve saydamlığını yazar; yoksa kasadan
// taşan kıvılcımlar karanlık çizgi gibi görünürdü.
Shader "SaatOyunu/WatchGlow"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Color ("Color", Color) = (1,1,1,1)
    }

    CGINCLUDE
    #include "UnityCG.cginc"

    struct appdata_t
    {
        float4 vertex : POSITION;
        float2 texcoord : TEXCOORD0;
    };

    struct v2f
    {
        float4 vertex : SV_POSITION;
        float2 texcoord : TEXCOORD0;
    };

    sampler2D _MainTex;
    float4 _MainTex_ST;
    fixed4 _Color;

    v2f vert (appdata_t v)
    {
        v2f o;
        o.vertex = UnityObjectToClipPos(v.vertex);
        o.texcoord = TRANSFORM_TEX(v.texcoord, _MainTex);
        return o;
    }

    // Ortası beyaza yakın, kenarı kendi renginde: parlayan çekirdek
    fixed4 glow (float2 uv)
    {
        fixed a = tex2D(_MainTex, uv).a * _Color.a;
        return fixed4(lerp(_Color.rgb, fixed3(1,1,1), a * a * 0.6), a);
    }

    fixed4 fragOver (v2f i) : SV_Target
    {
        fixed4 g = glow(i.texcoord);
        return fixed4(g.rgb * g.a, 0);
    }

    fixed4 fragOutside (v2f i) : SV_Target
    {
        fixed4 g = glow(i.texcoord);
        return fixed4(g.rgb * saturate(g.a * 8), g.a);
    }
    ENDCG

    SubShader
    {
        Tags { "Queue"="Transparent+20" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" }
        Lighting Off
        Cull Off
        ZWrite Off
        ZTest LEqual

        Pass
        {
            Blend DstAlpha One, Zero One
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragOver
            ENDCG
        }

        Pass
        {
            Blend OneMinusDstAlpha One, One OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragOutside
            ENDCG
        }
    }
}
