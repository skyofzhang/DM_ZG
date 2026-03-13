using UnityEngine;
using CapybaraDuel.VFX;

/// <summary>
/// 相机跟随：X 轴平滑跟随，Z 轴以固定偏移量跟随目标，Y 固定
/// </summary>
public class CameraFollow : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private float smoothTime = 0.2f;
    [SerializeField] private float fixedY = 6f;
    [SerializeField] private float zOffset = -15f;  // 相机在主角 Z 后方的偏移量

    private float _velX;
    private float _velZ;

    private void LateUpdate()
    {
        if (target == null) return;

        float targetX = Mathf.SmoothDamp(transform.position.x, target.position.x, ref _velX, smoothTime);
        float targetZ = Mathf.SmoothDamp(transform.position.z, target.position.z + zOffset, ref _velZ, smoothTime);
        transform.position = new Vector3(targetX, fixedY, targetZ);
        // 旋转保持 Inspector 中设置的固定俯角，不在代码里修改
    }

    public void Shake(float intensity, float duration)
    {
        GetComponent<CameraShake>()?.Shake(duration, intensity);
    }
}
