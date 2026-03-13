using System;
using UnityEngine;
using CapybaraDuel.Core;
using CapybaraDuel.VFX;

/// <summary>
/// 跑酷主角控制器：键盘输入、物理移动、跳跃、碰撞减速、距离统计
/// </summary>
public class HeroController : MonoBehaviour
{
    [SerializeField] private LayerMask groundLayer;

    private Rigidbody _rb;
    private Animator _animator;

    private float _baseMaxSpeed = 8f;
    private float _lateralMaxSpeed = 6f;
    private float _backwardMaxSpeed = 3f;
    private float _acceleration = 15f;
    private float _jumpForce = 8f;
    private float _speedPenalty = 0f;
    private float _decayRate = 2f;
    private float _minSpeed = 0.3f;
    private bool _isGrounded = false;
    private float _totalDistance = 0f;
    private float _reportTimer = 0f;
    private const float REPORT_INTERVAL = 0.5f;
    private const float TRACK_HALF_WIDTH = 5.5f;
    private float _moveH, _moveV, _effectiveMax;
    private float _spawnZ;                          // 出生点Z坐标（后退下限）
    private Vector3 _spawnPosition;                 // 出生点完整坐标（新局重置位置用）

    // 朝向旋转速度（Slerp 系数）
    private float _rotationSpeed = 10f;
    // 碰撞击退冲量（ForceMode.Impulse，向世界后方 -Z）
    private float _knockbackForce = 4f;

    // 击退保护期：期间不强制覆盖 Z 速度，让物理自然播放击退
    private float _knockbackTimer = 0f;
    private const float KNOCKBACK_DURATION = 0.4f;

    // 终点标志：到达终点后禁止继续前进
    private bool _goalReached = false;

    public float TotalDistance => _totalDistance;
    public float SpawnPositionZ => _spawnPosition.z;   // 出生点Z（供TrackManager计算终点用）
    public float CurrentSpeed => _rb != null ? _rb.velocity.magnitude : 0f;
    public float ForwardSpeed => _rb != null ? Vector3.Dot(_rb.velocity, transform.forward) : 0f;
    public float ForwardSpeedPositive => _moveV > 0 ? _moveV * Mathf.Max(_minSpeed, _baseMaxSpeed - _speedPenalty) : 0f;
    public float SpeedRatio => Mathf.Clamp01((_baseMaxSpeed - _speedPenalty) / _baseMaxSpeed);

    public static event Action<float> OnDistanceUpdated;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody>();
        _animator = GetComponent<Animator>();
        _spawnZ = transform.position.z;
        _spawnPosition = transform.position;        // 记录完整出生点坐标
    }

    private void Start()
    {
        GameManager.OnGoalReached += HandleGoalReachedEvent;
    }

    private void OnDestroy()
    {
        GameManager.OnGoalReached -= HandleGoalReachedEvent;
    }

    private void HandleGoalReachedEvent(GoalReachedData data)
    {
        _goalReached = true;
        // 立即制动 Z 轴速度，防止冲过终点地块
        if (_rb != null)
            _rb.velocity = new Vector3(_rb.velocity.x, _rb.velocity.y, 0f);
        Debug.Log("[Hero] 到达终点，禁止继续前进");
    }

    private void Update()
    {
        // 距离 = 实际世界 Z 位移（始终更新，不依赖游戏状态）
        // 终点地块放在 spawnZ + targetDistance，英雄到达该 Z 时 _totalDistance == targetDistance
        _totalDistance = Mathf.Max(0f, transform.position.z - _spawnPosition.z);
        OnDistanceUpdated?.Invoke(_totalDistance);

        if (GameManager.Instance == null || !GameManager.Instance.IsRunning)
            return;

        float dt = Time.deltaTime;

        _isGrounded = Physics.Raycast(transform.position + Vector3.up * 0.05f, Vector3.down, 0.15f, groundLayer);

        _speedPenalty = Mathf.Max(0, _speedPenalty - _decayRate * dt);

        _moveH = Input.GetAxisRaw("Horizontal");
        _moveV = Input.GetAxisRaw("Vertical");

        // 到达终点后禁止前进（可横向走动，不可再向前）
        if (_goalReached && _moveV > 0f) _moveV = 0f;

        if (Input.GetKeyDown(KeyCode.Space) && _isGrounded)
            _rb.AddForce(Vector3.up * _jumpForce, ForceMode.Impulse);

        float x = transform.position.x;
        if (x < -TRACK_HALF_WIDTH || x > TRACK_HALF_WIDTH)
        {
            x = Mathf.Clamp(x, -TRACK_HALF_WIDTH, TRACK_HALF_WIDTH);
            _rb.MovePosition(new Vector3(x, transform.position.y, transform.position.z));
        }

        _reportTimer += dt;
        if (_reportTimer >= REPORT_INTERVAL)
        {
            _reportTimer = 0f;
            ReportPosition();
        }

        // 根据输入方向平滑旋转主角，完全朝向行进方向（含后退、纯横向）
        RotateTowardMovement(dt);
    }

    private void RotateTowardMovement(float dt)
    {
        float absH = Mathf.Abs(_moveH);
        float absV = Mathf.Abs(_moveV);
        if (absH < 0.01f && absV < 0.01f) return;

        Vector3 moveDir = new Vector3(_moveH, 0f, _moveV).normalized;
        if (moveDir.sqrMagnitude < 0.01f) return;

        Quaternion targetRot = Quaternion.LookRotation(moveDir);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, _rotationSpeed * dt);
    }

    private void FixedUpdate()
    {
        if (GameManager.Instance == null || !GameManager.Instance.IsRunning || _rb == null)
            return;

        // 击退保护期：只控制横向，让击退的 Z 速度物理自然衰减
        if (_knockbackTimer > 0f)
        {
            _knockbackTimer -= Time.fixedDeltaTime;
            float targetX = _moveH * _lateralMaxSpeed;
            float velZ = _rb.velocity.z;
            // 出生点保底：击退冲量也不能把主角推过出生点
            if (transform.position.z <= _spawnZ && velZ < 0f)
                velZ = 0f;
            _rb.velocity = new Vector3(
                Mathf.Lerp(_rb.velocity.x, targetX, _acceleration * Time.fixedDeltaTime),
                _rb.velocity.y,
                velZ
            );
            return;
        }

        // 击退结束后正常控制
        // 前进速度下限提高到 35% baseSpeed（约 2.8m/s），避免被高tier障碍锁死前进
        float effectiveForwardMax = Mathf.Max(_baseMaxSpeed * 0.35f, _baseMaxSpeed - _speedPenalty);
        Vector3 targetVel;
        targetVel.x = _moveH * _lateralMaxSpeed;
        targetVel.z = _moveV > 0f
            ? _moveV * effectiveForwardMax
            : _moveV * _backwardMaxSpeed;
        targetVel.y = _rb.velocity.y;

        // 禁止后退超过出生点
        if (transform.position.z <= _spawnZ && targetVel.z < 0f)
            targetVel.z = 0f;

        _rb.velocity = Vector3.Lerp(_rb.velocity, targetVel, _acceleration * Time.fixedDeltaTime);

        // 硬性位置保底：无论何种原因（冲量/物理穿透），z 不得低于出生点
        if (_rb.position.z < _spawnZ)
        {
            _rb.MovePosition(new Vector3(_rb.position.x, _rb.position.y, _spawnZ));
            if (_rb.velocity.z < 0f)
                _rb.velocity = new Vector3(_rb.velocity.x, _rb.velocity.y, 0f);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        var obs = other.GetComponent<ObstacleUnitController>();
        if (obs == null || obs.HasCollided)
            return;

        obs.OnHitHero();
        _speedPenalty += obs.CollisionPenalty;

        // 击退：向跑道后方（-Z）施加冲量，让主角被撞退一段距离
        if (_rb != null)
        {
            _rb.AddForce(Vector3.back * _knockbackForce, ForceMode.Impulse);
            _knockbackTimer = KNOCKBACK_DURATION;   // 启动击退保护期
        }

        _animator?.SetTrigger("Impact");
        CameraShake.Instance?.Shake(0.3f, 0.2f);
        NetworkManager.Instance?.SendHeroCollision(obs.ObstacleId, obs.Tier, 1, obs.CollisionPenalty);
    }

    public void ReportPosition()
    {
        NetworkManager.Instance?.SendHeroPosition(_totalDistance, transform.position.x, ForwardSpeedPositive);
    }

    public void SetDifficultyParams(float decayRate, float minSpeed)
    {
        _decayRate = decayRate;
        _minSpeed = minSpeed;
    }

    public void ResetForNewGame(float decayRate, float minSpeed)
    {
        _speedPenalty = 0f;
        _totalDistance = 0f;
        _knockbackTimer = 0f;
        _reportTimer = REPORT_INTERVAL; // 确保重置后第一次上报是 0m，而不是上一局遗留值
        _goalReached = false;
        if (_rb != null)
        {
            _rb.velocity = Vector3.zero;
            _rb.angularVelocity = Vector3.zero;
            // 传送回出生点，让下一局从初始位置开始
            _rb.MovePosition(_spawnPosition);
        }
        // 重置朝向（面向 +Z 前方）
        transform.rotation = Quaternion.identity;
        SetDifficultyParams(decayRate, minSpeed);
        Debug.Log($"[Hero] ResetForNewGame → position={_spawnPosition}, decayRate={decayRate}, minSpeed={minSpeed}");
    }

    public void ForceSetDistance(float dist)
    {
        _totalDistance = dist;
    }
}
