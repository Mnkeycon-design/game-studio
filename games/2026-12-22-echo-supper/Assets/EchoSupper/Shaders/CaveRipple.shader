// Echo Supper - the cave wall. Each bounce sends a ring through the paper layers: it bends them a little and warms them up.
// One pass and a single texture read, so it is cheap on phones.
Shader "EchoSupper/CaveRipple"
{
    Properties
    {
        [PerRendererData] _MainTex ("Cave", 2D) = "white" {}
        _Glow ("Ring colour", Color) = (0.49, 0.95, 0.78, 1)
        _Width ("Ring width (px)", Float) = 90
        _Bend ("Bend (px)", Float) = 10
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="False" }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0
            #include "UnityCG.cginc"

            struct appdata { float4 vertex : POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };

            sampler2D _MainTex;
            fixed4 _Glow;
            float _Width, _Bend;
            float4 _Ripple0, _Ripple1, _Ripple2, _Ripple3;     // x, y (px, y down), radius (px), strength 0..1

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                o.uv = v.uv;
                return o;
            }

            // xy: push along the ring's direction, z: brightness
            float3 Ring (float2 px, float4 r)
            {
                float2 d = px - r.xy;
                float dist = max(length(d), 1.0);
                float band = saturate(1.0 - abs(dist - r.z) / _Width);
                band = band * band * r.w;
                return float3(d / dist * band, band);
            }

            fixed4 frag (v2f i) : SV_Target
            {
                const float2 size = float2(1080.0, 1920.0);
                float2 px = float2(i.uv.x, 1.0 - i.uv.y) * size;
                float3 sum = Ring(px, _Ripple0) + Ring(px, _Ripple1) + Ring(px, _Ripple2) + Ring(px, _Ripple3);
                // only inside the cave: x 50..1030, y 330..1590
                float2 lo = step(float2(50.0, 330.0), px), hi = step(px, float2(1030.0, 1590.0));
                sum *= lo.x * lo.y * hi.x * hi.y;
                float2 uv = i.uv - float2(sum.x, -sum.y) * _Bend / size;
                fixed4 c = tex2D(_MainTex, uv) * i.color;
                c.rgb += c.rgb * sum.z * 0.9 + _Glow.rgb * sum.z * 0.10;
                return c;
            }
            ENDCG
        }
    }
    Fallback "UI/Default"
}
