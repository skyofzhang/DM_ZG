using UnityEngine;
using CapybaraDuel.Core;

namespace CapybaraDuel.VFX
{
    /// <summary>
    /// 礼物特效总控 - 订阅 OnObstacleSpawned 事件，按 tier 触发：
    ///   1. 全屏冲击波闪光（GiftFlashUI）
    ///   2. 摄像机震动（CameraShake）
    ///   3. 粒子特效（VFXSpawner）
    /// </summary>
    public class GiftEffectController : MonoBehaviour
    {
        private void OnEnable()
        {
            GameManager.OnObstacleSpawned += HandleObstacleSpawned;
        }

        private void OnDisable()
        {
            GameManager.OnObstacleSpawned -= HandleObstacleSpawned;
        }

        private void HandleObstacleSpawned(ObstacleSpawnedData data)
        {
            if (data == null) return;
            int tier = Mathf.Clamp(data.tier, 1, 6);

            // 1. 全屏闪光
            GiftFlashUI.Instance?.PlayFlash(tier);

            // 2. 摄像机震动（tier 越高越猛）
            var shake = CameraShake.Instance;
            if (shake != null)
            {
                switch (tier)
                {
                    case 1:           shake.ShakeSmall();                    break;
                    case 2:           shake.ShakeSmall();                    break;
                    case 3:           shake.ShakeMedium();                   break;
                    case 4:           shake.ShakeMedium();                   break;
                    case 5:           shake.ShakeHeavy();                    break;
                    case 6:           shake.Shake(0.8f, 0.45f);             break;
                }
            }

            // 3. 粒子特效（在主角位置播放）
            var vfx = VFXSpawner.Instance;
            if (vfx != null)
            {
                Vector3 pos = GetHeroPosition();
                if (tier >= 5)
                    vfx.PlayVFX("gift_legend", pos, 3f);
                else if (tier >= 3)
                    vfx.PlayVFX("gift_big", pos, 2f);
                else
                    vfx.PlayVFX("gift_small", pos, 1.5f);
            }
        }

        private static Vector3 GetHeroPosition()
        {
            // 尝试找主角，找不到就用摄像机前方的默认位置
            var hero = GameObject.FindWithTag("Player");
            if (hero != null) return hero.transform.position + Vector3.up * 1f;

            var cam = Camera.main;
            return cam != null ? cam.transform.position + cam.transform.forward * 5f : Vector3.zero;
        }
    }
}
