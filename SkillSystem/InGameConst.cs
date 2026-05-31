using BestHTTP.SecureProtocol.Org.BouncyCastle.Asn1.Mozilla;
using UnityEngine;

public static class InGameConst
{
    public static class Name
    {
        public const string DEAD_ZONE = "DeadZone";
    }
    public static class AdrPath
    {
        public const string DAMAGE_TEXT = "Assets/AddressableAssets/Prefabs/DamageValue.prefab";
        public const string HEAL_TEXT = "Assets/AddressableAssets/Prefabs/HealValue.prefab";
        public const string EFF_POOF = "Assets/AddressableAssets/Prefabs/CFXR Magic Poof.prefab";

        public static class Bullet
        {
            public const string EFF_NORMAL = "Assets/AddressableAssets/Prefabs/Bullet/Effect/Bullet_001_001_02.prefab";
            public const string EFF_FIRE = "Assets/AddressableAssets/Prefabs/Bullet/Effect/Bullet_001_002_02.prefab";
            public const string EFF_THUNDER = "Assets/AddressableAssets/Prefabs/Bullet/Effect/Bullet_001_003_02.prefab";
            public const string EFF_ICE = "Assets/AddressableAssets/Prefabs/Bullet/Effect/Bullet_001_004_02.prefab";
            public const string EFF_TWIST = "Assets/AddressableAssets/Prefabs/Bullet/Effect/Bullet_001_005_02.prefab";
            public const string EFF_LIGHT = "Assets/AddressableAssets/Prefabs/Bullet/Effect/Bullet_001_006_02.prefab";
            public const string EFF_DARK = "Assets/AddressableAssets/Prefabs/Bullet/Effect/Bullet_001_007_02.prefab";
            public const string EFF_NINJA = "Assets/AddressableAssets/Prefabs/Bullet/Effect/Bullet_001_008_02.prefab";
            public const string EFF_SHORT = "Assets/AddressableAssets/Prefabs/Bullet/Effect/Bullet_001_009_02.prefab";
            public const string EFF_LONG = "Assets/AddressableAssets/Prefabs/Bullet/Effect/Bullet_001_010_02.prefab";
        }
        public static class Enemy
        {
            public const string BURN_PREFAB = "Assets/AddressableAssets/Prefabs/CFX4 Fire.prefab";
            public const string FREEZE_PREFAB = "Assets/AddressableAssets/Prefabs/CFXR3 Hit Ice B (Air).prefab";
            public const string BUNRETSU_TRAIL_PREFAB = "Assets/AddressableAssets/Prefabs/Enemy/Eff_506_001_SplitBall.prefab";
            public const string EFF_BLOCKING = "Assets/AddressableAssets/Prefabs/Enemy/Eff_505_001_Block.prefab";
            public const string EFF_BLOCKING_BOSS = "Assets/AddressableAssets/Prefabs/Enemy/Eff_505_002_BossBlock.prefab";
        }
    }
    public static class Param
    {
        /// <summary>
        /// 絶対にゲーム内オブジェクトと干渉しない隔離エリアの座標
        /// </summary>
        public static readonly Vector3 LOST_AREA = new(0, 10f, -10000);

        public static class Skill
        {
            public static class Priority
            {
                /// <summary>
                /// 通常のスキルの発動優先度
                /// </summary>
                public const int NORMALTYPE_PRIORITY = 0;

                /// <summary>
                /// ADD系スキルの発動優先度
                /// </summary>
                public const int GETTYPE_PRIORITY = 1000;
            }
        }

        public static class Player
        {
            public const int DEFAULT_ATTACK_POWER = 10;
            public const int DEFAULT_MAX_HP = 150;

            /// <summary>
            /// 最初から所持している弾の数
            /// </summary>
            public const int DEFAULT_HAVING_BULLET_COUNT = 5;

            /// <summary>
            /// 許容される最小角度
            /// </summary>
            public const float MIN_ANGLE = -65f;
            /// <summary>
            /// 許容される最大角度
            /// </summary>
            public const float MAX_ANGLE = 65f;

            /// <summary>
            /// 基準となる方向ベクトル（例: ワールド座標系の前方方向）
            /// </summary>
            public static readonly Vector3 REFERENCE_DIRECTION = Vector3.forward;
        }

        public static class Bullet
        {
            /// <summary>
            /// 最小角度
            /// </summary>
            public const float MIN_VELOCITY = 0.5f;
            /// <summary>
            /// 角度補正閾値
            /// </summary>
            public const float MIN_VELOCITY_THRESHOLD = 0.49f;

            /// <summary>
            /// 最小速度
            /// </summary>
            public const float MIN_SPEED = 3.2f;
            /// <summary>
            /// 速度補正閾値
            /// </summary>
            public const float MIN_SPEED_THRESHOLD = 3.19f;
            public const float DEBUG_SPEED_CHANGED = 4f;
        }
    }
}