using System.Collections.Generic;

public abstract class DamageAffectBehaviour<T>
    where T : DamageAffectBehaviour<T>
{
    public delegate float DamageCalcModifierCallBack(T behaviour);
    public delegate void ActionModifierCallBack(T behaviour, float truePower, IDamageable damageable);

    /// <summary>
    /// ここに設定したIDを元にMasterDataを自動でGetしてくる
    /// </summary>
    protected abstract int SkillID { get; }
    public SkillMasterData MySkillData { get; protected set; }

    /// <summary>
    /// 攻撃力乗算係数
    /// </summary>
    protected abstract float PowerRatio { get; }
    public float AddPowerRatio { get; set; }

    /// <summary>
    /// 攻撃時にダメージを追加計算する関数のリスト
    /// </summary>
    protected readonly List<DamageCalcModifierCallBack> DamageCalcModifierList = new();

    /// <summary>
    /// 攻撃時に挙動を追加する関数のリスト
    /// </summary>
    protected readonly List<ActionModifierCallBack> ActionModifierList = new();

    public ElementType ElemType { get { return MySkillData != null ? MySkillData.SkillElement : ElementType.None; } }

    /// <summary>
    /// 初期化
    /// </summary>
    public DamageAffectBehaviour()
    {
        InitParam();
        RefreshParam();
    }

    protected virtual void InitParam()
    {
        MySkillData = SkillMasterManager.Instance.GetSkill(SkillID);
    }

    public virtual void RefreshParam()
    {
        AddPowerRatio = 0;

        DamageCalcModifierList.Clear();
        ActionModifierList.Clear();
    }

    /// <summary>
    /// 攻撃力に乗算補正を外部から掛けたいときはここに関数を追加する
    /// Behaviourのパラメータ調整を外部からする時もここ
    /// </summary>
    /// <param name="func">戻り値のfloatは係数なので100%増加なら1.0f</param>
    public void AddDamageCalcModifier(DamageCalcModifierCallBack func)
    {
        DamageCalcModifierList.Add(func);
    }

    /// <summary>
    /// 攻撃に挙動の追加をしたいときはここに関数を追加する
    /// </summary>
    public void AddActionModifier(ActionModifierCallBack func)
    {
        ActionModifierList.Add(func);
    }

    /// <summary>
    /// スペル生成スキル・弾の自己複製などのようなクラス内からのBehaviour動的生成時、バフを引き継ぐために登録関数をコピーする
    /// </summary>
    public virtual void CopyModifier(T target)
    {
        target.DamageCalcModifierList.Clear();
        foreach (var func in DamageCalcModifierList)
        {
            target.AddDamageCalcModifier(func);
        }

        target.ActionModifierList.Clear();
        foreach (var func in ActionModifierList)
        {
            target.AddActionModifier(func);
        }
    }

    //↓封印(sealed)しておけばoverrideが見やすいかも
    public override sealed bool Equals(object obj)
    {
        return base.Equals(obj);
    }
    public override sealed int GetHashCode()
    {
        return base.GetHashCode();
    }
    public override sealed string ToString()
    {
        return base.ToString();
    }
}
