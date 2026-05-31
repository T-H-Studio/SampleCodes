using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class SkillManager
{
    private HashSet<BulletBaseBehaviour> _havingBulletList;
    private HashSet<SpellBaseBehaviour> _havingSpellList;

    private readonly HashSet<ISkillData> _havingSkillList = new();

    public SkillManager(HashSet<BulletBaseBehaviour> havingBulletList, HashSet<SpellBaseBehaviour> havingSpellList)
    {
        _havingBulletList = havingBulletList;
        _havingSpellList = havingSpellList;
    }

    public void AddHavingSkill(int skillID)
    {
        if (Enum.IsDefined(typeof(SkillFactory.ClassType), skillID))
        {
            SkillFactory.ClassType type = (SkillFactory.ClassType)skillID;

            var skill = SkillFactory.Create(type, ref _havingBulletList, ref _havingSpellList);
            _havingSkillList.Add(skill);
        }
        else
        {
            // 定義されていない場合の処理
            Debug.LogError("定義されていないIDのスキルを追加しようとしています ID:" + skillID);
            return;
        }
    }

    public void SkillAffect()
    {
        //スキルは毎回全スキルをかけ直すのでかける前に対象の変動状態を全てクリアする
        _havingBulletList.ForEach(bullet => bullet.RefreshParam());
        _havingSpellList.ForEach(spell => spell.RefreshParam());
        var enemies = GameController.Instance.GetAliveEnemies();
        enemies.ForEach(enemy => enemy.RefreshStatusEffectAffect());

        //スキル反映
        var sortedList = _havingSkillList.OrderByDescending(x => x.Priority);
        sortedList.ForEach(skill => skill.Affect());
    }

    public bool IsHavingAndDontDuplicate(int skillID)
    {
        return _havingSkillList.Any(s => s.MySkillData.Id == skillID && s.MySkillData.SkillDontDuplicate == true);
    }

    public IEnumerable<SkillMasterData> GetSkillList()
    {
        return _havingSkillList.Select(x => x.MySkillData);
    }
}
