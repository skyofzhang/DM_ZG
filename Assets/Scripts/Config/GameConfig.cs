using UnityEngine;

[CreateAssetMenu(fileName = "GameConfig", menuName = "Config/GameConfig")]
public class GameConfig : ScriptableObject
{
    [System.Serializable]
    public struct DifficultyParams
    {
        public int duration;
        public float targetDistance;
        public float decayRate;
        public float minSpeed;
    }

    [System.Serializable]
    public struct ObstacleParams
    {
        public string name;
        public float collisionPenalty;
        public float colliderWidth;
        public float moveSpeed;
        public float lifetime;
        public int prewarmCount;
    }

    [Header("服务器配置")]
    public string serverUrl = "ws://111.229.139.80:9001";
    public string httpUrl = "http://111.229.139.80:9001";
    public float heartbeatInterval = 30f;
    public float reconnectDelay = 3f;
    public int maxReconnectAttempts = 3;
    public string roomId = "";

    [Header("主角参数")]
    public float baseMaxSpeed = 8f;
    public float lateralMaxSpeed = 6f;
    public float backwardMaxSpeed = 3f;
    public float acceleration = 15f;
    public float deceleration = 10f;
    public float jumpForce = 8f;
    public float gravity = -20f;
    public float trackHalfWidth = 5.5f;
    public float positionReportInterval = 0.5f;
    public float maxPositionIncrement = 6f;

    [Header("生成参数")]
    public float spawnAheadDistance = 18f;
    public float overshootReturnDist = 5f;

    [Header("难度参数")]
    public DifficultyParams easy = new DifficultyParams
    {
        duration = 900,
        targetDistance = 500f,
        decayRate = 2.5f,
        minSpeed = 0.5f
    };
    public DifficultyParams normal = new DifficultyParams
    {
        duration = 1800,
        targetDistance = 1000f,
        decayRate = 2.0f,
        minSpeed = 0.3f
    };
    public DifficultyParams hard = new DifficultyParams
    {
        duration = 3600,
        targetDistance = 2000f,
        decayRate = 1.5f,
        minSpeed = 0.2f
    };

    [Header("障碍物参数")]
    public ObstacleParams[] tierParams = new ObstacleParams[6];

    public DifficultyParams GetDifficultyParams(string difficulty)
    {
        switch (difficulty)
        {
            case "easy":   return easy;
            case "hard":   return hard;
            default:       return normal;
        }
    }
}
