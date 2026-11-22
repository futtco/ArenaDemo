using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerShoot : MonoBehaviour
{
    [SerializeField] private GameObject bulletPrefab;
    [SerializeField] private Transform muzzle;
    [SerializeField] private float shootInterval = 0.3f;

    [SerializeField] private float transitionDuration = 0.05f;

    [SerializeField] private string preState = "neo2_attack_pre";
    [SerializeField] private string shootState = "neo2_attack_do";
    [SerializeField] private string endState = "neo2_attack_end";

    private Animator animator;

    private bool isShooting;
    private float nextShootTime;

    private Health playerHealth;

    private void Awake()
    {
        animator = GetComponentInChildren<Animator>();
        playerHealth = GetComponent<Health>();
    }

    private void Update()
    {
        // 第一次按下鼠标：开始举枪
        if (Input.GetMouseButtonDown(0))
        {
            StartShooting();
        }

        // 松开鼠标：开始收枪
        if (Input.GetMouseButtonUp(0))
        {
            StopShooting();
        }
    }

    private void StartShooting()
    {
        if (isShooting)
            return;

        isShooting = true;

        if (animator != null)
        {
            animator.CrossFade(preState,transitionDuration);
        }
    }

    private void StopShooting()
    {
        if (!isShooting)
            return;

        isShooting = false;

        if (animator != null)
        {
            animator.CrossFade(endState,transitionDuration);
        }
    }

    // attack_pre 动画事件：举枪完成
    public void OnAttackReady()
    {
        if (!isShooting)
        {
            StopShootingAnimation();
            return;
        }

        animator.CrossFade(shootState,transitionDuration);
    }

    public void ShootBullet()
    {
        if (!isShooting)
            return;

        if (Time.time < nextShootTime)
            return;

        if (bulletPrefab == null || muzzle == null)
            return;

        GameObject bullet = Instantiate(bulletPrefab,muzzle.position,muzzle.rotation);

        Bullet bulletScript = bullet.GetComponent<Bullet>();

        if(bulletScript != null && playerHealth != null)
        {
            bulletScript.Launch(muzzle.right,playerHealth.Faction,gameObject);
        }

        nextShootTime = Time.time + shootInterval;
    }

    private void StopShootingAnimation()
    {
        if (animator != null)
        {
            animator.CrossFade(endState,transitionDuration);
        }
    }
}
