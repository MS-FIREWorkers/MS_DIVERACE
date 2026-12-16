/*
    Player_CollisionDetector
    20261007  hanaue sho
 */
using UnityEngine;

public enum PlayerImpactType
{
    None,
    Top,
    TopEdge,
    TopEdgeGraze,
    Side,
    BarrierSide,
    BarrierSlope,
}
public struct PlayerImpactInfo
{
    public PlayerImpactType ImpactType;

    public Vector3 Point;
    public Vector3 Normal;

    public Collider Collider;

    public float Distance;

    // TopEdge時の反発方向（水平・正規化済み）
    public Vector3 EdgeDirection;
}

public class Player_CollisionDetector : MonoBehaviour
{
    // --------------------------------------------------
    // ----- Collider -----
    // --------------------------------------------------
    [Header("Collider")]
    [SerializeField] private BoxCollider _boxCollider;
    [SerializeField] private BoxCollider _wallSideCollider;
    public BoxCollider PlayerBoxCollider => _boxCollider;

    // --------------------------------------------------
    // ----- Collision Parameter -----
    // --------------------------------------------------
    [Header("Collision Parameter")]
    [SerializeField] private float _skinWidth = 0.02f;
    [SerializeField, Range(-1.0f, 1.0f)] private float _topNormalThreshold = 0.6f;

    [SerializeField, Min(0.0f)] private float _topEdgeGrazeMargin = 0.0f;

    [Header("Barrier Parameter")]
    [SerializeField, Range(0.0f, 1.0f)]
    private float _barrierSlopeNormalThreshold = 0.05f;

    [Header("NearMiss Parameter")]
    [SerializeField, Min(0.0f)] private float _nearMissEscapeMargin = 0.3f; // ニアミス成立時に 
    [SerializeField, Min(0.0f)] private float _minAssistFallSpeed = 60.0f;     // 判定緩和が始まる落下速度
    [SerializeField, Min(0.0f)] private float _maxAssistFallSpeed = 110.0f;    // 判定緩和が最大になる落下速度
    [SerializeField, Min(0.0f)] private float _minAssistMargin = 0.5f;    // 最小許容距離
    [SerializeField, Min(0.0f)] private float _maxAssistMargin = 0.75f;    // 最大許容距離


    // --------------------------------------------------
    // ----- Unity Events -----
    // --------------------------------------------------
    private void Awake()
    {
        if (_boxCollider == null)
        {
            _boxCollider = GetComponentInChildren<BoxCollider>();
        }
        if (_boxCollider == null)
        {
            Debug.LogError("[Error] BoxCollider Not Found !!");
        }
    }

    // --------------------------------------------------
    // ----- Check Collision -----
    // --------------------------------------------------
    public bool CheckCollision(Vector3 displacement, out PlayerImpactInfo impactInfo, Collider ignoreCollider = null)
    {
        impactInfo = default;

        float distance = displacement.magnitude;

        if (distance <= Mathf.Epsilon)
        {
            return false;
        }

        Vector3 direction = displacement.normalized;

        // BoxCollider の中心をワールド座標へ変換
        Vector3 center = _boxCollider.transform.TransformPoint(_boxCollider.center);

        // Scale 込みの HalfExtents
        Vector3 lossyScale = _boxCollider.transform.lossyScale;
        Vector3 halfExtents = _boxCollider.size * 0.5f;
        halfExtents = Vector3.Scale(halfExtents, new Vector3(Mathf.Abs(lossyScale.x), Mathf.Abs(lossyScale.y), Mathf.Abs(lossyScale.z)));

        Quaternion orientation = _boxCollider.transform.rotation;

        // BoxCast
        RaycastHit[] hits = Physics.BoxCastAll(
                                               center,
                                               halfExtents,
                                               direction,
                                               orientation,
                                               distance + _skinWidth,
                                               ~0,
                                               QueryTriggerInteraction.Ignore
                                               );
        RaycastHit? nearestHit = null;
        float nearestDistance = float.MaxValue;
        
        foreach (RaycastHit originalHit in hits)
        {
            // 自分自身は無視
            if (originalHit.collider.transform.IsChildOf(transform))
            {
                continue;
            }

            if (!IsTargetCollision(originalHit.collider))
            {
                continue;
            }

            if (originalHit.collider == ignoreCollider)
            {
                continue;
            }


            RaycastHit hit = originalHit;

            // ----- 初期重なりの判定 -----
            if (hit.distance <= 0.0001f)
            {
                bool isPenetrating = Physics.ComputePenetration(
                    _boxCollider, _boxCollider.transform.position, _boxCollider.transform.rotation,
                    hit.collider, hit.collider.transform.position, hit.collider.transform.rotation,
                    out Vector3 separationDirection, out float separationDistance
                );

                if (isPenetrating)
                {
                    // BoxCastの仮の法線を、実際の分離方向に置き換える
                    hit.normal = separationDirection;
                }
            }

            if (hit.distance < nearestDistance)
            {
                nearestDistance = hit.distance;
                nearestHit = hit;
            }
        }
        if (!nearestHit.HasValue)
        {
            return false;
        }
        RaycastHit targetHit = nearestHit.Value;

        // 衝突時点のプレイヤーCollider中心
        Vector3 impactCenter = center + direction * targetHit.distance;
        // 衝突タイプと反発方向を取得
        PlayerImpactType impactType = JudgeImpactType(
                                                      targetHit.normal,
                                                      targetHit.collider,
                                                      impactCenter,
                                                      out Vector3 edgeDirection
                                                     );

        // PlayerImpactType の構築
        impactInfo = new PlayerImpactInfo
        {
            ImpactType = impactType,

            Point = targetHit.point,
            Normal = targetHit.normal,

            Collider = targetHit.collider,

            Distance = targetHit.distance,

            EdgeDirection = edgeDirection,
        };

        return true;
    }
    private bool IsTargetCollision(Collider target)
    {
        return
            target.CompareTag("Obstacle") ||
            target.CompareTag("Terrain")  ||
            target.CompareTag("Barrier");
    }
    private PlayerImpactType JudgeImpactType(Vector3 normal, Collider targetCollider, Vector3 impactCenter, out Vector3 edgeDirection)
    {
        edgeDirection = Vector3.zero;

        // ----- Barrier -----
        if (targetCollider.CompareTag("Barrier"))
        {
            float barrierUpDot = Vector3.Dot(normal.normalized, Vector3.up);

            if (barrierUpDot >= _barrierSlopeNormalThreshold)
            {
                return PlayerImpactType.BarrierSlope;
            }

            return PlayerImpactType.BarrierSide;
        }

        // ----- 通常の障害物 -----
        float upDot = Vector3.Dot(normal.normalized, Vector3.up);

        // 上面以外の衝突
        if (upDot < _topNormalThreshold)
        {
            return PlayerImpactType.Side;
        }
        // BoxCollider以外は従来のTop判定
        if (targetCollider is not BoxCollider box)
        {
            return PlayerImpactType.Top;
        }

        // ----- 障害物のローカル座標系 -----
        Transform targetTransform = box.transform;

        // 障害物のローカルBounds
        Bounds targetBounds = new Bounds(box.center, box.size);

        // プレイヤーのローカルBounds
        Bounds playerBounds = GetPlayerLocalBounds(impactCenter, targetTransform);

        // ----- スケール -----
        // ローカル距離をワールド距離へ変換するために使用
        float scaleX = targetTransform.TransformVector(Vector3.right).magnitude;
        float scaleZ = targetTransform.TransformVector(Vector3.forward).magnitude;

        // ----- 各方向への最大はみ出し量 -----
        float overflowPositiveX = Mathf.Max(0.0f, playerBounds.max.x - targetBounds.max.x) * scaleX;
        float overflowNegativeX = Mathf.Max(0.0f, targetBounds.min.x - playerBounds.min.x) * scaleX;

        float overflowPositiveZ = Mathf.Max(0.0f, playerBounds.max.z - targetBounds.max.z) * scaleZ;
        float overflowNegativeZ = Mathf.Max(0.0f, targetBounds.min.z - playerBounds.min.z) * scaleZ;

        // ----- 最大はみ出し量 -----
        float maxOverflow = Mathf.Max(
            overflowPositiveX,
            overflowNegativeX,
            overflowPositiveZ,
            overflowNegativeZ
        );

        // 全体が障害物内に収まっている
        if (maxOverflow <= 0.0f)
        {
            return PlayerImpactType.Top;
        }

        // ----- プレイヤー中心をローカル座標へ変換 -----
        Vector3 localImpactCenter = targetTransform.InverseTransformPoint(impactCenter);

        // ----- TopEdge -----
        Vector3 localEdgeDirection = Vector3.zero;

        // 障害物の端とプレイヤー中心との距離
        float insideDistance = 0.0f;

        if (maxOverflow == overflowPositiveX)
        {
            localEdgeDirection = Vector3.right;
            insideDistance = (targetBounds.max.x - localImpactCenter.x) * scaleX;
        }
        else if (maxOverflow == overflowNegativeX)
        {
            localEdgeDirection = Vector3.left;
            insideDistance = (localImpactCenter.x - targetBounds.min.x) * scaleX;
        }
        else if (maxOverflow == overflowPositiveZ)
        {
            localEdgeDirection = Vector3.forward;
            insideDistance = (targetBounds.max.z - localImpactCenter.z) * scaleZ;
        }
        else
        {
            localEdgeDirection = Vector3.back;
            insideDistance = (localImpactCenter.z - targetBounds.min.z) * scaleZ;
        }

        // ----- 反発方向をワールド座標へ変換 -----
        edgeDirection = targetTransform.TransformVector(localEdgeDirection).normalized;

        // ----- TopEdgeGraze 判定 -----
        if (insideDistance <= _topEdgeGrazeMargin)
        {
            return PlayerImpactType.TopEdgeGraze;
        }

        return PlayerImpactType.TopEdge;
    }

    // --------------------------------------------------
    // ----- ResolvePenetration -----
    // --------------------------------------------------
    public bool ResolvePenetration(Collider ignoreCollider = null)
    {
        // BoxCollider の中心をワールド座標へ変換
        Vector3 center = _boxCollider.transform.TransformPoint(_boxCollider.center);

        // Scale 込みの HalfExtents
        Vector3 lossyScale = _boxCollider.transform.lossyScale;
        Vector3 halfExtents = _boxCollider.size * 0.5f;
        halfExtents = Vector3.Scale(halfExtents, new Vector3(Mathf.Abs(lossyScale.x), Mathf.Abs(lossyScale.y), Mathf.Abs(lossyScale.z)));
        Quaternion orientation = _boxCollider.transform.rotation;

        // 現在の BoxCollider と重なっている Collider を取得
        Collider[] overlaps = Physics.OverlapBox(center, halfExtents, orientation, ~0, QueryTriggerInteraction.Ignore);

        bool resolved = false;
        foreach (Collider other in overlaps)
        {
            if (other.transform.IsChildOf(transform))
            {
                continue;
            }

            if (!IsTargetCollision(other))
            {
                continue;
            }

            if (other == ignoreCollider)
            {
                continue;
            }

            // めり込み量と押し戻し方向を取得
            bool isPenetrating = Physics.ComputePenetration(
                                                            _boxCollider,
                                                            _boxCollider.transform.position,
                                                            _boxCollider.transform.rotation,
                                                            other,
                                                            other.transform.position,
                                                            other.transform.rotation,
                                                            out Vector3 pushDirection,
                                                            out float pushDistance
                                                           );
            if (!isPenetrating)
            {
                continue;
            }

            // 最低限めり込みを解消するだけ押し戻す
            transform.position += pushDirection * (pushDistance + _skinWidth);
            resolved = true;
        }
        return resolved;
    }

    // --------------------------------------------------
    // ----- Check Wall Contact -----
    // 指定した壁が横方向に存在するか確認する
    // gap はプレイヤーColliderと壁の間隔
    // --------------------------------------------------
    public bool CheckWallContact(Collider wallCollider, Vector3 wallNormal, float maxGap, out float gap)
    {
        gap = 0.0f;

        if (wallCollider == null)
        {
            return false;
        }

        // 壁の法線は水平として扱う
        wallNormal.y = 0.0f;
        if (wallNormal.sqrMagnitude <= Mathf.Epsilon)
        {
            return false;
        }

        wallNormal.Normalize();

        // Player Collider
        Vector3 center = _boxCollider.transform.TransformPoint(_boxCollider.center);
        Vector3 scale = _boxCollider.transform.lossyScale;

        Vector3 halfExtents = Vector3.Scale(
                                            _boxCollider.size * 0.5f,
                                            new Vector3(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z))
                                           );

        Quaternion orientation = _boxCollider.transform.rotation;

        // 壁から少し離した場所を始点とする
        float probeOffset = 0.25f;
        Vector3 origin = center + wallNormal * probeOffset;

        float castDistance = probeOffset + maxGap + _skinWidth;

        // 壁の方向へBoxCast
        RaycastHit[] hits = Physics.BoxCastAll(origin, halfExtents, -wallNormal, orientation, castDistance, ~0, QueryTriggerInteraction.Ignore);

        foreach (RaycastHit hit in hits)
        {
            // 現在スライドしている壁のみを対象とする
            if (hit.collider != wallCollider)
            {
                continue;
            }

            // 想定している壁面か確認
            if (Vector3.Dot(hit.normal, wallNormal) < 0.9f)
            {
                continue;
            }

            gap = hit.distance - probeOffset;
            return true;
        }

        return false;
    }

    // --------------------------------------------------
    // ----- Calculate TopEdgeGraze Correction -----
    // 移動後のプレイヤーColliderが障害物の外側へ
    // 抜けるために必要な水平補正量を計算
    // --------------------------------------------------
    public Vector3 CalculateTopEdgeGrazeCorrection(PlayerImpactInfo impactInfo, Vector3 displacement)
    {
        if (impactInfo.ImpactType != PlayerImpactType.TopEdgeGraze)
        {
            return Vector3.zero;
        }

        return CalculateEdgeEscapeCorrection(impactInfo, displacement);
    }
    // --------------------------------------------------
    // ----- Try Get NearMiss Displacement -----
    // --------------------------------------------------
    public bool TryGetNearMissDisplacement(PlayerImpactInfo impactInfo, Vector3 displacement, out Vector3 approachDisplacement, out Vector3 escapeDisplacement)
    {
        approachDisplacement = Vector3.zero;
        escapeDisplacement = Vector3.zero;

        // ----- 衝突種類の確認 -----
        if (impactInfo.ImpactType != PlayerImpactType.Top &&
            impactInfo.ImpactType != PlayerImpactType.TopEdge &&
            impactInfo.ImpactType != PlayerImpactType.TopEdgeGraze)
        {
            return false;
        }
        if (impactInfo.Collider == null)
        {
            return false;
        }
        if (impactInfo.EdgeDirection.sqrMagnitude <= Mathf.Epsilon)
        {
            return false;
        }

        // ----- 衝突直前までの移動量 -----
        float approachDistance = Mathf.Clamp(impactInfo.Distance - _skinWidth, 0.0f, displacement.magnitude);
        approachDisplacement = displacement.normalized * approachDistance;

        // ----- 回避に必要な水平移動量 -----
        escapeDisplacement = CalculateEdgeEscapeCorrection(impactInfo, approachDisplacement);

        if (escapeDisplacement.sqrMagnitude <= Mathf.Epsilon)
        {
            return false;
        }

        // ----- 離脱マージンを追加 -----
        escapeDisplacement += impactInfo.EdgeDirection.normalized * _nearMissEscapeMargin;

        // ----- 回避経路の衝突確認 -----
        if (CheckEscapeCollision(approachDisplacement, escapeDisplacement, impactInfo.Collider))
        {
            return false;
        }

        return true;
    }
    // --------------------------------------------------
    // ----- Calculate Edge Escape Correction -----
    // 障害物の外側へ抜けるために必要な水平補正量を取得
    // --------------------------------------------------
    public Vector3 CalculateEdgeEscapeCorrection(PlayerImpactInfo impactInfo, Vector3 displacement)
    {
        if (impactInfo.Collider is not BoxCollider box)
        {
            return Vector3.zero;
        }
        if (impactInfo.EdgeDirection.sqrMagnitude <= Mathf.Epsilon)
        {
            return Vector3.zero;
        }

        // ----- 障害物のローカル座標系 -----
        Transform targetTransform = box.transform;
        Bounds targetBounds = new Bounds(box.center, box.size);

        // ----- 移動後のプレイヤーCollider -----
        Vector3 center = _boxCollider.transform.TransformPoint(_boxCollider.center) + displacement;
        Bounds playerBounds = GetPlayerLocalBounds(center, targetTransform);

        // ----- スケール -----
        float scaleX = targetTransform.TransformVector(Vector3.right).magnitude;
        float scaleZ = targetTransform.TransformVector(Vector3.forward).magnitude;

        // ----- 回避方向をローカル座標へ変換 -----
        Vector3 localEdgeDirection = targetTransform.InverseTransformVector(impactInfo.EdgeDirection).normalized;

        // ----- 補正量を計算 -----
        Vector3 localCorrection = Vector3.zero;
        if (localEdgeDirection.x > 0.5f)
        {
            localCorrection.x = Mathf.Max(
                0.0f,
                targetBounds.max.x - playerBounds.min.x + _skinWidth / scaleX
            );
        }
        else if (localEdgeDirection.x < -0.5f)
        {
            localCorrection.x = -Mathf.Max(
                0.0f,
                playerBounds.max.x - targetBounds.min.x + _skinWidth / scaleX
            );
        }
        else if (localEdgeDirection.z > 0.5f)
        {
            localCorrection.z = Mathf.Max(
                0.0f,
                targetBounds.max.z - playerBounds.min.z + _skinWidth / scaleZ
            );
        }
        else if (localEdgeDirection.z < -0.5f)
        {
            localCorrection.z = -Mathf.Max(
                0.0f,
                playerBounds.max.z - targetBounds.min.z + _skinWidth / scaleZ
            );
        }

        // ----- ワールド座標へ変換 -----
        Vector3 correction = targetTransform.TransformVector(localCorrection);

        return correction;
    }
    // --------------------------------------------------
    // ----- Check Escape Collision -----
    // --------------------------------------------------
    public bool CheckEscapeCollision(Vector3 startOffset, Vector3 displacement, Collider ignoreCollider = null)
    {
        // ----- Player Collider -----
        Vector3 center = _boxCollider.transform.TransformPoint(_boxCollider.center) + startOffset;

        Vector3 scale = _boxCollider.transform.lossyScale;

        Vector3 halfExtents = Vector3.Scale(_boxCollider.size * 0.5f, new Vector3(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z)));

        Quaternion orientation = _boxCollider.transform.rotation;

        // ----- 開始位置の重なり確認 -----
        Collider[] startOverlaps = Physics.OverlapBox(center, halfExtents, orientation, ~0, QueryTriggerInteraction.Ignore);

        foreach (Collider other in startOverlaps)
        {
            if (other.transform.IsChildOf(transform))
            {
                continue;
            }
            if (!IsTargetCollision(other) || other == ignoreCollider)
            {
                continue;
            }

            return true;
        }

        // ----- 回避経路の確認 -----
        float distance = displacement.magnitude;
        if (distance > Mathf.Epsilon)
        {
            RaycastHit[] hits = Physics.BoxCastAll(center, halfExtents, displacement.normalized, orientation, distance, ~0, QueryTriggerInteraction.Ignore);

            foreach (RaycastHit hit in hits)
            {
                if (hit.collider.transform.IsChildOf(transform))
                {
                    continue;
                }
                if (!IsTargetCollision(hit.collider) || hit.collider == ignoreCollider)
                {
                    continue;
                }

                return true;
            }
        }

        // ----- 移動先の重なり確認 -----
        Vector3 targetCenter = center + displacement;

        Collider[] overlaps = Physics.OverlapBox(targetCenter, halfExtents, orientation, ~0, QueryTriggerInteraction.Ignore);
        foreach (Collider other in overlaps)
        {
            if (other.transform.IsChildOf(transform))
            {
                continue;
            }
            if (!IsTargetCollision(other) || other == ignoreCollider)
            {
                continue;
            }

            return true;
        }

        return false;
    }

    // --------------------------------------------------
    // ----- Try Get NearMiss ImpactInfo -----
    // --------------------------------------------------
    public bool TryGetNearMissImpactInfo(PlayerImpactInfo impactInfo, Vector3 displacement, float fallSpeed, out PlayerImpactInfo nearMissImpactInfo)
    {
        nearMissImpactInfo = impactInfo;

        // ----- 衝突種類の確認 -----
        if (impactInfo.ImpactType != PlayerImpactType.Top &&
            impactInfo.ImpactType != PlayerImpactType.TopEdge &&
            impactInfo.ImpactType != PlayerImpactType.TopEdgeGraze)
        {
            return false;
        }
        if (impactInfo.Collider is not BoxCollider box)
        {
            return false;
        }

        // ----- 衝突時点のプレイヤー中心 -----
        Vector3 currentCenter = _boxCollider.transform.TransformPoint(_boxCollider.center);
        Vector3 impactCenter = currentCenter + displacement.normalized * impactInfo.Distance;

        // ----- 障害物のローカル座標系 -----
        Transform targetTransform = box.transform;

        Bounds targetBounds = new Bounds(box.center, box.size);
        Bounds playerBounds = GetPlayerLocalBounds(impactCenter, targetTransform);

        Vector3 localImpactCenter = targetTransform.InverseTransformPoint(impactCenter);

        // ----- スケール -----
        float scaleX = targetTransform.TransformVector(Vector3.right).magnitude;
        float scaleZ = targetTransform.TransformVector(Vector3.forward).magnitude;
        if (scaleX <= Mathf.Epsilon || scaleZ <= Mathf.Epsilon)
        {
            return false;
        }

        // ----- 各方向への離脱距離 -----
        float escapePositiveX = Mathf.Max(0.0f, targetBounds.max.x - playerBounds.min.x) * scaleX;
        float escapeNegativeX = Mathf.Max(0.0f, playerBounds.max.x - targetBounds.min.x) * scaleX;

        float escapePositiveZ = Mathf.Max(0.0f, targetBounds.max.z - playerBounds.min.z) * scaleZ;
        float escapeNegativeZ = Mathf.Max(0.0f, playerBounds.max.z - targetBounds.min.z) * scaleZ;

        // ----- 最短離脱距離 -----
        float minEscapeDistance = Mathf.Min(escapePositiveX, escapeNegativeX, escapePositiveZ, escapeNegativeZ);
        Vector3 localEscapeDirection;
        float insideDistance;

        // ----- 最短離脱方向 -----
        if (minEscapeDistance == escapePositiveX)
        {
            localEscapeDirection = Vector3.right;
            insideDistance = (targetBounds.max.x - localImpactCenter.x) * scaleX;
        }
        else if (minEscapeDistance == escapeNegativeX)
        {
            localEscapeDirection = Vector3.left;
            insideDistance = (localImpactCenter.x - targetBounds.min.x) * scaleX;
        }
        else if (minEscapeDistance == escapePositiveZ)
        {
            localEscapeDirection = Vector3.forward;
            insideDistance = (targetBounds.max.z - localImpactCenter.z) * scaleZ;
        }
        else
        {
            localEscapeDirection = Vector3.back;
            insideDistance = (localImpactCenter.z - targetBounds.min.z) * scaleZ;
        }

        // ----- 速度に応じた許容距離 -----
        float assistMargin = GetNearMissAssistMargin(fallSpeed);
        float allowedMargin = GetNearMissAllowedMargin(fallSpeed);

        // ----- NearMiss成立範囲の確認 -----
        if (impactInfo.ImpactType == PlayerImpactType.Top &&
            insideDistance > allowedMargin)
        {
            return false;
        }

        // ----- 回避方向をワールド座標へ変換 -----
        nearMissImpactInfo.EdgeDirection = targetTransform.TransformVector(localEscapeDirection).normalized;

        return true;
    }
    // --------------------------------------------------
    // ----- Get NearMiss Assist Margin -----
    // --------------------------------------------------
    private float GetNearMissAssistMargin(float fallSpeed)
    {
        float ratio = Mathf.InverseLerp(_minAssistFallSpeed, _maxAssistFallSpeed, fallSpeed);
        return Mathf.Lerp(_minAssistMargin, _maxAssistMargin, ratio);
    }

    // --------------------------------------------------
    // ----- TryGetWallHandContact -----
    // 指定した壁にRaycastして接触情報を取得
    // --------------------------------------------------
    public bool TryGetWallHandContact(Vector3 origin, Vector3 wallNormal, Collider wallCollider, float maxDistance, out RaycastHit hit)
    {
        hit = default;

        if (wallCollider == null)
        {
            return false;
        }
        if (wallNormal.sqrMagnitude <= Mathf.Epsilon)
        {
            return false;
        }

        wallNormal.Normalize();

        // 壁の方向へRaycast
        Ray ray = new Ray(origin, -wallNormal);

        // 指定した壁だけを判定
        if (!wallCollider.Raycast(ray, out hit, maxDistance))
        {
            return false;
        }

        // 想定している側面か確認
        if (Vector3.Dot(hit.normal, wallNormal) < 0.9f)
        {
            return false;
        }

        return true;
    }

    // --------------------------------------------------
    // ----- Try Get WallSide Candidate -----
    // WallSide用Colliderの範囲内から壁面候補を取得
    // --------------------------------------------------
    public bool TryGetWallSideCandidate(out PlayerImpactInfo impactInfo)
    {
        impactInfo = default;

        if (_wallSideCollider == null)
        {
            return false;
        }

        // ----- WallSide Collider -----
        Transform wallTransform = _wallSideCollider.transform;

        Vector3 center = wallTransform.TransformPoint(_wallSideCollider.center);
        Vector3 scale = wallTransform.lossyScale;

        Vector3 halfExtents = Vector3.Scale(
            _wallSideCollider.size * 0.5f,
            new Vector3(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z))
        );

        Quaternion orientation = wallTransform.rotation;

        // ----- OverlapBox -----
        Collider[] overlaps = Physics.OverlapBox(center, halfExtents, orientation, ~0, QueryTriggerInteraction.Ignore);

        // ----- Ray Direction -----
        Vector3 right = transform.right;
        right.y = 0.0f;
        if (right.sqrMagnitude <= Mathf.Epsilon)
        {
            return false;
        }

        right.Normalize();

        Vector3[] directions = { right, -right };

        // Triggerの中心から左右端までの距離
        float rayDistance = halfExtents.x;

        float nearestDistance = float.MaxValue;
        bool found = false;
        foreach (Collider other in overlaps)
        {
            // 自分自身は除外
            if (other.transform.IsChildOf(transform))
            {
                continue;
            }
            // 障害物以外は除外
            if (!IsWallSlideTarget(other))
            {
                continue;
            }

            // ----- Left / Right Raycast -----
            foreach (Vector3 direction in directions)
            {
                Ray ray = new Ray(center, direction);
                if (!other.Raycast(ray, out RaycastHit hit, rayDistance))
                {
                    continue;
                }

                // 左右方向に向いた側面のみ採用
                float sideDot = Vector3.Dot(hit.normal, -direction);
                if (sideDot < 0.7f)
                {
                    continue;
                }

                // 最も近い候補を採用
                if (hit.distance >= nearestDistance)
                {
                    continue;
                }

                nearestDistance = hit.distance;
                found = true;

                impactInfo = new PlayerImpactInfo
                {
                    ImpactType = PlayerImpactType.None,
                    Point = hit.point,
                    Normal = hit.normal,
                    Collider = other,
                    Distance = hit.distance,
                    EdgeDirection = Vector3.zero
                };
            }
        }

        return found;
    }
    public bool IsWallSlideTarget(Collider target)
    {
        return target.CompareTag("Obstacle") ||
               target.CompareTag("Terrain");
    }

    // --------------------------------------------------
    // ----- Is Overlapping -----
    // 指定したColliderとの重なりを確認する
    // --------------------------------------------------
    public bool IsOverlapping(Collider target)
    {
        if (target == null || !target.enabled || !target.gameObject.activeInHierarchy)
        {
            return false;
        }

        return Physics.ComputePenetration(_boxCollider, _boxCollider.transform.position, _boxCollider.transform.rotation, target, target.transform.position, target.transform.rotation, out _, out _);
    }

    // --------------------------------------------------
    // ----- Get Player Local Bounds -----
    // 指定された座標系におけるPlayerColliderの範囲を取得
    // --------------------------------------------------
    private Bounds GetPlayerLocalBounds(Vector3 worldCenter, Transform targetTransform)
    {
        // ----- Player Collider -----
        Vector3 halfSize = _boxCollider.size * 0.5f;
        Vector3 scale = _boxCollider.transform.lossyScale;
        Quaternion rotation = _boxCollider.transform.rotation;

        Vector3 min = Vector3.one * float.MaxValue;
        Vector3 max = Vector3.one * float.MinValue;

        // ----- 8頂点を取得 -----
        for (int x = -1; x <= 1; x += 2)
        {
            for (int y = -1; y <= 1; y += 2)
            {
                for (int z = -1; z <= 1; z += 2)
                {
                    Vector3 localOffset = new Vector3(
                        halfSize.x * x,
                        halfSize.y * y,
                        halfSize.z * z
                    );
                    Vector3 scaledOffset = Vector3.Scale(localOffset, scale);

                    // ワールド座標へ変換
                    Vector3 worldVertex = worldCenter + rotation * scaledOffset;

                    // 対象のローカル座標へ変換
                    Vector3 localVertex = targetTransform.InverseTransformPoint(worldVertex);

                    min = Vector3.Min(min, localVertex);
                    max = Vector3.Max(max, localVertex);
                }
            }
        }

        // ----- Boundsの生成 -----
        Bounds bounds = new Bounds();
        bounds.SetMinMax(min, max);

        return bounds;
    }

    // --------------------------------------------------
    // ----- Get NearMiss Allowed Margin -----
    // --------------------------------------------------
    public float GetNearMissAllowedMargin(float fallSpeed)
    {
        return _topEdgeGrazeMargin + GetNearMissAssistMargin(fallSpeed);
    }

}
