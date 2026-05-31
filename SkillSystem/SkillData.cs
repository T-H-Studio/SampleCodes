using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using UnityEngine;

//Factoryタイプ実装を試す(クラス隠ぺい)

public interface ISkillData
{
    int Priority { get; }
    SkillMasterData MySkillData { get; }

    /// <summary>
    /// スキルを発動する。
    /// </summary>
    void Affect();
}
public class SkillFactory
{
    //新しいスキルを追加したら、そのスキルのクラス名を"一言一句違わずに"追加する(リフレクションで取得するため)
    public enum ClassType
    {
        NULL = -1,
        FireBulletGetSkill = 1,//ファイアエナジー
        ThunderBulletGetSkill,//サンダーエナジー
        IceBulletGetSkill,//アイスエナジー
        TwistBulletGetSkill,//ツイストエナジー
        LightBulletGetSkill,//ライトエナジー
        DarkBulletGetSkill,//ブラックエナジー
        NinjaBulletGetSkill,//ニンジャエナジー
        ShortBulletGetSkill,//ショートエナジー
        LongBulletGetSkill,//ロングエナジー
        FireRainComboGetSkill,//火の雨
        IceRainComboGetSkill,//氷霜
        ThunderRainComboGetSkill,//落雷
        FrontAttackComboGetSkill,//正面奇襲
        BehindAttackComboGetSkill,//背面襲撃
        ReduceComboRequireSkill,//小よく大を制す
        ComboMultiCastSkill,//エフェクト2倍
        FireBulletBurnAddSkill,//炎の爆破
        IceBulletBreakFreezeSkill,//コールドハート
        FireMasterSkill,//炎マスター
        IceMasterSkill,//氷マスター
        ThunderMasterSkill,//雷マスター
        LightMasterSkill,//光マスター
        DarkMasterSkill,//闇マスター
        BasePowerUpGetSkill,//攻撃増加
        SpecialBulletComboRiseSkill,//スペシャルコンボ
        SpecialBulletDamageUpSkill,//スペシャルボール強化
        NormalBulletDamageUpSkill,//ノーマルボール強化
        MaxHpUpGetSkill,//HP増加
        MaxHpKeepUpSkill,//ストロング
    }

    private static readonly Dictionary<string, Func<SkillBase>> _constructorCache = new();

    public static ISkillData Create(ClassType classType, ref HashSet<BulletBaseBehaviour> bulletList, ref HashSet<SpellBaseBehaviour> spellList)
    {
        var name = classType.ToString();
        if (_constructorCache.TryGetValue(name, out var constructor) == false)
        {
            var type = typeof(SkillFactory).GetNestedType(name, BindingFlags.NonPublic);
            // Expression Treeを使って、高速な生成関数を動的にビルドしてキャッシュ
            constructor = Expression.Lambda<Func<SkillBase>>(Expression.New(type)).Compile();
            _constructorCache[name] = constructor;
        }
        var skill = constructor();
        skill.InitParam((int)classType, ref bulletList, ref spellList);

        return skill;
    }

    private abstract class SkillBase : ISkillData
    {
        protected abstract bool IsOneShotSkill { get; }
        private bool OneShotFlag;

        protected HashSet<BulletBaseBehaviour> BulletList;
        protected HashSet<SpellBaseBehaviour> SpellList;

        /// <summary>
        /// 実行優先度。0が最も低いとする。
        /// </summary>
        public virtual int Priority { get; } = InGameConst.Param.Skill.Priority.NORMALTYPE_PRIORITY;

        public SkillMasterData MySkillData { get; protected set; }

        protected int ParamX { get; private set; }
        protected int ParamY { get; private set; }

        /// <summary>
        /// 初期化。参照を取って、いつでもリストの状況が分かるようにする。
        /// </summary>
        public void InitParam(int skillID, ref HashSet<BulletBaseBehaviour> refBulletList, ref HashSet<SpellBaseBehaviour> refSpellList)
        {
            MySkillData = SkillMasterManager.Instance.GetSkill(skillID);
            BulletList = refBulletList;
            SpellList = refSpellList;

            if (int.TryParse(MySkillData.SkillDescriptionFirstValue, out var X)) { ParamX = X; }
            if (int.TryParse(MySkillData.SkillDescriptionSecondValue, out var Y)) { ParamY = Y; }
        }

        public void Affect()
        {
            if (IsOneShotSkill == true)
            {
                if (OneShotFlag == false)
                {
                    AffectAction();
                    OneShotFlag = true;
                }
            }
            else
            {
                AffectAction();
            }
        }


        /// <summary>
        /// スキルの実行内容を書く
        /// </summary>
        protected abstract void AffectAction();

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

    ////-----------------------------------------------------------------------
    /// <summary>
    /// バレット取得系スキル
    /// </summary>
    private abstract class BulletGetSkillBase : SkillBase
    {
        public override int Priority => InGameConst.Param.Skill.Priority.GETTYPE_PRIORITY;
        protected override bool IsOneShotSkill => true;

        protected abstract BulletBaseBehaviour MyBehaviour { get; }

        protected override void AffectAction()
        {
            BulletList.Add(MyBehaviour);
        }
    }
    private class FireBulletGetSkill : BulletGetSkillBase
    {
        protected override BulletBaseBehaviour MyBehaviour => new FireBulletBehaviour();
    }
    private class ThunderBulletGetSkill : BulletGetSkillBase
    {
        protected override BulletBaseBehaviour MyBehaviour => new ThunderBulletBehaviour();
    }
    private class IceBulletGetSkill : BulletGetSkillBase
    {
        protected override BulletBaseBehaviour MyBehaviour => new IceBulletBehaviour();
    }
    private class TwistBulletGetSkill : BulletGetSkillBase
    {
        protected override BulletBaseBehaviour MyBehaviour => new TwistBulletBehaviour();
    }
    private class LightBulletGetSkill : BulletGetSkillBase
    {
        protected override BulletBaseBehaviour MyBehaviour => new LightBulletBehaviour();
    }
    private class DarkBulletGetSkill : BulletGetSkillBase
    {
        protected override BulletBaseBehaviour MyBehaviour => new DarkBulletBehaviour();
    }
    private class NinjaBulletGetSkill : BulletGetSkillBase
    {
        protected override BulletBaseBehaviour MyBehaviour => new NinjaBulletBehaviour();
    }
    private class ShortBulletGetSkill : BulletGetSkillBase
    {
        protected override BulletBaseBehaviour MyBehaviour => new ShortBulletBehaviour();
    }
    private class LongBulletGetSkill : BulletGetSkillBase
    {
        protected override BulletBaseBehaviour MyBehaviour => new LongBulletBehaviour();
    }
    //-----------------------------------------------------------------------

    //-----------------------------------------------------------------------
    /// <summary>
    /// スペル取得系スキル
    /// </summary>
    private abstract class SpellGetSkillBase : SkillBase
    {
        public override sealed int Priority => InGameConst.Param.Skill.Priority.GETTYPE_PRIORITY;
        protected override sealed bool IsOneShotSkill => true;
        protected abstract SpellBaseBehaviour MyBehaviour { get; }
        protected override sealed void AffectAction()
        {
            SpellList.Add(MyBehaviour);
        }
    }
    private class FireRainComboGetSkill : SpellGetSkillBase
    {
        protected override SpellBaseBehaviour MyBehaviour => new FireRainComboSpellBehaviour();
    }
    private class IceRainComboGetSkill : SpellGetSkillBase
    {
        protected override SpellBaseBehaviour MyBehaviour => new IceRainComboSpellBehaviour();
    }
    private class ThunderRainComboGetSkill : SpellGetSkillBase
    {
        protected override SpellBaseBehaviour MyBehaviour => new ThunderRainComboSpellBehaviour();
    }
    private class FrontAttackComboGetSkill : SpellGetSkillBase
    {
        protected override SpellBaseBehaviour MyBehaviour => new FrontAttackComboSpellBehaviour();
    }
    private class BehindAttackComboGetSkill : SpellGetSkillBase
    {
        protected override SpellBaseBehaviour MyBehaviour => new BehindAttackComboSpellBehaviour();
    }
    private class BasePowerUpGetSkill : SkillBase
    {//攻撃力が基礎攻撃力のX%上昇する。
        public override sealed int Priority => InGameConst.Param.Skill.Priority.GETTYPE_PRIORITY;
        protected override sealed bool IsOneShotSkill => true;
        protected override sealed void AffectAction()
        {
            //TODO　のちのちPlayer.AttackPowerではなくPlayer.BasePowerみたいなのを参照したい
            var addPower = GameController.Instance.Player.AttackPower * (ParamX / 100f);

            GameController.Instance.Player.AttackPower += (int)addPower;
        }
    }
    private class MaxHpUpGetSkill : SkillBase
    {//最大HPが基礎HPのX%上昇する。
        public override sealed int Priority => InGameConst.Param.Skill.Priority.GETTYPE_PRIORITY;
        protected override sealed bool IsOneShotSkill => true;
        protected override sealed void AffectAction()
        {
            //TODO　のちのちPlayer.MaxHpではなくPlayer.BaseMaxHpみたいなのを参照したい
            var maxHp = GameController.Instance.Player.MAX_HP.Value;
            var addHp = maxHp * (ParamX / 100f);

            GameController.Instance.Player.MAX_HP.Value = (int)(maxHp + addHp);
        }
    }
    //-----------------------------------------------------------------------

    //-----------------------------------------------------------------------
    /// <summary>
    /// 常在スキル
    /// </summary>
    private class ReduceComboRequireSkill : SkillBase
    {//コンボスキルに必要なコンボ数がX%少なくなる。
        protected override bool IsOneShotSkill => false;

        protected override void AffectAction()
        {
            //コンボスペル全てに付与
            var comboSpells = SpellList.Where(x => x is ComboSpellBaseBehaviour);
            foreach (var spell in comboSpells)
            {
                spell.AddDamageCalcModifier(Mod);
            }

            float Mod(SpellBaseBehaviour behaviour)
            {
                if (behaviour is ComboSpellBaseBehaviour combBef)
                {
                    combBef.ComboCountRatio -= ParamX / 100f;//係数なので 割る100
                }

                return 0;//addPowerには関与しない
            }
        }
    }
    private class ComboMultiCastSkill : SkillBase
    {//X%の確率でコンボスペルが+1回発動する。
        protected override bool IsOneShotSkill => false;

        protected override void AffectAction()
        {
            //コンボスペル全てに付与
            var comboSpells = SpellList.Where(x => x is ComboSpellBaseBehaviour);
            foreach (var spell in comboSpells)
            {
                spell.AddDamageCalcModifier(Mod);
            }

            float Mod(SpellBaseBehaviour behaviour)
            {
                if (behaviour is ComboSpellBaseBehaviour combBef)
                {
                    var rand = new System.Random();
                    var val = rand.Next(1, 101);//1-100%
                    if (val <= ParamX)
                    {
                        combBef.MultiCastCount += 1;
                    }
                }

                return 0;//addPowerには関与しない
            }
        }
    }
    private class FireBulletBurnAddSkill : SkillBase
    {//ファイアエナジーが火傷をX回与えるようになる。
        protected override bool IsOneShotSkill => false;

        protected override void AffectAction()
        {
            //ファイアエナジー全てに付与
            var bullets = BulletList.OfType<FireBulletBehaviour>();
            foreach (var bullet in bullets)
            {
                bullet.AddActionModifier(Mod);
            }

            void Mod(BulletBaseBehaviour behaviour, float truePower, IDamageable damageable)
            {
                if (damageable is Enemy enemy)
                {
                    var burnKeepTurn = int.Parse(behaviour.MySkillData.SkillDescriptionFirstValue);
                    for (int i = 0; i < ParamX - 1; i++)//1回はファイアエナジー自身が火傷付与しているのでXから-1
                    {
                        enemy.SetStatusEffect(new BurnEffectBehaviour(enemy, truePower, burnKeepTurn));
                    }
                }
            }
        }
    }
    private class IceBulletBreakFreezeSkill : SkillBase
    {//アイスエナジーで凍結した敵を攻撃するとダメージがX倍になる。
        protected override bool IsOneShotSkill => false;

        protected override void AffectAction()
        {
            //アイスエナジー全てに付与
            var bullets = BulletList.OfType<IceBulletBehaviour>();
            foreach (var bullet in bullets)
            {
                bullet.AddDamageCalcOnCollisionModifier(Mod);
            }

            float Mod(Bullet owner, Collision targetCollision)
            {
                float addRatio = 0;
                if (targetCollision.gameObject.TryGetComponent<Enemy>(out var enemy))
                {
                    if (enemy.IsExistStatusEffect(StatusEffectType.Freeze))
                    {
                        addRatio += ParamX;
                    }
                }

                return addRatio;
            }
        }
    }
    private class FireMasterSkill : SkillBase
    {//炎ダメージがX%増加し、火傷が周囲Yマスに延焼する。
        protected override bool IsOneShotSkill => false;

        protected override void AffectAction()
        {
            var bullets = BulletList.Where(x => x.ElemType == ElementType.Fire);
            var spells = SpellList.Where(x => x.ElemType == ElementType.Fire);

            //敵の既存の火傷状態異常にもダメージが乗る
            var enemies = GameController.Instance.GetAliveEnemies().Where(x => x.IsExistStatusEffect(StatusEffectType.Burn));

            foreach (var bullet in bullets)
            {
                bullet.AddDamageCalcModifier(BulletDamageCalcMod);
                bullet.AddActionModifier(BulletBurnSpreadActionMod);
            }
            foreach (var spell in spells)
            {
                spell.AddDamageCalcModifier(SpellDamageCalcMod);
                spell.AddActionModifier(SpellBurnSpreadActionMod);
            }
            foreach (var enemy in enemies)
            {
                var effs = enemy.PickStatusEffects(StatusEffectType.Burn);
                effs.ForEach(x => x.AddDamageCalcModifier(SpellDamageCalcMod));
            }

            float BulletDamageCalcMod(BulletBaseBehaviour behaviour)
            {
                return ParamX / 100f;//係数なので割る100
            }
            float SpellDamageCalcMod(SpellBaseBehaviour behaviour)
            {
                return ParamX / 100f;//係数なので割る100
            }
            void BulletBurnSpreadActionMod(BulletBaseBehaviour behaviour, float truePower, IDamageable damageable)
            {
                var burnKeepTurn = 2;//参照元が見当たらない時は仮で2ターン
                if (behaviour.MySkillData.Id == (int)ClassType.FireBulletGetSkill)
                {
                    burnKeepTurn = int.Parse(behaviour.MySkillData.SkillDescriptionFirstValue);
                }
                ActionMod(burnKeepTurn, truePower, damageable);
            }
            void SpellBurnSpreadActionMod(SpellBaseBehaviour behaviour, float truePower, IDamageable damageable)
            {
                var burnKeepTurn = 2;//参照元が見当たらない時は仮で2ターン
                if (behaviour.MySkillData.Id == (int)ClassType.FireRainComboGetSkill)
                {
                    burnKeepTurn = int.Parse(behaviour.MySkillData.SkillDescriptionSecondValue);
                }
                ActionMod(burnKeepTurn, truePower, damageable);
            }
            void ActionMod(int burnKeepTurn, float truePower, IDamageable damageable)
            {
                if (damageable is Enemy enemy)
                {
                    var targets = enemy.MyTargetPoint.Surrounding8Points.Where(x => x != null && x.InUseGameObject != null)
                                                                        .Select(x => x.InUseGameObject.GetComponent<Enemy>())
                                                                        .Where(enemy => enemy != null && enemy.IsDead == false)
                                                                        .Take(ParamY);
                    targets.ForEach(x => x.SetStatusEffect(new BurnEffectBehaviour(x, truePower, burnKeepTurn)));
                }
            }
        }
    }
    private class IceMasterSkill : SkillBase
    {//氷ダメージがX%増加し、凍結確率がY%増加する。
        protected override bool IsOneShotSkill => false;

        protected override void AffectAction()
        {
            var bullets = BulletList.Where(x => x.ElemType == ElementType.Ice);
            var spells = SpellList.Where(x => x.ElemType == ElementType.Ice);

            foreach (var bullet in bullets)
            {
                bullet.AddDamageCalcModifier(BulletDamageCalcMod);
            }
            foreach (var spell in spells)
            {
                spell.AddDamageCalcModifier(SpellDamageCalcMod);
            }

            float BulletDamageCalcMod(BulletBaseBehaviour behaviour)
            {
                if (behaviour is IceBulletBehaviour ice)
                {
                    ice.AddFreezeChanceValue += ParamY;
                }

                return ParamX / 100f;//係数なので割る100
            }
            float SpellDamageCalcMod(SpellBaseBehaviour behaviour)
            {
                if (behaviour is IceRainComboSpellBehaviour ice)
                {
                    ice.AddFreezeChanceValue += ParamY;
                }

                return ParamX / 100f;//係数なので割る100
            }
        }
    }
    private class ThunderMasterSkill : SkillBase
    {//雷ダメージがX%増加し、感電対象がY体になる。
        protected override bool IsOneShotSkill => false;

        protected override void AffectAction()
        {
            var bullets = BulletList.Where(x => x.ElemType == ElementType.Thunder);
            var spells = SpellList.Where(x => x.ElemType == ElementType.Thunder);

            foreach (var bullet in bullets)
            {
                bullet.AddDamageCalcModifier(BulletDamageCalcMod);
            }
            foreach (var spell in spells)
            {
                spell.AddDamageCalcModifier(SpellDamageCalcMod);
            }

            float BulletDamageCalcMod(BulletBaseBehaviour behaviour)
            {
                if (behaviour is ThunderBulletBehaviour thunder)
                {
                    thunder.ChainCount = ParamY;//固定値変化らしい?
                }

                return ParamX / 100f;//係数なので割る100
            }
            float SpellDamageCalcMod(SpellBaseBehaviour behaviour)
            {
                if (behaviour is ThunderRainComboSpellBehaviour thunder)
                {
                    thunder.ChainCount = ParamY;//固定値変化らしい?
                }

                return ParamX / 100f;//係数なので割る100
            }
        }
    }
    private class LightMasterSkill : SkillBase
    {//光ダメージがX%増加
        protected override bool IsOneShotSkill => false;

        protected override void AffectAction()
        {
            var bullets = BulletList.Where(x => x.ElemType == ElementType.Light);
            var spells = SpellList.Where(x => x.ElemType == ElementType.Light);

            foreach (var bullet in bullets)
            {
                bullet.AddDamageCalcModifier(BulletDamageCalcMod);
            }
            foreach (var spell in spells)
            {
                spell.AddDamageCalcModifier(SpellDamageCalcMod);
            }

            float BulletDamageCalcMod(BulletBaseBehaviour behaviour)
            {
                return ParamX / 100f;//係数なので割る100
            }
            float SpellDamageCalcMod(SpellBaseBehaviour behaviour)
            {
                return ParamX / 100f;//係数なので割る100
            }
        }
    }
    private class DarkMasterSkill : SkillBase
    {//闇ダメージがX%増加
        protected override bool IsOneShotSkill => false;

        protected override void AffectAction()
        {
            var bullets = BulletList.Where(x => x.ElemType == ElementType.Dark);
            var spells = SpellList.Where(x => x.ElemType == ElementType.Dark);

            foreach (var bullet in bullets)
            {
                bullet.AddDamageCalcModifier(BulletDamageCalcMod);
            }
            foreach (var spell in spells)
            {
                spell.AddDamageCalcModifier(SpellDamageCalcMod);
            }

            float BulletDamageCalcMod(BulletBaseBehaviour behaviour)
            {
                return ParamX / 100f;//係数なので割る100
            }
            float SpellDamageCalcMod(SpellBaseBehaviour behaviour)
            {
                return ParamX / 100f;//係数なので割る100
            }
        }
    }
    private class SpecialBulletComboRiseSkill : SkillBase
    {//スペシャルエナジーのコンボ増加がX倍になる。
        protected override bool IsOneShotSkill => false;

        protected override void AffectAction()
        {
            //スペシャルエナジー全てに付与
            var bullets = BulletList.Where(x => x.BulletType != BulletBaseBehaviour.TypeEnum.Normal);
            foreach (var bullet in bullets)
            {
                bullet.AddActionModifier(Mod);
            }

            void Mod(BulletBaseBehaviour behaviour, float truePower, IDamageable damageable)
            {
                //分裂ボールにもX倍が適用されるとやばいのでカット(LightBullet経由でCopyModifierされる)
                if (damageable is Enemy enemy && behaviour is not LightSpreadBulletBehaviour)
                {
                    for (int i = 0; i < ParamX - 1; i++)
                    {
                        GameController.Instance.AddCombo();
                    }
                }
            }
        }
    }
    private class SpecialBulletDamageUpSkill : SkillBase
    {//スペシャルエナジーのダメージがX%増加する。
        protected override bool IsOneShotSkill => false;

        protected override void AffectAction()
        {
            //スペシャルエナジー全てに付与
            var bullets = BulletList.Where(x => x.BulletType != BulletBaseBehaviour.TypeEnum.Normal);
            foreach (var bullet in bullets)
            {
                bullet.AddDamageCalcModifier(Mod);
            }

            float Mod(BulletBaseBehaviour behaviour)
            {
                return ParamX / 100f;//係数なので割る100
            }
        }
    }
    private class NormalBulletDamageUpSkill : SkillBase
    {//ノーマルボールのダメージがX%増加する。
        protected override bool IsOneShotSkill => false;

        protected override void AffectAction()
        {
            //ノーマルエナジー全てに付与
            var bullets = BulletList.Where(x => x.BulletType == BulletBaseBehaviour.TypeEnum.Normal);
            foreach (var bullet in bullets)
            {
                bullet.AddDamageCalcModifier(Mod);
            }

            float Mod(BulletBaseBehaviour behaviour)
            {
                return ParamX / 100f;//係数なので割る100
            }
        }
    }
    private class MaxHpKeepUpSkill : SkillBase
    {//Xターン毎に最大HPが基礎HPのY%上昇する。
        protected override bool IsOneShotSkill => false;

        protected override void AffectAction()
        {
            if (GameController.Instance.GetLevel() % ParamX == 0)
            {
                //TODO　のちのちPlayer.MaxHpではなくPlayer.BaseMaxHpみたいなのを参照したい
                var maxHp = GameController.Instance.Player.MAX_HP.Value;
                var addHp = maxHp * (ParamY / 100f);

                GameController.Instance.Player.MAX_HP.Value = (int)(maxHp + addHp);
            }
        }
    }

}
