using System;
using System.Collections.Generic;
using System.Linq;
using Cysharp.Threading.Tasks;
using UnityEngine;

public abstract class BulletBaseBehaviour : DamageAffectBehaviour<BulletBaseBehaviour>
{
    /// <summary>
    /// 衝突位置が関係するスキルなどの為のコールバック
    /// </summary>
    public delegate float DamageCalcOnCollisionModifierCallBack(Bullet owner, Collision targetCollision);

    public enum TypeEnum
    {
        Normal = 0,
        Fire,
        Thunder,
        Ice,
        Twist,
        Light,
        LightSpread,
        Dark,
        Ninja,
        Short,
        Long,
    }

    protected abstract string EFFECT_ADDRESSABLE_PATH { get; }

    public abstract TypeEnum BulletType { get; }

    /// <summary>
    /// 攻撃時にダメージを追加計算する関数のリスト(衝突位置をとれるバージョン)
    /// </summary>
    protected readonly List<DamageCalcOnCollisionModifierCallBack> DamageCalcOnColModifierList = new();

    public override void RefreshParam()
    {
        base.RefreshParam();

        DamageCalcOnColModifierList.Clear();
    }

    /// <summary>
    /// 衝突時に呼ぶ関数
    /// </summary>
    public void Hit(Bullet owner, Collision targetCollision)
    {
        if (targetCollision.gameObject.TryGetComponent<IDamageable>(out var damageable) == true)
        {
            var truePower = CalcTruePower(owner, targetCollision);

            //エフェクト
            ParticlePoolManager.Instance.Play(EFFECT_ADDRESSABLE_PATH, targetCollision.GetContact(0).point);

            //ダメージ適用
            HitAction(truePower, owner, targetCollision);
            foreach (var modifier in ActionModifierList)
            {
                modifier(this, truePower, damageable);
            }
        }
    }

    public override void CopyModifier(BulletBaseBehaviour target)
    {
        base.CopyModifier(target);

        target.DamageCalcOnColModifierList.Clear();
        foreach (var func in DamageCalcOnColModifierList)
        {
            target.AddDamageCalcOnCollisionModifier(func);
        }
    }

    /// <summary>
    /// 攻撃力に乗算補正を外部から掛けたいときはここに関数を追加する
    /// 弾のパラメータ調整を外部からする時もここ
    /// AddDamageCalcModifierでは解決出来ない、衝突位置や衝突対象を含めた計算をしたい場合はこちらを使う
    /// </summary>
    /// <param name="func">戻り値のfloatは係数なので100%増加なら1.0f</param>
    public void AddDamageCalcOnCollisionModifier(DamageCalcOnCollisionModifierCallBack func)
    {
        DamageCalcOnColModifierList.Add(func);
    }

    /// <summary>
    /// 挙動を設定
    /// </summary>
    protected virtual void HitAction(in float truePower, Bullet owner, Collision targetCollision)
    {
        targetCollision.gameObject.GetComponent<IDamageable>().Damage((int)truePower, ElemType, targetCollision.GetContact(0).point);
        GameController.Instance.AddCombo();
    }

    /// <summary>
    /// 最終ダメージの計算式
    /// </summary>
    protected virtual float CalcTruePower(Bullet owner, Collision targetCollision)
    {
        float addRatio = 1;
        AddPowerRatio = 0;
        foreach (var modifier in DamageCalcModifierList)
        {
            addRatio += modifier(this);//TODO 装備・書庫・キャラ能力の乗算系もmodifierに追加
        }
        foreach (var modifier in DamageCalcOnColModifierList)
        {
            addRatio += modifier(owner, targetCollision);
        }
        var truePower = GameController.Instance.Player.AttackPower * (PowerRatio + AddPowerRatio) * addRatio;

        return truePower;
    }
}

public class NormalBulletBehaviour : BulletBaseBehaviour
{
    protected override int SkillID => (int)SkillFactory.ClassType.NULL;//スキルではないのでInitParamを変更してSkillManager.GetSkillを呼ばないようにしておく
    protected override string EFFECT_ADDRESSABLE_PATH => InGameConst.AdrPath.Bullet.EFF_NORMAL;
    protected override float PowerRatio => 1;
    public override TypeEnum BulletType => TypeEnum.Normal;

    protected override void InitParam()
    {
        MySkillData = null;
    }
}
public class FireBulletBehaviour : BulletBaseBehaviour
{
    protected override int SkillID => (int)SkillFactory.ClassType.FireBulletGetSkill;
    protected override string EFFECT_ADDRESSABLE_PATH => InGameConst.AdrPath.Bullet.EFF_FIRE;
    protected override float PowerRatio => 2;
    public override TypeEnum BulletType => TypeEnum.Fire;

    protected override void HitAction(in float truePower, Bullet owner, Collision targetCollision)
    {
        if (targetCollision.gameObject.TryGetComponent<Enemy>(out var enemy))
        {
            enemy.SetStatusEffect(new BurnEffectBehaviour(enemy, truePower, int.Parse(MySkillData.SkillDescriptionFirstValue)));
        }

        base.HitAction(truePower, owner, targetCollision);
    }
}
public class ThunderBulletBehaviour : BulletBaseBehaviour
{
    protected override int SkillID => (int)SkillFactory.ClassType.ThunderBulletGetSkill;
    protected override string EFFECT_ADDRESSABLE_PATH => InGameConst.AdrPath.Bullet.EFF_THUNDER;
    protected override float PowerRatio => 2;
    public override TypeEnum BulletType => TypeEnum.Thunder;

    /// <summary>
    /// 雷の連鎖数
    /// </summary>
    public int ChainCount = 0;

    protected override float CalcTruePower(Bullet owner, Collision targetCollision)
    {
        ChainCount = 0;
        return base.CalcTruePower(owner, targetCollision);
    }

    protected override void HitAction(in float truePower, Bullet owner, Collision targetCollision)
    {
        if (targetCollision.gameObject.TryGetComponent<Enemy>(out var enemy) == true)
        {
            //本体へダメージ
            enemy.Damage((int)truePower, ElemType, targetCollision.GetContact(0).point);
            GameController.Instance.AddCombo();

            //周囲8マスに居る敵からランダムにChainCount体へ連鎖ダメージ
            ChainCount += int.Parse(MySkillData.SkillDescriptionFirstValue);//基本は 0 + SkillDescriptionFirstValue になるが、modifierで加算されている場合はさらに増加する
            var targets = enemy.MyTargetPoint.Surrounding8Points.Where(point => point != null && point.InUse == true && point.InUseGameObject != null)
                                                                    .Select(point => point.InUseGameObject.GetComponent<Enemy>())
                                                                    .Where(e => e != null && e != enemy)
                                                                    .Distinct()
                                                                    .Shuffle().Take(ChainCount);
            foreach (var target in targets)
            {
                ParticlePoolManager.Instance.Play(EFFECT_ADDRESSABLE_PATH, target.transform.position);

                target.Damage((int)truePower, ElemType, null);
            }
        }
    }
}
public class IceBulletBehaviour : BulletBaseBehaviour
{
    protected override int SkillID => (int)SkillFactory.ClassType.IceBulletGetSkill;
    protected override string EFFECT_ADDRESSABLE_PATH => InGameConst.AdrPath.Bullet.EFF_ICE;
    protected override float PowerRatio => 2;
    public override TypeEnum BulletType => TypeEnum.Ice;

    public int AddFreezeChanceValue = 0;

    protected override float CalcTruePower(Bullet owner, Collision targetCollision)
    {
        AddFreezeChanceValue = 0;
        return base.CalcTruePower(owner, targetCollision);
    }

    protected override void HitAction(in float truePower, Bullet owner, Collision targetCollision)
    {
        if (targetCollision.gameObject.TryGetComponent<Enemy>(out var enemy))
        {
            var rand = new System.Random();
            var val = rand.Next(1, 101);//1-100%
            if (val <= int.Parse(MySkillData.SkillDescriptionFirstValue) + AddFreezeChanceValue)
            {
                enemy.SetStatusEffect(new FreezeEffectBehaviour(enemy, truePower, 1));
            }
        }

        base.HitAction(truePower, owner, targetCollision);
    }
}
public class TwistBulletBehaviour : BulletBaseBehaviour
{// Twistは必ず最後尾に配置されるのを覚えておくこと
    protected override int SkillID => (int)SkillFactory.ClassType.TwistBulletGetSkill;
    protected override string EFFECT_ADDRESSABLE_PATH => InGameConst.AdrPath.Bullet.EFF_TWIST;
    protected override float PowerRatio => 5;
    public override TypeEnum BulletType => TypeEnum.Twist;

    protected override void HitAction(in float truePower, Bullet owner, Collision targetCollision)
    {
        var damageable = targetCollision.gameObject.GetComponent<IDamageable>();

        // 敵を貫通しステージ奥と両端の壁以外に跳ね返らない。
        if (damageable is Enemy)
        {
            // 物理的な衝突を無視して貫通させる
            Collider myCollider = owner.GetComponent<Collider>();
            Collider otherCollider = targetCollision.collider;
            Physics.IgnoreCollision(myCollider, otherCollider, true);

            // 反発力がかからないようにするために、衝突後の力を制御
            owner.MyRigid.Body.velocity = owner.MyRigid.PreviousFrameVelocity;

            //ちょっと待ってから判定を復活させる
            UniTask.Void(async () =>
            {
                await UniTask.Delay(TimeSpan.FromSeconds(0.5f));//TODO 0.5fは長くないか要検証
                Physics.IgnoreCollision(myCollider, otherCollider, false);
            });
        }

        base.HitAction(truePower, owner, targetCollision);
    }
}
public class LightBulletBehaviour : BulletBaseBehaviour
{
    protected override int SkillID => (int)SkillFactory.ClassType.LightBulletGetSkill;
    protected override string EFFECT_ADDRESSABLE_PATH => InGameConst.AdrPath.Bullet.EFF_LIGHT;
    protected override float PowerRatio => 3;
    public override TypeEnum BulletType => TypeEnum.Light;

    protected override void HitAction(in float truePower, Bullet owner, Collision targetCollision)
    {
        // 命中時、Xつのボールに分裂して消滅
        int spreadCount = int.Parse(MySkillData.SkillDescriptionFirstValue);
        for (int i = 0; i < spreadCount; i++)
        {
            //召喚
            var childInstance = GameObjectManager.Instance.PickGameObject(GameController.Instance.Player.LightBulletObject, InGameConst.Param.LOST_AREA);

            //初期化
            var childBullet = childInstance.GetComponent<Bullet>();
            var childBehaviour = new LightSpreadBulletBehaviour();
            CopyModifier(childBehaviour);
            childBullet.CurrentBulletBehaviour = childBehaviour;

            //AI謹製ハイパー角度計算
            var velocity = owner.MyRigid.Body.velocity;
            float angle = (i % spreadCount) * 360f / spreadCount;
            Vector3 dir = Quaternion.Euler(0f, angle, 0f) * velocity.normalized;
            velocity = dir * velocity.magnitude;

            //座標設定して前進
            childInstance.transform.position = new Vector3(owner.transform.position.x, 0.75f, owner.transform.position.z);
            childInstance.GetComponent<Rigidbody>().velocity = velocity;
        }

        base.HitAction(truePower, owner, targetCollision);

        owner.DestroyBullet();
    }
}
public class LightSpreadBulletBehaviour : BulletBaseBehaviour
{
    protected override int SkillID => (int)SkillFactory.ClassType.LightBulletGetSkill;//LightスキルのマスタにLightSpreadの威力が書かれている
    protected override string EFFECT_ADDRESSABLE_PATH => InGameConst.AdrPath.Bullet.EFF_LIGHT;
    // 分裂後の攻撃力はY%。
    protected override float PowerRatio => int.Parse(MySkillData.SkillDescriptionSecondValue) / 100f;
    public override TypeEnum BulletType => TypeEnum.LightSpread;
}
public class DarkBulletBehaviour : BulletBaseBehaviour
{
    protected override int SkillID => (int)SkillFactory.ClassType.DarkBulletGetSkill;
    protected override string EFFECT_ADDRESSABLE_PATH => InGameConst.AdrPath.Bullet.EFF_DARK;
    protected override float PowerRatio => 20;
    public override TypeEnum BulletType => TypeEnum.Dark;

    protected override void HitAction(in float truePower, Bullet owner, Collision targetCollision)
    {
        base.HitAction(truePower, owner, targetCollision);

        owner.DestroyBullet();
    }
}
public class NinjaBulletBehaviour : BulletBaseBehaviour
{
    protected override int SkillID => (int)SkillFactory.ClassType.NinjaBulletGetSkill;
    protected override string EFFECT_ADDRESSABLE_PATH => _effectPath;
    private string _effectPath = InGameConst.AdrPath.Bullet.EFF_NORMAL;
    protected override float PowerRatio => 1;

    public override TypeEnum BulletType => TypeEnum.Ninja;

    public override void RefreshParam()
    {
        base.RefreshParam();

        //Refresh後に必ず以下のModifierを自身に付与する
        AddDamageCalcOnCollisionModifier(CheckBackAttack);

        // Hit時の場所によってAddPowerRatioを変動させる
        float CheckBackAttack(Bullet owner, Collision targetCollision)
        {
            // 敵の正面方向
            Vector3 forward = new(0, 0, -1);

            var hitPosition = targetCollision.GetContact(0).point;

            Vector3 hitPos = new(hitPosition.x, 0, hitPosition.z);
            Vector3 targetPos = new(targetCollision.transform.position.x, 0, targetCollision.transform.position.z);

            // ダメージが当たった方向ベクトル
            Vector3 directionToHit = (hitPos - targetPos).normalized;

            // 正面からの角度を計算
            float angle = Vector3.Angle(forward, directionToHit);

            // 背面90°
            // angleの最大値180(真後ろ) - 45(背面の半分) = 135
            float frontAngleThreshold = 135f;

            //背面90°に入っていればAddPowerRatioを変更
            if (angle > frontAngleThreshold)
            {
                AddPowerRatio += int.Parse(MySkillData.SkillDescriptionFirstValue) / 100f - PowerRatio;

                //エフェクトもここで変えるようにしてみる
                _effectPath = InGameConst.AdrPath.Bullet.EFF_NINJA;
            }
            else
            {
                _effectPath = InGameConst.AdrPath.Bullet.EFF_NORMAL;
            }

            //パラメータ調整のみのためダメージ上昇係数は0で返す。
            return 0.0f;
        }
    }
}
public class ShortBulletBehaviour : BulletBaseBehaviour
{
    protected override int SkillID => (int)SkillFactory.ClassType.ShortBulletGetSkill;
    protected override string EFFECT_ADDRESSABLE_PATH => InGameConst.AdrPath.Bullet.EFF_SHORT;
    protected override float PowerRatio => 1;
    public override TypeEnum BulletType => TypeEnum.Short;

    public override void RefreshParam()
    {
        base.RefreshParam();

        //Refresh後に必ず以下のModifierを自身に付与する
        AddDamageCalcOnCollisionModifier(CheckShortRange);

        // Hit時の場所によってPowerRatioを変動させる
        float CheckShortRange(Bullet owner, Collision targetCollision)
        {
            // 敵の位置が最も近い場合はX%、一列遠ざかる毎にY%減。最低100%
            float ratio = int.Parse(MySkillData.SkillDescriptionFirstValue) / 100f;

            if (targetCollision.gameObject.TryGetComponent<Enemy>(out var enemy) == true)
            {
                var colmnNumber = enemy.MyTargetPoint.ColumnNumber;
                var reduceCount = colmnNumber - 1;// colmnNumberは1が最前列であり、最前列は減少無し。
                var reduceRatio = int.Parse(MySkillData.SkillDescriptionSecondValue) / 100f;
                ratio -= reduceRatio * reduceCount;
                if (ratio < 1) { ratio = 1; }

                AddPowerRatio += ratio - PowerRatio;
            }

            //パラメータ調整のみのためダメージ上昇係数は0で返す。
            return 0.0f;
        }
    }
}
public class LongBulletBehaviour : BulletBaseBehaviour
{
    protected override int SkillID => (int)SkillFactory.ClassType.LongBulletGetSkill;
    protected override string EFFECT_ADDRESSABLE_PATH => InGameConst.AdrPath.Bullet.EFF_LONG;
    protected override float PowerRatio => 1;
    public override TypeEnum BulletType => TypeEnum.Long;

    public override void RefreshParam()
    {
        base.RefreshParam();

        //Refresh後に必ず以下のModifierを自身に付与する
        AddDamageCalcOnCollisionModifier(CheckLongRange);

        // Hit時の場所によってAddPowerRatioを変動させる
        float CheckLongRange(Bullet owner, Collision targetCollision)
        {
            // 敵の位置が最も遠い場合はX%、一列近づく毎にY%減。最低100%
            float ratio = int.Parse(MySkillData.SkillDescriptionFirstValue) / 100f;

            if (targetCollision.gameObject.TryGetComponent<Enemy>(out var enemy) == true)
            {
                var colmnNumber = enemy.MyTargetPoint.ColumnNumber;
                var reduceCount = GameController.NUMBER_OF_COLUMNS - (colmnNumber + 1);// colmnNumberは9が最後列であり、最後列は減少無し。
                var reduceRatio = int.Parse(MySkillData.SkillDescriptionSecondValue) / 100f;
                ratio -= reduceRatio * reduceCount;
                if (ratio < 1) { ratio = 1; }

                AddPowerRatio = ratio - PowerRatio;
            }

            //ダメージ増幅効果は無いため上昇係数は0で返す。
            return 0.0f;
        }
    }
}

