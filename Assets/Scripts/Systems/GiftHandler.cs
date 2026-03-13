using System;
using UnityEngine;
using CapybaraDuel.Core;

/// <summary>
/// 礼物处理 - 收到礼物后转发给 GiftNotificationUI（通过 OnGiftReceived 事件）
/// </summary>
public class GiftHandler : MonoBehaviour
{
    public event Action<GiftReceivedData> OnGiftReceived;

    public void HandleGift(GiftReceivedData gift)
    {
        OnGiftReceived?.Invoke(gift);
    }
}
