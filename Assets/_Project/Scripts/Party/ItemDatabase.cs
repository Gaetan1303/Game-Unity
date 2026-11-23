using System.Collections.Generic;
using UnityEngine;

/// <summary>Base des objets (Resources/ItemDatabase.asset, générée par le menu Jeu).</summary>
[CreateAssetMenu(menuName = "Jeu/Base des objets", fileName = "ItemDatabase")]
public class ItemDatabase : ScriptableObject
{
    public const string ResourceName = "ItemDatabase";

    public ItemData[] items = new ItemData[0];

    static ItemDatabase instance;

    public static ItemDatabase Instance
    {
        get
        {
            if (instance == null) instance = Resources.Load<ItemDatabase>(ResourceName);
            return instance;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { instance = null; }

    public ItemData Get(string id)
    {
        if (string.IsNullOrEmpty(id) || items == null) return null;
        foreach (var it in items) if (it != null && it.id == id) return it;
        return null;
    }

    /// <summary>Objets en vente (prix > 0), triés par type puis par prix.</summary>
    public void ShopStock(List<ItemData> result)
    {
        result.Clear();
        if (items == null) return;
        foreach (var it in items) if (it != null && it.price > 0) result.Add(it);
        result.Sort((x, y) => { int c = x.type.CompareTo(y.type); return c != 0 ? c : x.price.CompareTo(y.price); });
    }

    public bool Validate(List<string> problems)
    {
        int before = problems.Count;
        if (items == null) { problems.Add("La liste d'objets est nulle."); return false; }
        var ids = new HashSet<string>();
        for (int i = 0; i < items.Length; i++)
        {
            var it = items[i];
            if (it == null) { problems.Add($"Objet n°{i} vide."); continue; }
            string n = string.IsNullOrEmpty(it.displayName) ? it.name : it.displayName;
            if (string.IsNullOrEmpty(it.id)) problems.Add($"{n} : id vide.");
            else if (!ids.Add(it.id)) problems.Add($"{n} : id « {it.id} » en double.");
            if (it.price < 0) problems.Add($"{n} : prix négatif.");
            if (it.requiredLevel < 1) problems.Add($"{n} : requiredLevel < 1.");
            if (it.type == ItemType.Consumable && it.healPercent <= 0f) problems.Add($"{n} : consommable sans effet (healPercent <= 0).");
        }
        return problems.Count == before;
    }
}
