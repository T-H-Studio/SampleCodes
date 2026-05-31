using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static InGameConst;

public abstract class SpellBaseBehaviour : DamageAffectBehaviour<SpellBaseBehaviour>
{
    public int MultiCastCount = 0;

    /// <summary>
    /// Spellが発動できるなら発動
    /// </summary>
    public virtual bool TryPlay()
    {
        bool isCorrect = IsCorrect();
        if (isCorrect == true)
        {
            Play();
        }

        return isCorrect;
    }

    /// <summary>
    /// 判定成功時に呼ぶ関数
    /// </summary>
    protected void Play()
    {
        var truePower = CalcTruePower();

        //ダメージ適用 MultiCastCountの数だけ多重詠唱する
        var targets = CalcTarget();
        for (int i = 0; i < (1 + MultiCastCount); i++)
        {
            foreach (var target in targets)
            {
                PlayAction(truePower, target);
                foreach (var modifier in ActionModifierList)
                {
                    modifier(this, truePower, target);
                }
            }
        }
    }

    /// <summary>
    /// Spellの発動条件を設定
    /// </summary>
    protected abstract bool IsCorrect();

    /// <summary>
    /// 挙動を設定
    /// </summary>
    protected abstract void PlayAction(in float truePower, IDamageable damageable);

    /// <summary>
    /// Spellの適用対象を設定
    /// </summary>
    protected abstract List<IDamageable> CalcTarget();

    /// <summary>
    /// 最終ダメージの計算式
    /// </summary>
    protected virtual float CalcTruePower()
    {
        float addRatio = 1;
        AddPowerRatio = 0;
        MultiCastCount = 0;
        foreach (var modifier in DamageCalcModifierList)
        {
            addRatio += modifier(this);//TODO 装備・書庫・キャラ能力の乗算系もmodifierに追加
        }
        var truePower = GameController.Instance.Player.AttackPower * (PowerRatio + AddPowerRatio) * addRatio;

        return truePower;
    }
}

/*
//将来、装備についている攻撃スキルなどもこうやって作れる
/// <summary>
/// 装備系スペル
/// </summary>
public abstract class EquipSpellBaseBehaviour : SpellBaseBehaviour
{}
*/

//-----------------------------------------------------------------------
/// <summary>
/// 状態異常スペル ちょっと違うが似ているのでクラスを流用
/// </summary>
public abstract class StatusEffectBehaviour : SpellBaseBehaviour
{
    protected abstract string EFFECT_PREFAB_ADDRESSABLE_PATH { get; }
    protected override float PowerRatio => 0;
    protected override int SkillID => (int)SkillFactory.ClassType.NULL;//NULLなのでInitParamを隠ぺいすること    

    protected readonly Enemy _owner;
    protected float _damage;
    public int KeepCount { get; protected set; }

    protected GameObject _effectPrefab => AddressablePrefabCacher.Instance.GetLoadedAddressablePrefab(EFFECT_PREFAB_ADDRESSABLE_PATH);
    protected GameObject _effectInstance;

    public abstract StatusEffectType EffectType { get; }

    public StatusEffectBehaviour(Enemy owner, float damage, int keepCount) : base()
    {
        _owner = owner;
        _damage = damage;
        KeepCount = keepCount;
    }

    public virtual void CreateEffect()
    {
        var pref = _effectPrefab;
        _effectInstance = Object.Instantiate(pref, _owner.transform.position, pref.transform.rotation, _owner.transform);
    }
    public virtual void RemoveEffect()
    {
        if (_effectInstance != null) { Object.Destroy(_effectInstance); }
    }

    //隠ぺい
    protected override void InitParam()
    {
        //何もしない
    }

    protected override List<IDamageable> CalcTarget()
    {
        return new() { _owner };
    }

    protected override bool IsCorrect()
    {
        return true;
    }

    protected override float CalcTruePower()
    {
        float addRatio = 1;
        foreach (var modifier in DamageCalcModifierList)
        {
            addRatio += modifier(this);//TODO 装備・書庫・キャラ能力の乗算系もmodifierに追加
        }
        var truePower = _damage * addRatio;//状態異常ダメージは最初に設定されたダメージに係数がかかる。PowerRatioもかからない。

        return truePower;
    }

    protected override void PlayAction(in float truePower, IDamageable damageable)
    {
        KeepCount--;
    }
}
public class BurnEffectBehaviour : StatusEffectBehaviour
{
    protected override string EFFECT_PREFAB_ADDRESSABLE_PATH => InGameConst.AdrPath.Enemy.BURN_PREFAB;
    public override StatusEffectType EffectType => StatusEffectType.Burn;
    public BurnEffectBehaviour(Enemy owner, float damage, int keepCount) : base(owner, damage, keepCount) { }
    protected override void PlayAction(in float truePower, IDamageable damageable)
    {
        base.PlayAction(truePower, damageable);

        _owner.Damage((int)truePower, ElementType.Fire, null);
    }
}
public class FreezeEffectBehaviour : StatusEffectBehaviour
{
    protected override string EFFECT_PREFAB_ADDRESSABLE_PATH => InGameConst.AdrPath.Enemy.FREEZE_PREFAB;
    public override StatusEffectType EffectType => StatusEffectType.Freeze;
    public FreezeEffectBehaviour(Enemy owner, float damage, int keepCount) : base(owner, damage, keepCount) { }
    protected override void PlayAction(in float truePower, IDamageable damageable)
    {
        //FREEZEである事が重要なので挙動は特にない
        base.PlayAction(truePower, damageable);
    }

    public override void CreateEffect()
    {
        base.CreateEffect();

        _owner.Animator.SetBool("Ice", true);
    }
    public override void RemoveEffect()
    {
        base.RemoveEffect();

        _owner.Animator.SetBool("Ice", false);
    }
}
//-----------------------------------------------------------------------

//-----------------------------------------------------------------------
/// <summary>
/// コンポ系スペル
/// </summary>
public abstract class ComboSpellBaseBehaviour : SpellBaseBehaviour
{
    protected abstract string EFFECT_ADDRESSABLE_PATH { get; }
    protected abstract int RequireComboCount { get; }

    //RequireComboCount*ComboCountRatioが最終的な要求コンボ数になる
    public float ComboCountRatio { get; set; } = 1;

    protected override float CalcTruePower()
    {
        ComboCountRatio = 1;
        return base.CalcTruePower();
    }
    protected override void InitParam()
    {
        base.InitParam();

        //GameControllerのComboCallBackに実行を紐づける
        GameController.Instance.ComboCallBack += () =>
        {
            base.TryPlay();
        };
    }

    public override sealed bool TryPlay()
    {
        //任意発動はせずComboCallBackに任せる
        return false;
    }

    protected override sealed bool IsCorrect()
    {
        var trueRequire = RequireComboCount * ComboCountRatio;
        if (trueRequire <= 1) { trueRequire = 1; }

        //現在コンボが、要求コンボの倍数ならtrue
        return GameController.Instance.ComboCount % trueRequire == 0;
    }
}
public class FireRainComboSpellBehaviour : ComboSpellBaseBehaviour
{//ランダムなX体に炎ダメージを与え、Yターンにわたり火傷を付与する。
    protected override string EFFECT_ADDRESSABLE_PATH => AdrPath.Bullet.EFF_FIRE;
    protected override int SkillID => (int)SkillFactory.ClassType.FireRainComboGetSkill;
    protected override int RequireComboCount => 40;

    protected override float PowerRatio => 2;

    protected override List<IDamageable> CalcTarget()
    {
        int X = int.Parse(MySkillData.SkillDescriptionFirstValue);
        var targetList = GameController.Instance.GetAliveEnemies().Shuffle().Take(X).Cast<IDamageable>();
        return targetList.ToList();
    }

    protected override void PlayAction(in float truePower, IDamageable damageable)
    {
        if (damageable is Enemy enemy)
        {
            int Y = int.Parse(MySkillData.SkillDescriptionSecondValue);
            enemy.SetStatusEffect(new BurnEffectBehaviour(enemy, truePower, Y));

            ParticlePoolManager.Instance.Play(EFFECT_ADDRESSABLE_PATH, enemy.transform.position);
        }

        damageable.Damage((int)truePower, ElemType, null);
    }
}
public class IceRainComboSpellBehaviour : ComboSpellBaseBehaviour
{//ランダムなX体に氷ダメージを与え、Yの確率で凍結させる
    protected override string EFFECT_ADDRESSABLE_PATH => AdrPath.Bullet.EFF_ICE;
    protected override int SkillID => (int)SkillFactory.ClassType.IceRainComboGetSkill;
    protected override int RequireComboCount => 40;

    protected override float PowerRatio => 2;

    public int AddFreezeChanceValue = 0;

    protected override float CalcTruePower()
    {
        AddFreezeChanceValue = 0;
        return base.CalcTruePower();
    }

    protected override List<IDamageable> CalcTarget()
    {
        int X = int.Parse(MySkillData.SkillDescriptionFirstValue);
        var targetList = GameController.Instance.GetAliveEnemies().Shuffle().Take(X).Cast<IDamageable>();
        return targetList.ToList();
    }

    protected override void PlayAction(in float truePower, IDamageable damageable)
    {
        if (damageable is Enemy enemy)
        {
            int Y = int.Parse(MySkillData.SkillDescriptionSecondValue);
            var rand = new System.Random();
            var val = rand.Next(1, 101);//1-100%
            if (val <= Y + AddFreezeChanceValue)
            {
                enemy.SetStatusEffect(new FreezeEffectBehaviour(enemy, truePower, 1));
            }

            ParticlePoolManager.Instance.Play(EFFECT_ADDRESSABLE_PATH, enemy.transform.position);

            damageable.Damage((int)truePower, ElemType, null);
        }
    }
}
public class ThunderRainComboSpellBehaviour : ComboSpellBaseBehaviour
{//ランダムなX体と、その周囲Y体に雷ダメージを与える

    protected override string EFFECT_ADDRESSABLE_PATH => AdrPath.Bullet.EFF_THUNDER;
    protected override int SkillID => (int)SkillFactory.ClassType.ThunderRainComboGetSkill;
    protected override int RequireComboCount => 40;

    protected override float PowerRatio => 2;

    public int ChainCount = 0;

    protected override float CalcTruePower()
    {
        ChainCount = 0;
        return base.CalcTruePower();
    }

    protected override List<IDamageable> CalcTarget()
    {
        int X = int.Parse(MySkillData.SkillDescriptionFirstValue);
        var targetList = GameController.Instance.GetAliveEnemies().Shuffle().Take(X).Cast<IDamageable>();
        return targetList.ToList();
    }

    protected override void PlayAction(in float truePower, IDamageable damageable)
    {
        if (damageable is Enemy enemy)
        {
            //本体へダメージ
            ParticlePoolManager.Instance.Play(EFFECT_ADDRESSABLE_PATH, enemy.transform.position);
            enemy.Damage((int)truePower, ElemType, null);

            //周囲8マスに居る敵からランダムにY体へ連鎖ダメージ
            int Y = int.Parse(MySkillData.SkillDescriptionSecondValue);
            ChainCount += Y;//基本は 0 + Y になるが、modifierで加算されている場合はさらに増加する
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
public class FrontAttackComboSpellBehaviour : ComboSpellBaseBehaviour
{//一番近い敵に攻撃

    protected override string EFFECT_ADDRESSABLE_PATH => AdrPath.Bullet.EFF_NORMAL;
    protected override int SkillID => (int)SkillFactory.ClassType.FrontAttackComboGetSkill;
    protected override int RequireComboCount => 40;

    protected override float PowerRatio => 5;

    protected override List<IDamageable> CalcTarget()
    {
        var target = GameController.Instance.GetAliveEnemies().OrderBy(x => x.MyTargetPoint.ColumnNumber).FirstOrDefault();
        return new List<IDamageable>() { target };
    }

    protected override void PlayAction(in float truePower, IDamageable damageable)
    {
        if (damageable is Enemy enemy)
        {
            ParticlePoolManager.Instance.Play(EFFECT_ADDRESSABLE_PATH, enemy.transform.position);
        }
        damageable.Damage((int)truePower, ElemType, null);
    }
}
public class BehindAttackComboSpellBehaviour : ComboSpellBaseBehaviour
{//一番遠い敵に攻撃
    protected override string EFFECT_ADDRESSABLE_PATH => AdrPath.Bullet.EFF_NORMAL;
    protected override int SkillID => (int)SkillFactory.ClassType.BehindAttackComboGetSkill;
    protected override int RequireComboCount => 40;

    protected override float PowerRatio => 5;

    protected override List<IDamageable> CalcTarget()
    {
        var target = GameController.Instance.GetAliveEnemies().OrderByDescending(x => x.MyTargetPoint.ColumnNumber).FirstOrDefault();
        return new List<IDamageable>() { target };
    }

    protected override void PlayAction(in float truePower, IDamageable damageable)
    {
        if (damageable is Enemy enemy)
        {
            ParticlePoolManager.Instance.Play(EFFECT_ADDRESSABLE_PATH, enemy.transform.position);
        }
        damageable.Damage((int)truePower, ElemType, null);
    }
}
//-----------------------------------------------------------------------
