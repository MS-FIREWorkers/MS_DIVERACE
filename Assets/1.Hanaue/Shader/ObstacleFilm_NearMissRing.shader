/*
    ObstacleFilm.shader
    20261114  hanaue sho
    現在はこちらを使っています
*/

Shader "Custom/ObstacleFilm_NearMissRing"
{
    // インスペクターに表示するパラメータ
    Properties
    {
        _VoronoiTexA ("Voronoi Texture A", 2D) = "white" {}
        _VoronoiTexB ("Voronoi Texture B", 2D) = "white" {}

        [Header(Tiling)]
        _TileSize ("Tile Size (World Units)", Float) = 2.0

        [Header(Cross Fade)]
        _CrossFadeDuration ("Cross Fade Duration", Float) = 2.0
        _CrossFadeInterval ("Cross Fade Interval", Float) = 1.0

        [Header(Fresnel)]
        _FresnelPower ("Fresnel Power", Range(0.1, 10.0)) = 3.0
        _FresnelStrength ("Fresnel Strength", Range(0.0, 1.0)) = 0.3

        [Header(Trim)]
        _TrimRadius ("Trim Radius", Float) = 1.0
        _TrimFeatherWidth ("Trim Feather Width", Float) = 0.25
        _TrimPointDensity ("Trim Point Density", Float) = 0.1
        _TrimMaxPointCount ("Trim Max Point Count", Range(1, 32)) = 16
        _TrimSeed ("Trim Seed", Float) = 123
        _TrimMoveSpeed("Trim Move Speed", Float) = 1.0
        _TrimAlpha ("Trim Alpha", Range(0.0, 1.0)) = 1.0

        [Header(Proximity Trim)]
        _ProximityHorizontalDistance ("Proximity Distance", Float) = 10.0
        _ProximityVerticalDistance ("Vertical Distance", Float) = 3.0
        _ProximityVerticalFadeDistance ("Vertical Fade Distance", Float) = 1.0

        _ProximityFadeDistance ("Proximity Fade Distance", Float) = 2.0
        _ProximityColorDistance ("Proximity Color Distance", Float) = 10.0
        _ProximityRadiusDistance ("Proximity Radius Distance", Float) = 5.0

        _ProximityRadiusFar ("Proximity Radius Far", Float) = 2.0
        _ProximityRadiusNear ("Proximity Radius Near", Float) = 0.8
        _ProximityFeatherWidth ("Proximity Feather Width", Float) = 0.3

        _ProximityColorFar ("Proximity Color Far", Color) = (1.0, 0.85, 0.1, 0.8)
        _ProximityColorNear ("Proximity Color Near", Color) = (1.0, 0.1, 0.05, 1.0)

        [Header(Landing Trim)]
        // 着地点トリミングの判定範囲
        _LandingHorizontalDistance ("Landing Horizontal Distance", Float) = 3.0
        _LandingVerticalDistance ("Landing Vertical Distance", Float) = 20.0
        // 判定範囲の境界で消える距離幅
        _LandingHorizontalFadeDistance ("Landing Horizontal Fade Distance", Float) = 1.0
        _LandingVerticalFadeDistance ("Landing Vertical Fade Distance", Float) = 3.0
        // 円形トリミング
        _LandingRadius ("Landing Radius", Float) = 1.5
        _LandingFeatherWidth ("Landing Feather Width", Float) = 0.3
        // ----- 着地点マーカーの色 -----
        _LandingColorCenter ("Landing Color Top", Color) = (1.0, 0.1, 0.05, 1.0)
        _LandingColorNearMiss ("Landing Color NearMiss", Color) = (0.05, 0.5, 1.0, 1.0)
        _LandingColorOffset ("Landing Color Offset", Color) = (1.0, 0.85, 0.1, 1.0)
        // 色が変化する水平距離（未使用）
        _LandingColorDistance ("Landing Color Distance", Float) = 3.0
        // 上向き面として扱う法線の閾値
        _LandingUpThreshold ("Landing Up Threshold", Range(0.0, 1.0)) = 0.7
        // 中心マーカー
        _LandingCenterRadius ("Landing Center Radius", Float) = 0.15
        _LandingCenterFeatherWidth ("Landing Center Feather Width", Float) = 0.02
        // 領域表示
        _LandingAreaAlpha ("Landing Area Alpha", Range(0, 1)) = 0.5
        // 外周リング
        _LandingRingWidth ("Landing Ring Width", Float) = 0.15
        _LandingRingAlpha ("Landing Ring Alpha", Range(0, 1)) = 1.0

        [Header(Wall Slide)]
        _WallSlideColor ("Wall Slide Color", Color) = (0.1, 1.0, 0.4, 1.0)
        _WallSlideSideDotThreshold ("Wall Slide Side Dot Threshold", Range(0, 1)) = 0.7
        _WallSlidePostureThreshold ("Wall Slide Posture Threshold", Range(0, 1)) = 0.7
        
        [Header(Flow Particles)]
        _FlowCellSize ("Flow Cell Size", Float) = 2.0
        _FlowParticleDensity ("Flow Particle Density", Range(0.0, 1.0)) = 0.5

        _FlowParticleSize ("Flow Particle Size", Float) = 0.06
        _FlowTrailWidth ("Flow Trail Width", Float) = 0.025
        _FlowTrailLength ("Flow Trail Length", Float) = 0.6

        _FlowSpeed ("Flow Speed", Float) = 4.0
        _FlowColor ("Flow Color", Color) = (1.0, 1.0, 1.0, 1.0)
        _FlowIntensity ("Flow Intensity", Range(0.0, 1.0)) = 0.8

        [Header(Edge Highlight)]
        _EdgeHighlightColor ("Edge Highlight Color", Color) = (1.0, 1.0, 1.0, 1.0)
        _EdgeHighlightWidth ("Edge Highlight Width", Float) = 0.12
        _EdgeHighlightFeatherWidth ("Edge Highlight Feather Width", Float) = 0.03

        [Header(Color)]
        _Color ("Color", Color) = (1, 1, 1, 1)
    }

    SubShader
    {
        // 描画パイプラインや描画順序など
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
        }

        // 一組の描画処理
        Pass
        {
            Name "ObstacleFilm"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha // 背景色との合成方法
            ZWrite Off // 深度バッファへの書き込みを無効化
            Cull Back  // カリング

            // HLSLで記述する GPU 側の処理
            HLSLPROGRAM

            #pragma vertex vert     // 頂点シェーダー
            #pragma fragment frag   // フラグメントシェーダー

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            // ==================================================
            // ----- Properties -----
            // ==================================================
            TEXTURE2D(_VoronoiTexA);
            SAMPLER(sampler_VoronoiTexA);

            TEXTURE2D(_VoronoiTexB);
            SAMPLER(sampler_VoronoiTexB);
            
            float4 _PlayerPositionWS;    // プレイヤーのワールド座標
            float  _PlayerPositionValid; // 
            float4 _PlayerRightWS;       // プレイヤーの右ベクトル
            float  _PlayerPosture;       // ポーズ値
            // ----- Player Collider -----
            float4 _PlayerColliderCenterWS;
            float4 _PlayerColliderHalfSize;

            float4 _PlayerColliderRightWS;
            float4 _PlayerColliderUpWS;
            float4 _PlayerColliderForwardWS;

            // ----- NearMiss -----
            float _PlayerNearMissMargin;

            // Properties の値を HLSL で使用するための宣言
            CBUFFER_START(UnityPerMaterial)
                float _TileSize;
                float _CrossFadeDuration;
                float _CrossFadeInterval;
                
                // ----- Fresnel -----
                float _FresnelPower;
                float _FresnelStrength;
                
                // ----- Trim -----
                float _TrimRadius;
                float _TrimFeatherWidth;
                float _TrimPointDensity;
                float _TrimMaxPointCount;
                float _TrimSeed;
                float _TrimMoveSpeed;
                float _TrimAlpha;

                // ----- Proximity -----
                float _ProximityHorizontalDistance;
                float _ProximityVerticalDistance;
                float _ProximityVerticalFadeDistance;

                float _ProximityFadeDistance;
                float _ProximityColorDistance;
                float _ProximityRadiusDistance;

                float _ProximityRadiusFar;
                float _ProximityRadiusNear;
                float _ProximityFeatherWidth;

                half4 _ProximityColorFar;
                half4 _ProximityColorNear;

                float _LandingHorizontalDistance;
                
                // ----- Landing Trim -----
                float _LandingVerticalDistance;

                float _LandingHorizontalFadeDistance;
                float _LandingVerticalFadeDistance;

                float _LandingRadius;
                float _LandingFeatherWidth;

                half4 _LandingColorCenter;
                half4 _LandingColorNearMiss;
                half4 _LandingColorOffset;

                float _LandingColorDistance;
                float _LandingUpThreshold;

                float _LandingCenterRadius;
                float _LandingCenterFeatherWidth;
                
                float _LandingAreaAlpha;
                float _LandingRingWidth;
                float _LandingRingAlpha;

                // ----- WallSlide -----
                half4 _WallSlideColor;
                float _WallSlidePostureThreshold;
                float _WallSlideSideDotThreshold;

                // ----- Flow Particles -----
                float _FlowCellSize;
                float _FlowParticleDensity;

                float _FlowParticleSize;
                float _FlowTrailWidth;
                float _FlowTrailLength;

                float _FlowSpeed;
                half4 _FlowColor;
                float _FlowIntensity;

                // ----- Edge Highlight -----
                half4 _EdgeHighlightColor;
                float _EdgeHighlightWidth;
                float _EdgeHighlightFeatherWidth;

                half4 _Color;
            CBUFFER_END
            
            // ==================================================
            // ----- Structures -----
            // ==================================================
            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 voronoiUV : TEXCOORD0;
                float2 trimUV : TEXCOORD1;
                float2 faceSize : TEXCOORD2;
                nointerpolation float faceID : TEXCOORD3;

                float3 positionWS : TEXCOORD4;  // ワールド座標
                float3 normalWS : TEXCOORD5;    // ワールド法線
            };

            // ==================================================
            // ----- Random -----
            // ==================================================
            float Random(float seed)
            {
                return frac(sin(seed * 12.9898) * 43758.5453);
            }
            float2 GenerateTrimPoint(float pointIndex, float faceID)
            {
                float seed = _TrimSeed + faceID * 127.1 + pointIndex * 311.7;
            
                return float2(
                              Random(seed),
                              Random(seed + 73.3)
                             );
            }

            // ==================================================
            // ----- Calculate UV -----
            // ==================================================
            void CalculateBoxProjection(float3 positionOS, float3 normalOS, out float2 voronoiUV, out float2 trimUV, out float2 faceSize, out float faceID)
            {
                float3 scale = float3(
                                      length(mul((float3x3)unity_ObjectToWorld, float3(1, 0, 0))), 
                                      length(mul((float3x3)unity_ObjectToWorld, float3(0, 1, 0))), 
                                      length(mul((float3x3)unity_ObjectToWorld, float3(0, 0, 1)))
                                     );
                float3 scaledPosition = positionOS * scale;
                float3 normal = abs(normalOS);

                if (normal.x > normal.y && normal.x > normal.z)
                {
                    voronoiUV = scaledPosition.yz / max(_TileSize, 0.001);
                    trimUV = positionOS.yz + 0.5;
                    faceSize = scale.yz;
                    faceID = normalOS.x > 0.0 ? 0.0 : 1.0;
                }
                else if (normal.y > normal.z)
                {
                    voronoiUV = scaledPosition.xz / max(_TileSize, 0.001);
                    trimUV = positionOS.xz + 0.5;
                    faceSize = scale.xz;
                    faceID = normalOS.y > 0.0 ? 2.0 : 3.0;
                }
                else
                {
                    voronoiUV = scaledPosition.xy / max(_TileSize, 0.001);
                    trimUV = positionOS.xy + 0.5;
                    faceSize = scale.xy;
                    faceID = normalOS.z > 0.0 ? 4.0 : 5.0;
                }
            }

            // ==================================================
            // ----- Calculate Cross Fade -----
            // ==================================================
            float CalculateCrossFade()
            {
                float duration = max(_CrossFadeDuration, 0.001);
                float interval = max(_CrossFadeInterval, 0.0);

                // A -> B と B -> A の各フェードの後に停止時間を設ける
                float phaseLength = duration + interval;
                float phaseIndex = floor(_Time.y / phaseLength);
                float phaseTime = _Time.y - phaseIndex * phaseLength;

                // 停止時間中は1で固定
                float t = saturate(phaseTime / duration);

                // 滑らかな補間
                t = smoothstep(0.0, 1.0, t);

                // 偶数フェーズはA -> B、奇数フェーズはB -> A
                float direction = fmod(phaseIndex, 2.0);

                return lerp(t, 1.0 - t, direction);
            }

            // ==================================================
            // ----- Fresnel -----
            // ==================================================
            float CalculateFresnel(float3 positionWS, float3 normalWS)
            {
                float3 N = normalize(normalWS);
                float3 V = normalize(_WorldSpaceCameraPos.xyz - positionWS);
            
                float fresnel = pow(1.0 - saturate(dot(N, V)), _FresnelPower);
            
                return fresnel * _FresnelStrength;
            }
            
            // ==================================================
            // ----- Trim Movement -----
            // ==================================================
            float2 CalculateMovingTrimPoint(float pointIndex, float faceID, float2 faceSize)
            {
                // 初期位置
                float2 center = GenerateTrimPoint(pointIndex, faceID);

                // 代表点ごとに移動方向を生成
                float angleSeed = _TrimSeed + faceID * 173.3 + pointIndex * 271.9;
                float angle = Random(angleSeed) * 6.2831853;

                float2 direction = float2(cos(angle), sin(angle));

                // ワールド寸法を考慮して移動
                float2 safeFaceSize = max(faceSize, 0.001);
                float2 velocityUV = direction * _TrimMoveSpeed / safeFaceSize;

                // 時間経過による直線移動とループ
                return frac(center + velocityUV * _Time.y);
            }

            // ==================================================
            // ----- Trim Mask -----
            // ==================================================
            float CalculateTrimMask(float2 trimUV, float2 faceSize, float faceID)
            {
                // 面積から代表点数を算出
                float faceArea = faceSize.x * faceSize.y;
                int pointCount = (int)clamp(round(faceArea * max(_TrimPointDensity, 0.0)), 1.0, min(_TrimMaxPointCount, 32.0));

                float radius = max(_TrimRadius, 0.0);
                float feather = max(_TrimFeatherWidth, 0.0001);
                float inner = max(radius - feather, 0.0);

                float mask = 0.0;

                // 代表点ごとに円形マスクを生成
                [loop]
                for (int i = 0; i < 32; i++)
                {
                    if (i >= pointCount) break;

                    // 移動する代表点
                    float2 center = CalculateMovingTrimPoint((float)i, faceID, faceSize);
                    
                    // シームレスな距離計算
                    float2 delta = abs(trimUV - center);
                    delta = min(delta, 1.0 - delta);
                    
                    // ワールド寸法による正円補正
                    float dist = length(delta * faceSize);

                    // 線形フェザー
                    float circleMask = 1.0 - saturate((dist - inner) / max(radius - inner, 0.0001));

                    // 複数の円形マスクを合成
                    mask = max(mask, circleMask);
                }

                return mask;
            }

            // ==================================================
            // ----- Proximity Trim -----
            // ==================================================
            float3 GetObjectAxisScale()
            {
                return float3(
                              length(mul((float3x3)unity_ObjectToWorld, float3(1.0, 0.0, 0.0))), 
                              length(mul((float3x3)unity_ObjectToWorld, float3(0.0, 1.0, 0.0))), 
                              length(mul((float3x3)unity_ObjectToWorld, float3(0.0, 0.0, 1.0)))
                             );
            }
            // ==================================================
            // ----- Closest Point On Box Side -----
            // Boxの4つの側面から、水平方向で最も近い点を取得する
            // ==================================================
            float3 CalculateClosestPointOnBoxSide(float3 playerOS)
            {
                // プレイヤー位置をBoxの範囲内に制限
                float3 clampedOS = clamp(playerOS, -0.5, 0.5);

                // 4つの側面上に最近接点の候補を作成
                float3 pointPosX = float3( 0.5, clampedOS.y, clampedOS.z);
                float3 pointNegX = float3(-0.5, clampedOS.y, clampedOS.z);
                float3 pointPosZ = float3(clampedOS.x, clampedOS.y,  0.5);
                float3 pointNegZ = float3(clampedOS.x, clampedOS.y, -0.5);

                // 各候補をワールド座標へ変換
                float3 pointPosXWS = TransformObjectToWorld(pointPosX);
                float3 pointNegXWS = TransformObjectToWorld(pointNegX);
                float3 pointPosZWS = TransformObjectToWorld(pointPosZ);
                float3 pointNegZWS = TransformObjectToWorld(pointNegZ);

                // プレイヤーから各候補までの水平距離
                float2 playerXZ = _PlayerPositionWS.xz;

                float distPosX = length(playerXZ - pointPosXWS.xz);
                float distNegX = length(playerXZ - pointNegXWS.xz);
                float distPosZ = length(playerXZ - pointPosZWS.xz);
                float distNegZ = length(playerXZ - pointNegZWS.xz);

                // 最も水平距離の短い候補を選択
                float minDist = distPosX;
                float3 closestPointWS = pointPosXWS;

                if (distNegX < minDist)
                {
                    minDist = distNegX;
                    closestPointWS = pointNegXWS;
                }
                if (distPosZ < minDist)
                {
                    minDist = distPosZ;
                    closestPointWS = pointPosZWS;
                }
                if (distNegZ < minDist)
                {
                    closestPointWS = pointNegZWS;
                }
                return closestPointWS;
            }
            
            // ==================================================
            // ----- Wall Slide Condition -----
            // プレイヤーの姿勢と壁に対する向きから適性を判定
            // ==================================================
            float CalculateWallSlideCondition(float3 normalWS)
            {
                // 鉛直姿勢ではない場合
                if (_PlayerPosture < _WallSlidePostureThreshold)
                {
                    return 0.0;
                }

                // プレイヤーの右方向を水平化
                float3 playerRight = _PlayerRightWS.xyz;
                playerRight.y = 0.0;
                playerRight = normalize(playerRight);

                // 壁の法線を水平化
                float3 wallNormal = normalWS;
                wallNormal.y = 0.0;

                if (dot(wallNormal, wallNormal) < 0.0001)
                {
                    return 0.0;
                }

                wallNormal = normalize(wallNormal);

                // プレイヤーの左右どちらかが壁を向いているか
                float sideDot = abs(dot(playerRight, wallNormal));

                return step(_WallSlideSideDotThreshold, sideDot);
            }

            // ==================================================
            // ----- Proximity Distance Factor -----
            // 指定距離からどれだけ接近したかを0～1で返す
            // ==================================================
            float CalculateProximityFactor(float distanceToSurface, float startDistance, float transitionDistance)
            {
                // 変化開始距離から指定距離幅をかけて0→1へ変化
                float range = max(transitionDistance, 0.0001);

                return 1.0 - saturate((distanceToSurface - (startDistance - range)) / range);
            }
            // ==================================================
            // ----- Proximity Trim -----
            // 最近接点を中心に、距離に応じた接近警告を生成
            // ==================================================
            void CalculateProximityTrim(float3 positionWS, float3 normalWS, out float proximityMask, out half4 proximityColor)
            {
                proximityMask = 0.0;
                proximityColor = half4(0.0, 0.0, 0.0, 0.0);

                // プレイヤーが存在しない場合
                if (_PlayerPositionValid < 0.5)
                {
                    return;
                }

                // ----- Surface Check -----
                // 上面・下面を除外し、側面だけを対象にする
                float3 normal = normalize(normalWS);
                float verticalDot = abs(dot(normal, float3(0.0, 1.0, 0.0)));
                if (verticalDot >= 0.5)
                {
                    return;
                }

                // ----- Closest Point -----
                // プレイヤーをオブジェクト座標に変換
                float3 playerOS = TransformWorldToObject(_PlayerPositionWS.xyz);
                // 側面上の最近接点をワールド座標で取得
                float3 closestPointWS = CalculateClosestPointOnBoxSide(playerOS);

                // 水平方向と垂直方向の距離を分離
                float horizontalDistance = distance(_PlayerPositionWS.xz, closestPointWS.xz);
                float verticalDistance = abs(_PlayerPositionWS.y - closestPointWS.y);

                // ----- Distance Check -----
                // 水平方向の警告範囲
                if (horizontalDistance >= _ProximityHorizontalDistance)
                {
                    return;
                }
                // 垂直方向の警告範囲
                if (verticalDistance >= _ProximityVerticalDistance)
                {
                    return;
                }

                // ----- Distance Factors -----
                // 警告の強さ・色・半径は水平距離から算出
                float fadeT = CalculateProximityFactor(horizontalDistance, _ProximityHorizontalDistance, _ProximityFadeDistance);
                float colorT = CalculateProximityFactor(horizontalDistance, _ProximityHorizontalDistance, _ProximityColorDistance);
                float radiusT = CalculateProximityFactor(horizontalDistance, _ProximityHorizontalDistance, _ProximityRadiusDistance);

                // 垂直方向のフェードは警告強度にのみ反映
                float verticalFadeStart = max(_ProximityVerticalDistance - max(_ProximityVerticalFadeDistance, 0.0), 0.0);
                float verticalFadeT = 1.0 - saturate((verticalDistance - verticalFadeStart) / max(_ProximityVerticalDistance - verticalFadeStart, 0.0001));

                // ----- Circle Mask -----
                // 水平距離に応じて円半径を変更
                float radius = lerp(_ProximityRadiusFar, _ProximityRadiusNear, radiusT);

                // 側面上の最近接点を中心として円形マスクを生成
                float dist = distance(positionWS, closestPointWS);

                float inner = max(radius - max(_ProximityFeatherWidth, 0.0), 0.0);
                float circleMask = 1.0 - saturate((dist - inner) / max(radius - inner, 0.0001));

                // 円形マスクに水平・垂直方向のフェードを適用
                proximityMask = circleMask * fadeT * verticalFadeT;

                // ----- Proximity Color -----
                // 通常の警告色を水平距離から決定する
                proximityColor = lerp(_ProximityColorFar, _ProximityColorNear, colorT);
                // プレイヤーの姿勢と壁の向きから壁滑り条件を判定
                float wallSlideT = CalculateWallSlideCondition(normalWS);
                // 壁滑り可能な場合は専用の警告色へ切り替える
                proximityColor = lerp(proximityColor, _WallSlideColor, wallSlideT);
            }

            // ==================================================
            // ----- Check Landing Separating Axis -----
            // 指定した軸上で障害物とPlayerColliderが離れているか
            // ==================================================
            bool CheckLandingSeparatingAxis(float2 axis, float2 center, float2 obstacleHalfSize, float2 playerX, float2 playerY, float2 playerZ)
            {
                float obstacleRadius = dot(abs(axis), obstacleHalfSize);

                float playerRadius = abs(dot(axis, playerX)) +
                                     abs(dot(axis, playerY)) +
                                     abs(dot(axis, playerZ));

                float centerDistance = abs(dot(axis, center));

                return centerDistance > obstacleRadius + playerRadius;
            }
            // ==================================================
            // ----- Calculate Landing Color -----
            // Top / NearMiss / 非衝突の色を取得する
            // ==================================================
            half4 CalculateLandingColor(float3 colliderCenterWS)
            {
                // ----- 障害物の座標軸 -----
                float3 obstacleX = mul((float3x3)unity_ObjectToWorld, float3(1.0, 0.0, 0.0));
                float3 obstacleZ = mul((float3x3)unity_ObjectToWorld, float3(0.0, 0.0, 1.0));

                // ----- 障害物のスケール -----
                float scaleX = length(obstacleX);
                float scaleZ = length(obstacleZ);

                obstacleX /= max(scaleX, 0.0001);
                obstacleZ /= max(scaleZ, 0.0001);

                // ----- 障害物の水平半サイズ -----
                float2 obstacleHalfSize = float2(scaleX, scaleZ) * 0.5;

                // ----- 障害物の中心 -----
                float3 obstacleCenterWS = TransformObjectToWorld(float3(0.0, 0.0, 0.0));

                // ----- PlayerColliderの相対座標 -----
                float3 relativeCenter = colliderCenterWS - obstacleCenterWS;

                float2 playerCenter = float2(
                    dot(relativeCenter, obstacleX),
                    dot(relativeCenter, obstacleZ)
                );

                // ----- PlayerColliderの各軸 -----
                float3 playerAxisX = _PlayerColliderRightWS.xyz * _PlayerColliderHalfSize.x;
                float3 playerAxisY = _PlayerColliderUpWS.xyz * _PlayerColliderHalfSize.y;
                float3 playerAxisZ = _PlayerColliderForwardWS.xyz * _PlayerColliderHalfSize.z;

                // ----- 障害物のXZ平面へ投影 -----
                float2 playerX = float2(dot(playerAxisX, obstacleX), dot(playerAxisX, obstacleZ));
                float2 playerY = float2(dot(playerAxisY, obstacleX), dot(playerAxisY, obstacleZ));
                float2 playerZ = float2(dot(playerAxisZ, obstacleX), dot(playerAxisZ, obstacleZ));

                // ----- PlayerColliderの水平範囲 -----
                float2 playerHalfSize = abs(playerX) + abs(playerY) + abs(playerZ);

                float2 playerMin = playerCenter - playerHalfSize;
                float2 playerMax = playerCenter + playerHalfSize;

                // ----- 非衝突判定 -----
                // 障害物のX軸・Z軸による判定
                if (any(playerMin > obstacleHalfSize) ||
                    any(playerMax < -obstacleHalfSize))
                {
                    return _LandingColorOffset;
                }

                // PlayerColliderの投影された各辺に垂直な軸
                float2 axisX = float2(-playerX.y, playerX.x);
                float2 axisY = float2(-playerY.y, playerY.x);
                float2 axisZ = float2(-playerZ.y, playerZ.x);

                // 斜め方向の分離判定
                if (CheckLandingSeparatingAxis(axisX, playerCenter, obstacleHalfSize, playerX, playerY, playerZ) ||
                    CheckLandingSeparatingAxis(axisY, playerCenter, obstacleHalfSize, playerX, playerY, playerZ) ||
                    CheckLandingSeparatingAxis(axisZ, playerCenter, obstacleHalfSize, playerX, playerY, playerZ))
                {
                    return _LandingColorOffset;
                }

                // ----- TopEdge / TopEdgeGraze -----
                // Colliderの一部が障害物の外側にはみ出している
                if (any(playerMin < -obstacleHalfSize) ||
                    any(playerMax > obstacleHalfSize))
                {
                    return _LandingColorNearMiss;
                }

                // ----- Top -----
                // 各方向に完全に抜けるための距離
                float escapePositiveX = obstacleHalfSize.x - playerMin.x;
                float escapeNegativeX = playerMax.x + obstacleHalfSize.x;
                float escapePositiveZ = obstacleHalfSize.y - playerMin.y;
                float escapeNegativeZ = playerMax.y + obstacleHalfSize.y;

                // 最短離脱距離
                float minEscapeDistance = min(
                    min(escapePositiveX, escapeNegativeX),
                    min(escapePositiveZ, escapeNegativeZ)
                );

                // Collider中心から障害物の端までの距離
                float insideDistance;

                if (minEscapeDistance == escapePositiveX)
                {
                    insideDistance = obstacleHalfSize.x - playerCenter.x;
                }
                else if (minEscapeDistance == escapeNegativeX)
                {
                    insideDistance = playerCenter.x + obstacleHalfSize.x;
                }
                else if (minEscapeDistance == escapePositiveZ)
                {
                    insideDistance = obstacleHalfSize.y - playerCenter.y;
                }
                else
                {
                    insideDistance = playerCenter.y + obstacleHalfSize.y;
                }

                // ----- 速度によるNearMiss判定緩和 -----
                if (insideDistance <= _PlayerNearMissMargin)
                {
                    return _LandingColorNearMiss;
                }

                // ----- 通常衝突 -----
                return _LandingColorCenter;
            }

            // ==================================================
            // ----- Landing Distance Fade -----
            // 判定範囲の境界付近で、表示強度を徐々に減らす
            // ==================================================
            float CalculateLandingDistanceFade(float distanceValue, float maxDistance, float fadeDistance)
            {
                float limit = max(maxDistance, 0.0);

                // 判定範囲外
                if (distanceValue >= limit)
                {
                    return 0.0;
                }

                // フェード開始距離
                float fadeStart = max(limit - max(fadeDistance, 0.0), 0.0);

                return 1.0 - saturate((distanceValue - fadeStart) / max(limit - fadeStart, 0.0001));
            }
            // ==================================================
            // ----- Landing Trim -----
            // プレイヤーの下方向に存在する上面へ警告を生成する
            // ==================================================
            void CalculateLandingTrim(float3 positionWS, float3 normalWS, out float landingMask, out half4 landingColor, out float centerMask, out float ringMask, out half4 ringColor)
            {
                landingMask = 0.0;
                landingColor = half4(0.0, 0.0, 0.0, 0.0);
                centerMask = 0.0;
                ringMask = 0.0;
                ringColor = half4(0.0, 0.0, 0.0, 0.0);

                // プレイヤー情報が存在しない場合
                if (_PlayerPositionValid < 0.5)
                {
                    return;
                }

                // ----- Surface Check -----
                // ワールド空間で上向きの面のみ対象とする
                float3 normal = normalize(normalWS);
                float upDot = dot(normal, float3(0.0, 1.0, 0.0));
                if (upDot < _LandingUpThreshold)
                {
                    return;
                }

                // ----- Closest Point -----
                // プレイヤーの位置をオブジェクト座標へ変換
                float3 playerOS = TransformWorldToObject(_PlayerPositionWS.xyz);

                // プレイヤーの真下に相当する座標を、上面の範囲内に制限
                float3 closestOS = float3(
                    clamp(playerOS.x, -0.5, 0.5),
                    0.5,
                    clamp(playerOS.z, -0.5, 0.5)
                );

                // 上面上の最近接点をワールド座標へ変換
                float3 closestPointWS = TransformObjectToWorld(closestOS);

                // ----- Distance Check -----
                // 水平方向は上面の範囲からどれだけ外れているか
                float horizontalDistance = distance(_PlayerPositionWS.xz, closestPointWS.xz);

                // 垂直方向はプレイヤーと上面の高さの差
                float verticalDistance = _PlayerPositionWS.y - closestPointWS.y;

                // プレイヤーより上にある面は対象外
                if (verticalDistance <= 0.0)
                {
                    return;
                }
                // 水平・垂直方向の判定範囲
                if (horizontalDistance >= _LandingHorizontalDistance || verticalDistance >= _LandingVerticalDistance)
                {
                    return;
                }

                // ----- Distance Fade -----
                // 判定範囲の端に近づくと表示を薄くする
                float horizontalFade = CalculateLandingDistanceFade(horizontalDistance, _LandingHorizontalDistance, _LandingHorizontalFadeDistance);
                float verticalFade = CalculateLandingDistanceFade(verticalDistance, _LandingVerticalDistance, _LandingVerticalFadeDistance);

                // ----- Circle Mask -----
                // 上面上の最近接点を中心とした円形マスク
                float dist = distance(positionWS, closestPointWS);

                float radius = max(_LandingRadius, 0.0);
                float inner = max(radius - max(_LandingFeatherWidth, 0.0), 0.0);

                float circleMask = 1.0 - saturate((dist - inner) / max(radius - inner, 0.0001));

                // 円形マスクと水平・垂直方向のフェードを合成
                landingMask = circleMask * horizontalFade * verticalFade;

                // ----- Landing Area Color -----
                // 現在のプレイヤーからCollider中心までのオフセット
                float3 colliderOffset = _PlayerColliderCenterWS.xyz - _PlayerPositionWS.xyz;

                // このフラグメントの真上にプレイヤーがいると仮定する
                float3 virtualColliderCenter = float3(
                                                      positionWS.x + colliderOffset.x,
                                                      _PlayerColliderCenterWS.y,
                                                      positionWS.z + colliderOffset.z
                                                     );

                // 仮想位置でNearMiss判定
                landingColor = CalculateLandingColor(virtualColliderCenter);

                // 領域表示の透明度
                landingMask *= _LandingAreaAlpha;

                // ----- Landing Ring -----
                // 外周の幅
                float ringWidth = clamp(_LandingRingWidth, 0.0, radius);
                // リングの内側の半径
                float ringInnerRadius = radius - ringWidth;
                // 内周のフェザー
                float ringFeather = max(min(_LandingFeatherWidth, ringWidth * 0.5), 0.0001);

                // 内側から外側に向けてリングを表示
                float ringInnerMask = smoothstep(
                    ringInnerRadius,
                    ringInnerRadius + ringFeather,
                    dist
                );
                // 外周のフェザー
                float ringOuterMask = 1.0 - smoothstep(
                    radius - ringFeather,
                    radius,
                    dist
                );

                // リングマスク
                ringMask = ringInnerMask * ringOuterMask;
                // 既存の距離フェードを適用
                ringMask *= horizontalFade * verticalFade;
                // 外周の透明度
                ringMask *= _LandingRingAlpha;

                // 実際のプレイヤー位置で判定色を取得
                ringColor = CalculateLandingColor(_PlayerColliderCenterWS.xyz);

                // ----- Center Marker -----
                // プレイヤーの真下との水平距離
                float centerDist = distance(positionWS.xz, _PlayerPositionWS.xz);

                // 中心マーカーの半径
                float centerRadius = max(_LandingCenterRadius, 0.0);
                float centerInner = max(centerRadius - max(_LandingCenterFeatherWidth, 0.0), 0.0);

                // 円形マスク
                float centerCircleMask = 1.0 - saturate((centerDist - centerInner) / max(centerRadius - centerInner, 0.0001));

                // 既存の距離フェードを適用
                centerMask = centerCircleMask * horizontalFade * verticalFade;
            }

            // ==================================================
            // ----- Flow Particles -----
            // 側面上に下方向へ移動する粒子とトレイルを生成する
            // ==================================================
            float CalculateFlowParticles(float3 positionWS, float3 normalWS)
            {
                // ----- 表示条件 -----
                if (_FlowIntensity <= 0.0 || _FlowParticleDensity <= 0.0)
                {
                    return 0.0;
                }

                // ワールド法線から側面かどうかを判定
                float3 normal = normalize(normalWS);
                // 上面・下面には表示しない
                if (abs(normal.y) >= 0.5)
                {
                    return 0.0;
                }

                // ----- Flow Coordinates -----
                // 面の水平方向を取得
                // Y軸回転した障害物にも対応する
                float3 tangent = normalize(cross(float3(0.0, 1.0, 0.0), normal));

                // ワールド座標を基準とした2次元座標
                float horizontal = dot(positionWS, tangent);

                // 座標を上方向へスクロールさせることで模様を下へ流す
                float vertical = positionWS.y + _FlowSpeed * _Time.y;

                float cellSize = max(_FlowCellSize, 0.001);

                // セル単位の座標
                float2 flowUV = float2(horizontal, vertical) / cellSize;

                // 現在のセル
                float2 baseCell = floor(flowUV);

                // ----- Particle Parameters -----
                // 粒子とトレイルの大きさ
                // 隣接セルまで広がりすぎないように制限
                float particleSize = min(max(_FlowParticleSize, 0.001), cellSize * 0.2);
                float trailWidth = min(max(_FlowTrailWidth, 0.001), cellSize * 0.2);
                float trailLength = min(max(_FlowTrailLength, 0.001), cellSize * 0.8);

                float flowMask = 0.0;

                // ----- Particle Generation -----
                // トレイルがセル境界を越えても途切れないよう
                // 上下の隣接セルも確認する
                [unroll]
                for (int y = -1; y <= 1; y++)
                {
                    float2 cell = baseCell + float2(0.0, (float)y);

                    // セルごとに固定の乱数を生成
                    // セル座標を0～64の範囲で循環させる
                    float2 hashCell = frac(cell / 64.0) * 64.0;
                    // Seedが極端に大きくならないよう係数を調整
                    float seed = dot(hashCell, float2(0.1271, 0.3117));

                    // 粒子を配置するかどうか
                    float spawn = step(Random(seed + 17.3), _FlowParticleDensity);

                    // セル内の粒子位置をランダムに決定
                    // セル境界から少し離して配置する
                    float2 particlePosition = float2(
                        0.25 + Random(seed + 43.7) * 0.5,
                        0.20 + Random(seed + 79.1) * 0.6
                    );

                    // 粒子の中心座標
                    float2 particleCenter = (cell + particlePosition) * cellSize;

                    // フラグメントから粒子中心への相対座標
                    float2 delta = flowUV * cellSize - particleCenter;

                    // ----- Particle Head -----
                    // 粒子の頭を小さな円として描画
                    float headDistance = length(delta);

                    float headMask = 1.0 - smoothstep(particleSize * 0.4, particleSize, headDistance);

                    // ----- Particle Trail -----
                    // トレイルは移動方向と逆側（上方向）へ伸ばす
                    float trailT = saturate(delta.y / trailLength);

                    // トレイルの先端ほど細くする
                    float currentWidth = trailWidth * (1.0 - trailT * 0.7);

                    // 横方向の細さ
                    float trailHorizontal = 1.0 - smoothstep(currentWidth * 0.3, currentWidth, abs(delta.x));

                    // 頭より上側だけ表示し、先端に向かって薄くする
                    float trailVertical = step(0.0, delta.y) * (1.0 - smoothstep(0.0, trailLength, delta.y));

                    float trailMask = trailHorizontal * trailVertical;

                    // ----- Combine -----
                    // 頭とトレイルを合成
                    float particleMask = max(headMask, trailMask);

                    // 粒子の配置確率を適用
                    particleMask *= spawn;

                    // 複数粒子のマスクを合成
                    flowMask = max(flowMask, particleMask);
                }

                return saturate(flowMask);
            }

            // ==================================================
            // ----- Edge Highlight -----
            // 各面の周縁（エッジ）を強調表示する
            // trimUV は各面で 0～1、faceSize はその面のワールド寸法
            // ==================================================
            float CalculateEdgeHighlightMask(float2 trimUV, float2 faceSize)
            {
                // UV空間で各辺までの距離
                float2 uvToEdge = min(trimUV, 1.0 - trimUV);

                // ワールド寸法を考慮して距離を補正
                float2 worldToEdge = uvToEdge * faceSize;

                // 最も近い辺までの距離
                float edgeDistance = min(worldToEdge.x, worldToEdge.y);

                // 線の太さとぼかし幅
                float width = max(_EdgeHighlightWidth, 0.0);
                float feather = max(_EdgeHighlightFeatherWidth, 0.0001);
                float inner = max(width - feather, 0.0);

                // 辺に近いほど 1、離れるほど 0
                float edgeMask = 1.0 - saturate((edgeDistance - inner) / max(width - inner, 0.0001));

                return edgeMask;
            }

            // ==================================================
            // ----- Vertex Shader -----
            // ==================================================
            Varyings vert(Attributes IN)
            {
                Varyings OUT;

                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz); // オブジェクト座標をクリップ空間へ変換
                CalculateBoxProjection(IN.positionOS.xyz, IN.normalOS, OUT.voronoiUV, OUT.trimUV, OUT.faceSize, OUT.faceID);    // 面ごとのUV計算

                // Fresnel
                OUT.positionWS = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);

                return OUT;
            }

            // ==================================================
            // ----- Fragment Shader -----
            // ==================================================
            half4 frag(Varyings IN) : SV_Target
            {
                half4 colorA = SAMPLE_TEXTURE2D(_VoronoiTexA, sampler_VoronoiTexA, IN.voronoiUV);
                half4 colorB = SAMPLE_TEXTURE2D(_VoronoiTexB, sampler_VoronoiTexB, IN.voronoiUV);

                // クロスフェード
                float crossFade = CalculateCrossFade();
                half4 color = lerp(colorA, colorB, crossFade);
                
                // 色調整
                color *= _Color;

                // ----- 円形トリミング -----
                float trimMask = CalculateTrimMask(IN.trimUV, IN.faceSize, IN.faceID);

                float trimAlpha = color.a * trimMask * _TrimAlpha;

                // Fresnel
                float fresnel = CalculateFresnel(IN.positionWS, IN.normalWS);

                // 円形トリミングとFresnelを合成
                color.a = saturate(trimAlpha + fresnel);

                // ----- 接近トリミング -----
                float proximityMask;
                half4 proximityColor;
                CalculateProximityTrim(IN.positionWS, IN.normalWS, proximityMask, proximityColor);

                float proximityAlpha = saturate(proximityMask * proximityColor.a);

                color.rgb = lerp(color.rgb, proximityColor.rgb, proximityAlpha);
                color.a = max(color.a, proximityAlpha);

                // ----- Landing Trim -----
                float landingMask;
                half4 landingColor;
                float centerMask;
                float ringMask;
                half4 ringColor;

                // 着地点トリミングの計算
                CalculateLandingTrim(IN.positionWS, IN.normalWS, landingMask, landingColor, centerMask, ringMask, ringColor);

                // 着地点トリミングの透明度
                float landingAlpha = saturate(landingMask * landingColor.a);
                // 着地点の警告色へ上書きする
                color.rgb = lerp(color.rgb, landingColor.rgb, landingMask);
                // 既存の膜と着地点トリミングの透明度を合成
                color.a = max(color.a, landingAlpha);
                
                // ----- Landing Ring -----
                float ringAlpha = saturate(ringMask * ringColor.a);
                color.rgb = lerp(color.rgb, ringColor.rgb, ringMask);
                color.a = max(color.a, ringAlpha);

                // ----- Landing Center Marker -----
                color.rgb = lerp(color.rgb, half3(0.0, 0.0, 0.0), centerMask);
                color.a = max(color.a, centerMask);
                
                // ----- Flow Particles -----
                // 下方向に流れる白い粒子を既存の膜に重ねる
                // 粒子とトレイルのマスクを取得
                float flowMask = CalculateFlowParticles(IN.positionWS, IN.normalWS);
                // 色と透明度を反映
                float flowAlpha = saturate(flowMask * _FlowIntensity * _FlowColor.a);
                // 粒子の部分を指定色に変更
                color.rgb = lerp(color.rgb, _FlowColor.rgb, flowAlpha);
                // 透明な膜でも粒子が表示されるようにする
                color.a = max(color.a, flowAlpha);

                // ----- Edge Highlight -----
                // フィルムのエッジを最終的に上書きで強調表示する
                // 既存の色・Fresnel・トリミングに影響されない独立レイヤー
                float edgeMask = CalculateEdgeHighlightMask(IN.trimUV, IN.faceSize);
                // エッジ強調の透明度
                float edgeAlpha = saturate(edgeMask * _EdgeHighlightColor.a);
                // 色を上書き寄りで反映
                color.rgb = lerp(color.rgb, _EdgeHighlightColor.rgb, edgeAlpha);
                // 透明度も確保
                color.a = max(color.a, edgeAlpha);

                return color;
            }



            ENDHLSL
        }
    }
}