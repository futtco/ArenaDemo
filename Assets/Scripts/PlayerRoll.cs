using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerRoll : MonoBehaviour
{
    [SerializeField] private Rigidbody2D rb;
    [SerializeField] private PlayerMove playerMove;
    [SerializeField] private Animator animator;

    [Header("翻滚设置")]
    [SerializeField] private float rollSpeed = 13f;
    [SerializeField] private float rollMoveDuration = 0.38f;
    [SerializeField] private float rollDuration = 0.833f;
    [SerializeField] private float rollCooldown = 0.85f;

    [Header("无敌帧设置")]
    [SerializeField] private float invincibleStart = 0.1f;
    [SerializeField] private float invincibleEnd = 0.6f;

    private static readonly int AvoidHash = Animator.StringToHash("avoid");

    private bool isRolling;
    private float rollStartTime;
    private float nextRollTime;
    private Vector2 rollDirection;
    private float lockedRotation;

    public bool IsRolling => isRolling;

    public bool IsInvincible{get;private set;}

    private void Awake()
    {
        if(rb == null)
            rb = GetComponent<Rigidbody2D>();

        if(playerMove == null)
            playerMove = GetComponent<PlayerMove>();

        if(animator == null)
            animator = GetComponentInChildren<Animator>();
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Space))
        {
            TryRoll();
        }

        if(!isRolling)
            return;

        float elapsed = Time.time - rollStartTime;

        //无敌帧
        IsInvincible = elapsed >= invincibleStart && elapsed <= invincibleEnd;

        //动画结束，恢复普通移动
        if(elapsed >= rollDuration)
        {
            EndRoll();
        }
    }

    private void FixedUpdate()
    {
        if(!isRolling)
            return;

        rb.rotation = lockedRotation;

        float elapsed = Time.time - rollStartTime;

        if(elapsed < rollMoveDuration)
        {
            rb.velocity = rollDirection * rollSpeed;
        }
        else
        {
            rb.velocity = Vector2.zero;
        }
    }

    private void TryRoll()
    {
        if (isRolling || Time.time < nextRollTime)
            return;

        StartRoll();
    }

    private void StartRoll()
    {
        Vector2 inputDirection = playerMove.MoveInput;
        if (inputDirection.sqrMagnitude > 0.01f)
        {
            rollDirection = inputDirection.normalized;
        }
        else
        {
            //没有输入方向，使用当前朝向
            float angleRad = rb.rotation * Mathf.Deg2Rad;
            rollDirection = new Vector2(Mathf.Cos(angleRad), Mathf.Sin(angleRad));
        }

        isRolling = true;
        playerMove.IsRolling = true;

        rollStartTime = Time.time;
        nextRollTime = rollStartTime + rollCooldown;

        lockedRotation = rb.rotation;
        IsInvincible = false;

        //播放翻滚动画
        if (animator != null)
        {
            animator.SetTrigger(AvoidHash);
        }
    }

    private void EndRoll()
    {
        isRolling = false;
        playerMove.IsRolling = false;
        IsInvincible = false;
        rb.velocity = Vector2.zero;
    }

}
