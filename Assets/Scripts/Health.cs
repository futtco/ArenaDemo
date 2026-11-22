
using UnityEngine;

public enum Faction
{
    Player,
    Enemy
}

public class Health : MonoBehaviour, IDamageable
{
    [Header("生命值设置")]
    [SerializeField] private float maxHealth = 100f;

    [Header("派系")]
    [SerializeField] private Faction faction = Faction.Enemy;

    public float CurrentHealth { get; private set; }

    public float MaxHealth => maxHealth;

    public Faction Faction => faction;

    public bool IsDead { get; private set; }

    private void Awake()
    {
        CurrentHealth = maxHealth;
    }

    public void TakeDamage(DamageInfo info)
    {
        if (IsDead)
            return;

        if (info.Amount <= 0f)
            return;

        CurrentHealth = Mathf.Max(0f, CurrentHealth - info.Amount);

        Debug.Log($"{gameObject.name} 受到 {info.Amount} 点伤害，" +$"剩余生命值：{CurrentHealth}/{maxHealth}，" +$"伤害来源：{(info.Source != null ? info.Source.name : "Unknown")}");

        if (CurrentHealth <= 0f)
        {
            Die();
        }
    }

    private void Die()
    {
        if (IsDead)
            return;

        IsDead = true;

        Debug.Log($"{gameObject.name} 已死亡");

        // 暂时只标记死亡，不销毁对象。
        // 后续再接 dead 动画和死亡处理。
    }
}
