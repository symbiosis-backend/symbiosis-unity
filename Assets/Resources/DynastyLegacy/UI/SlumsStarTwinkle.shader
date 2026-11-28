Shader "DynastyLegacy/UI/SlumsStarTwinkle"
{
    Properties
    {
        [PerRendererData] _MainTex ("Background", 2D) = "black" {}
        _Color ("Tint", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct v2f { float4 vertex : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; float4 screenPos : TEXCOORD1; };
            sampler2D _MainTex;
            fixed4 _Color;
            float4 _CometHeads[3];
            float4 _CometTails[3];
            float4 _CometColors[3];
            float _CometAspect;
            float4 _CometTrailPoints[39];
            float _CometClock;
            v2f vert(appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.screenPos = ComputeScreenPos(o.vertex);
                o.uv = v.uv;
                o.color = v.color * _Color;
                return o;
            }
            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 source = tex2D(_MainTex, i.uv);
                // Only bright neutral/cool points; dark space and copper stay steady.
                float brightness = max(source.r, max(source.g, source.b));
                float coolStar = smoothstep(0.0, 0.04, source.b - source.r * 0.65);
                float star = smoothstep(0.035, 0.22, brightness) * coolStar;
                // Integer UV frequencies keep the animation periodic at tile edges.
                float2 uv = frac(i.uv);
                float phase = 6.2831853 * dot(uv, float2(17.0, 23.0));
                float phase2 = 6.2831853 * dot(uv, float2(-11.0, 31.0));
                float wave = 0.5 + 0.5 * sin(_Time.y * 1.1 + phase
                    + 0.7 * sin(_Time.y * 0.43 + phase2));
                source.rgb *= lerp(1.0, lerp(0.38, 1.0, wave), star);
                float2 screenUV = i.screenPos.xy / i.screenPos.w;
                // Three screen-space streaks: no tiled copies and no UI objects.
                [unroll]
                for (int c = 0; c < 3; c++)
                {
                    float2 delta = screenUV - _CometHeads[c].xy;
                    delta.x *= _CometAspect;
                    float2 direction = _CometTails[c].xy;
                    float along = -dot(delta, direction);
                    float across = delta.x * direction.y - delta.y * direction.x;
                    float width = max(0.0001, _CometTails[c].w);
                    // Small resolved nucleus with an antialiased edge, rather than a fuzzy disk.
                    float nucleusRadius = width * 0.65;
                    float nucleusDistance = length(float2(along * 1.15, across));
                    float aa = max(fwidth(nucleusDistance), 0.00008);
                    float core = 1.0 - smoothstep(nucleusRadius - aa, nucleusRadius + aa, nucleusDistance);
                    float coma = exp2(-(along * along + across * across * 1.5) / (width * width * 2.0));
                    float3 tint = _CometColors[c].rgb;
                    float3 radiance = lerp(tint, float3(1.0, 0.97, 0.9), 0.8) * core * 2.4
                        + tint * coma * 0.07;
                    // Soft optical glow avoids clipped white disks at the head.
                    source.rgb = 1.0 - (1.0 - source.rgb) * exp2(-radiance * _CometHeads[c].z);
                }
                // Deposited world-on-background trail: each sample keeps its birth time
                // and position, including after the head has left the screen.
                float3 trailLight = 0.0;
                [loop]
                for (int comet = 0; comet < 3; comet++)
                {
                    float trail = 0.0;
                    [loop]
                    for (int p = 0; p < 12; p++)
                    {
                        float4 a = _CometTrailPoints[comet * 13 + p];
                        float4 b = _CometTrailPoints[comet * 13 + p + 1];
                        if (a.w < 0.5 || b.w < 0.5 || _CometClock - a.z > 1.2)
                            continue;
                        float2 segment = (b.xy - a.xy) * float2(_CometAspect, 1.0);
                        float2 relative = (screenUV - a.xy) * float2(_CometAspect, 1.0);
                        float tSegment = saturate(dot(relative, segment) / max(dot(segment, segment), 0.0000001));
                        float age = max(0.0, _CometClock - lerp(a.z, b.z, tSegment));
                        float fade = pow(saturate(1.0 - age / 1.2), 1.7);
                        float spread = _CometTails[comet].w * (0.5 + age * 1.2);
                        float2 distanceToTrail = relative - segment * tSegment;
                        float streak = exp2(-dot(distanceToTrail, distanceToTrail) / max(spread * spread, 0.00000001) * 2.0);
                        trail = max(trail, streak * fade);
                    }
                    trailLight += _CometColors[comet].rgb * trail * 0.5;
                }
                source.rgb = 1.0 - (1.0 - source.rgb) * exp2(-trailLight);
                return source * i.color;
            }
            ENDCG
        }
    }
}
