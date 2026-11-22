using UnityEngine;

public class PlayerShoot : MonoBehaviour
{
    [SerializeField] private GameObject bulletPrefab;
    [SerializeField] private Transform muzzle;
    [SerializeField] private float shootInterval = 0.3f;

    [SerializeField] private float transitionDuration = 0.05f;

    [SerializeField] private float maxStopDelay = 0.5f;

    [SerializeField] private string preState = "neo2_attack_pre";
    [SerializeField] private string shootState = "neo2_attack_do";
    [SerializeField] private string endState = "neo2_attack_end";

    private Animator animator;

    private bool isShooting;

    private bool shotPending;

    private bool wantStop;
    private float stopRequestTime;

    private float nextShootTime;

    private Health playerHealth;

    private void Awake()
    {
        animator = GetComponentInChildren<Animator>();
        playerHealth = GetComponent<Health>();
    }

    private void Update()
    {
        if (Input.GetMouseButtonDown(0))
            OnFirePressed();

        if (Input.GetMouseButtonUp(0))
            OnFireReleased();

        if (wantStop && Time.time - stopRequestTime > maxStopDelay)
            FinishShooting();
    }

    private void OnFirePressed()
    {
        shotPending = true;
        wantStop = false;

        if (isShooting)
            return;

        isShooting = true;

        if (animator != null)
        {
            animator.CrossFade(preState, transitionDuration);
        }
    }

    private void OnFireReleased()
    {
        if (!isShooting && !shotPending)
            return;

        if (shotPending)
        {
            wantStop = true;
            stopRequestTime = Time.time;
            return;
        }

        FinishShooting();
    }

    public void OnAttackReady()
    {
        if (!isShooting && !shotPending)
        {
            FinishShooting();
            return;
        }

        if (animator != null)
        {
            animator.CrossFade(shootState, transitionDuration);
        }
    }

    public void ShootBullet()
    {
        if (Time.time < nextShootTime)
            return;

        if (!isShooting && !shotPending)
            return;

        if (bulletPrefab == null || muzzle == null || playerHealth == null)
        {
            shotPending = false;

            if (wantStop)
                FinishShooting();

            return;
        }

        GameObject bullet = Instantiate(bulletPrefab, muzzle.position, muzzle.rotation);

        Bullet bulletScript = bullet.GetComponent<Bullet>();

        if (bulletScript != null)
        {
            bulletScript.Launch(muzzle.right, playerHealth.Faction, gameObject);
        }

        shotPending = false;
        nextShootTime = Time.time + shootInterval;

        if (wantStop)
        {
            FinishShooting();
        }
    }

    private void FinishShooting()
    {
        isShooting = false;
        shotPending = false;
        wantStop = false;

        if (animator != null)
        {
            animator.CrossFade(endState, transitionDuration);
        }
    }
}
