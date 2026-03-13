using System.Collections;
using UnityEngine;
using TMPro;

/// <summary>
/// 障碍物单位：初始化时锁定朝向英雄的方向，随后沿该方向匀速直线移动，
/// 越过英雄初始位置一段距离后自动回池；碰到英雄则播动画并延迟回池。
/// </summary>
public class ObstacleUnitController : MonoBehaviour
{
    public string ObstacleId { get; set; }
    public int Tier { get; set; }
    public float CollisionPenalty { get; set; }
    public bool HasCollided { get; set; }

    // 初始化后固定，不再追踪英雄实时位置
    private Vector3 _moveDir;
    private float _moveSpeed;
    private float _lifetime;
    private float _timer;

    // 出生点到英雄的距离 + 超出量 = 总行驶距离阈值
    private Vector3 _spawnPos;
    private float _despawnDistSq;     // 超过此行驶距离平方即回池（避免每帧 sqrt）
    private const float OVERSHOOT = 8f; // 越过英雄初始位置后再走 8m 消失

    [SerializeField] private TMP_Text _sponsorLabel;
    [SerializeField] private Animator _animator;

    private static readonly float[] MOVE_SPEEDS = { 0, 8, 7, 9, 6, 8, 7 };

    public void Initialize(string obstacleId, int tier, float collisionPenalty,
                           string sponsorName, string sponsorAvatar, Vector3 heroPos)
    {
        ObstacleId   = obstacleId;
        Tier         = Mathf.Clamp(tier, 0, 6);
        CollisionPenalty = collisionPenalty;
        HasCollided  = false;
        _timer       = 0f;

        _spawnPos  = transform.position;
        // 每只障碍物速度加 ±25% 随机扰动，让同批次怪物不整齐划一
        _moveSpeed = MOVE_SPEEDS[Tier] * Random.Range(0.8f, 1.25f);
        _lifetime  = GetLifetime(Tier);

        // 方向在初始化时锁定，此后不再更新
        Vector3 toHero = heroPos - _spawnPos;
        float dist = toHero.magnitude;
        _moveDir = dist > 0.001f ? toHero / dist : Vector3.back;
        float despawnDist = dist + OVERSHOOT;
        _despawnDistSq = despawnDist * despawnDist; // 存平方，Update 里省掉 sqrt

        // 朝向目标
        if (_moveDir != Vector3.zero)
            transform.rotation = Quaternion.LookRotation(_moveDir);

        // Animator 只在碰撞 Hit 时才需要，平时禁用省掉每帧状态机开销
        if (_animator != null) _animator.enabled = false;

        if (_sponsorLabel != null)
            _sponsorLabel.text = sponsorName;
    }

    private void Update()
    {
        _timer += Time.deltaTime;

        if (HasCollided)
            return; // 碰撞后由 ReturnAfterDelay 负责回池

        // 沿固定方向匀速前进
        transform.position += _moveDir * _moveSpeed * Time.deltaTime;

        // 行驶距离超过阈值（越过英雄初始位置 + OVERSHOOT）→ 回池（sqrMagnitude 避免每帧 sqrt）
        if ((transform.position - _spawnPos).sqrMagnitude >= _despawnDistSq)
        {
            ReturnToPool();
            return;
        }

        // 保底：超过生命周期也回池
        if (_timer >= _lifetime)
            ReturnToPool();
    }

    public void OnHitHero()
    {
        if (HasCollided) return;
        HasCollided = true;
        if (_animator != null)
        {
            _animator.enabled = true; // 碰撞时才启用 Animator 播放 Hit 动画
            _animator.SetTrigger("Hit");
        }
        StartCoroutine(ReturnAfterDelay(1f));
    }

    public void ReturnToPool()
    {
        ObstacleManager.Instance?.ReturnToPool(Tier, gameObject);
    }

    private static float GetLifetime(int tier)
    {
        float[] lifetimes = { 0, 6, 10, 12, 15, 20, 25 };
        int i = Mathf.Clamp(tier, 0, lifetimes.Length - 1);
        return lifetimes[i];
    }

    private IEnumerator ReturnAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        ReturnToPool();
    }
}
