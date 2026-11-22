using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Bullet : MonoBehaviour
{
    [Header("子弹设置")]
    [SerializeField] private float speed = 12f;
    [SerializeField] private float damage = 10f;
    [SerializeField] private float knockbackForce = 0f;
    [SerializeField] private float screenMargin = 0.1f;

    private Rigidbody2D rb;
    private Camera mainCamera;

    private bool launched;
    private Faction ownerFaction;
    private GameObject owner;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        mainCamera = Camera.main;
    }

    private void Update()
    {
        if (launched && IsOutOfScreen())
        {
            Destroy(gameObject);
        }
    }

    public void Launch(Vector2 direction,Faction faction,GameObject source)
    {
        ownerFaction = faction;
        owner = source;

        direction.Normalize();
        rb.velocity = direction * speed;

        launched = true;
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (!launched)
            return;

        // 找碰撞对象自身或父物体上的 Health
        Health targetHealth = collision.GetComponentInParent<Health>();

        // 没有 Health：视为墙壁、地面等环境物体
        if (targetHealth == null)
        {
            Destroy(gameObject);
            return;
        }

        // 同阵营：忽略，不销毁子弹
        if (targetHealth.Faction == ownerFaction)
        {
            return;
        }

        // 不同阵营：造成伤害
        IDamageable damageable = targetHealth;

        Vector2 hitPoint = collision.ClosestPoint(transform.position);

        DamageInfo damageInfo = new DamageInfo(damage,owner,hitPoint,knockbackForce);

        damageable.TakeDamage(damageInfo);

        Destroy(gameObject);
    }

    private bool IsOutOfScreen()
    {
        if (mainCamera == null)
            return false;

        Vector3 viewportPos =mainCamera.WorldToViewportPoint(transform.position);

        return viewportPos.x < -screenMargin ||viewportPos.x > 1f + screenMargin 
                ||viewportPos.y < -screenMargin ||viewportPos.y > 1f + screenMargin;
    }
}
