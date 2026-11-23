using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Statistiques finales d'un personnage (base + croissance + équipement + compétences).</summary>
public struct CharacterStats
{
    public float maxHp, maxTp, attack, defense, speed;
    public SkillBonuses bonuses;

    /// <summary>Multiplicateur de dégâts infligés (ATK 100 = x1, puis bonus en %).</summary>
    public float AttackMul { get { return Mathf.Max(0.1f, attack / 100f) * bonuses.AttackMul; } }
    /// <summary>Multiplicateur de dégâts reçus (DEF 0 = x1, DEF 100 = x0,5).</summary>
    public float DamageTakenMul { get { return 100f / (100f + Mathf.Max(0f, defense)); } }
    public float SpeedMul { get { return Mathf.Max(0.1f, speed / 100f) * bonuses.SpeedMul; } }
}

/// <summary>
/// Toute la logique du groupe, sans dépendre d'une scène : statistiques, équipement, compétences, expérience, inventaire, argent.
/// Pure C# (les bases de données sont injectées) : testable sans lancer le jeu. PartyManager l'héberge et la sauvegarde.
/// </summary>
public class PartyModel
{
    public const string PotionId = "potion";
    public const int SkillPointsPerLevel = 1;
    public const int StartGald = 150;
    public const int StartPotions = 3;

    public readonly PartyData Data;
    readonly CharacterDatabase chars;
    readonly ItemDatabase items;
    readonly SkillDatabase skills;

    /// <summary>Incrémenté à chaque modification : les acteurs en scène comparent cette valeur pour se mettre à jour.</summary>
    public int Version { get; private set; }

    /// <summary>(personnage, nouveau niveau) : un évènement par niveau gagné.</summary>
    public event Action<CharacterState, int> LevelUp;

    public PartyModel(PartyData data, CharacterDatabase chars, ItemDatabase items, SkillDatabase skills)
    {
        Data = data;
        this.chars = chars; this.items = items; this.skills = skills;
    }

    public ItemDatabase Items { get { return items; } }
    public SkillDatabase Skills { get { return skills; } }
    public CharacterDatabase Characters { get { return chars; } }

    public void Touch() { Version++; }

    // ------------------------------------------------------------------ nouvelle partie

    public static PartyData NewGame(CharacterDatabase chars)
    {
        var d = new PartyData();
        if (chars != null && chars.characters != null)
            foreach (var c in chars.characters)
                if (c != null && c.startsInParty && !string.IsNullOrEmpty(c.id)) d.members.Add(NewState(c));
        d.gald = StartGald;
        d.inventory.Add(new InventoryEntry { id = PotionId, count = StartPotions });
        return d;
    }

    static CharacterState NewState(CharacterData c)
    {
        int lvl = Mathf.Max(1, c.startLevel);
        return new CharacterState
        {
            id = c.id, level = lvl, skillPoints = (lvl - 1) * SkillPointsPerLevel,
            weapon = c.startWeapon, armor = c.startArmor, accessory = c.startAccessory
        };
    }

    // ------------------------------------------------------------------ accès

    public CharacterState State(string id)
    {
        foreach (var m in Data.members) if (m.id == id) return m;
        return null;
    }

    public CharacterData Character(string id) { return chars != null ? chars.Get(id) : null; }

    public CharacterState StateByOwner(ArteOwner owner)
    {
        var c = chars != null ? chars.ByOwner(owner) : null;
        return c != null ? State(c.id) : null;
    }

    public ArteOwner OwnerOf(CharacterState s)
    {
        var c = Character(s.id);
        return c != null ? c.owner : ArteOwner.Any;
    }

    public static int ExpToNext(int level) { return 40 + level * 30; }

    // ------------------------------------------------------------------ statistiques

    public CharacterStats Compute(CharacterState s) { return Compute(s, ItemType.Weapon, null, false); }

    /// <summary>Statistiques si 'slot' portait 'itemId' (null = vide) : sert à afficher les différences avant d'équiper.</summary>
    public CharacterStats Preview(CharacterState s, ItemType slot, string itemId) { return Compute(s, slot, itemId, true); }

    CharacterStats Compute(CharacterState s, ItemType overrideSlot, string overrideId, bool useOverride)
    {
        var c = Character(s.id);
        StatBlock flat = c != null ? c.StatsAtLevel(s.level) : new StatBlock(100f, 50f, 100f, 0f, 100f);
        var b = new SkillBonuses();

        for (int i = 0; i < 3; i++)
        {
            var slot = (ItemType)i;
            string itemId = (useOverride && slot == overrideSlot) ? overrideId : s.GetSlot(slot);
            var it = (items != null && !string.IsNullOrEmpty(itemId)) ? items.Get(itemId) : null;
            if (it == null) continue;
            flat = flat + it.stats;
            if (it.bonuses != null) foreach (var m in it.bonuses) b.Add(m);
        }
        if (skills != null) skills.Accumulate(s.skills, ref b);

        return new CharacterStats
        {
            maxHp = Mathf.Max(1f, flat.hp + b.maxHp),
            maxTp = Mathf.Max(0f, flat.tp + b.maxTp),
            attack = flat.atk,
            defense = flat.def + b.defense,
            speed = flat.spd,
            bonuses = b
        };
    }

    // ------------------------------------------------------------------ inventaire et argent

    public int Gald { get { return Data.gald; } }

    public void Earn(int amount) { if (amount <= 0) return; Data.gald += amount; Touch(); }

    public bool Spend(int amount)
    {
        if (amount < 0 || Data.gald < amount) return false;
        Data.gald -= amount; Touch();
        return true;
    }

    public int Count(string id)
    {
        foreach (var e in Data.inventory) if (e.id == id) return e.count;
        return 0;
    }

    public void Add(string id, int n = 1)
    {
        if (string.IsNullOrEmpty(id) || n <= 0) return;
        foreach (var e in Data.inventory) if (e.id == id) { e.count += n; Touch(); return; }
        Data.inventory.Add(new InventoryEntry { id = id, count = n });
        Touch();
    }

    public bool Remove(string id, int n = 1)
    {
        foreach (var e in Data.inventory)
        {
            if (e.id != id) continue;
            if (e.count < n) return false;
            e.count -= n;
            if (e.count <= 0) Data.inventory.Remove(e);
            Touch();
            return true;
        }
        return false;
    }

    // ------------------------------------------------------------------ équipement

    public bool CanEquip(CharacterState s, ItemData it, out string reason)
    {
        reason = null;
        if (it == null || !it.IsEquipment) { reason = "Ce n'est pas un équipement."; return false; }
        var c = Character(s.id);
        if (c != null && !it.CanBeUsedBy(c.owner)) { reason = "Ne convient pas à ce personnage."; return false; }
        if (s.level < it.requiredLevel) { reason = "Niveau " + it.requiredLevel + " requis."; return false; }
        return true;
    }

    /// <summary>Équipe un objet de l'inventaire ; l'ancien objet de l'emplacement retourne dans l'inventaire.</summary>
    public bool Equip(CharacterState s, string itemId, out string reason)
    {
        reason = null;
        var it = items != null ? items.Get(itemId) : null;
        if (it == null) { reason = "Objet inconnu."; return false; }
        if (!CanEquip(s, it, out reason)) return false;
        if (Count(itemId) <= 0) { reason = "Objet absent de l'inventaire."; return false; }

        Remove(itemId, 1);
        string old = s.GetSlot(it.type);
        if (!string.IsNullOrEmpty(old)) Add(old, 1);
        s.SetSlot(it.type, itemId);
        Touch();
        return true;
    }

    public bool Unequip(CharacterState s, ItemType slot)
    {
        string old = s.GetSlot(slot);
        if (string.IsNullOrEmpty(old)) return false;
        Add(old, 1);
        s.SetSlot(slot, null);
        Touch();
        return true;
    }

    // ------------------------------------------------------------------ compétences

    public bool CanLearn(CharacterState s, SkillData sk, out string reason)
    {
        reason = null;
        if (sk == null) { reason = "Compétence inconnue."; return false; }
        if (s.skills.Contains(sk.id)) { reason = "Déjà apprise."; return false; }
        var c = Character(s.id);
        if (c != null && !sk.AppliesTo(c.owner)) { reason = "Ne convient pas à ce personnage."; return false; }
        if (s.level < sk.unlockLevel) { reason = "Niveau " + sk.unlockLevel + " requis."; return false; }
        if (!string.IsNullOrEmpty(sk.requires) && !s.skills.Contains(sk.requires))
        {
            var req = skills != null ? skills.Get(sk.requires) : null;
            reason = "Requiert : " + (req != null ? req.displayName : sk.requires);
            return false;
        }
        if (s.skillPoints < sk.EffectiveCost) { reason = sk.EffectiveCost + " point(s) de compétence requis."; return false; }
        return true;
    }

    public bool LearnSkill(CharacterState s, SkillData sk, out string reason)
    {
        if (!CanLearn(s, sk, out reason)) return false;
        s.skillPoints -= sk.EffectiveCost;
        s.skills.Add(sk.id);
        Touch();
        return true;
    }

    /// <summary>Coût (en gald) pour réinitialiser les compétences d'un personnage.</summary>
    public int RespecCost(CharacterState s) { return 50 * Mathf.Max(1, s.level); }

    /// <summary>Oublie toutes les compétences et rend les points dépensés. Retourne le nombre de points rendus.</summary>
    public int RefundSkills(CharacterState s)
    {
        int refund = 0;
        foreach (var id in s.skills)
        {
            var sk = skills != null ? skills.Get(id) : null;
            refund += sk != null ? sk.EffectiveCost : 1;
        }
        s.skills.Clear();
        s.skillPoints += refund;
        Touch();
        return refund;
    }

    // ------------------------------------------------------------------ expérience

    /// <summary>Donne de l'expérience (bonus du personnage inclus). Retourne le nombre de niveaux gagnés ; 'gained' = expérience réellement reçue.</summary>
    public int AddExp(CharacterState s, int amount, out int gained)
    {
        gained = Mathf.RoundToInt(Mathf.Max(0, amount) * Compute(s).bonuses.ExpMul);
        s.exp += gained;
        int levels = 0;
        while (s.exp >= ExpToNext(s.level))
        {
            s.exp -= ExpToNext(s.level);
            s.level++;
            s.skillPoints += SkillPointsPerLevel;
            levels++;
            Touch();
            if (LevelUp != null) LevelUp(s, s.level);
        }
        Touch();
        return levels;
    }

    /// <summary>Distribue la même expérience à tout le groupe. Retourne l'expérience reçue par 'focusId' (le héros), et ses niveaux gagnés.</summary>
    public int AwardExp(int amount, string focusId, out int focusLevels)
    {
        int focusGained = amount;
        focusLevels = 0;
        foreach (var m in Data.members)
        {
            int gained;
            int lv = AddExp(m, amount, out gained);
            if (m.id == focusId) { focusGained = gained; focusLevels = lv; }
        }
        return focusGained;
    }
}
