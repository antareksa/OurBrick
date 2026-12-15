// A flat, tinted, scrolling pattern for a brick's status layer (fire, virus). Like the sprite shader, but the
// texture slides: _Scroll.xy is the speed in texture repeats per second, _Scroll.zw a start offset.
Shader "PaddleGame/ScrollingFx"
{
    Properties
    {
        _MainTex ("Pattern", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Scroll ("Scroll (speed xy, offset zw)", Vector) = (0,0.6,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }
        Cull Off
        Lighting Off
        ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

            sampler2D _MainTex;
            fixed4 _Color;
            float4 _Scroll;

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv + _Scroll.zw + _Scroll.xy * _Time.y;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, i.uv) * _Color;
                c.rgb *= c.a;
                return c;
            }
            ENDCG
        }
    }
}
