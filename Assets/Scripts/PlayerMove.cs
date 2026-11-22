using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerMove : MonoBehaviour
{
    [Header("移动设置")]
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private float acceleration = 55f;
    [SerializeField] private float deceleration = 75f;

    [Header("朝向设置")]
    [SerializeField] private float rotationOffset = 0f;

    private Rigidbody2D rb;

    private Vector2 moveInput;

    private float targetAngle;

    private Camera mainCamera;

    private Animator animator;
    private static readonly int speedHash = Animator.StringToHash("speed");

    public bool IsRolling{get;set;}
    public Vector2 MoveInput => moveInput;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        mainCamera = Camera.main;
        animator = GetComponent<Animator>();
    }

    private void Update()
    {
        float horizontal = Input.GetAxisRaw("Horizontal");
        float vertical = Input.GetAxisRaw("Vertical");

        moveInput = new Vector2(horizontal, vertical).normalized;

        HandleFacing();
    }

    private void FixedUpdate()
    {
        if(IsRolling)
           return;
           
        Vector2 targetVelocity = moveInput * moveSpeed;
        float rate = moveInput.sqrMagnitude > 0.01f ? acceleration : deceleration;

        rb.velocity = Vector2.MoveTowards(rb.velocity, targetVelocity, rate * Time.fixedDeltaTime);

        rb.rotation = targetAngle;
        rb.angularVelocity = 0f;

        if (animator != null)
        {
            animator.SetFloat(speedHash, rb.velocity.magnitude / Mathf.Max(moveSpeed, 0.01f), 0.1f, Time.fixedDeltaTime);
        }
    }

    private void HandleFacing()
    {
        if (mainCamera == null)
            return;

        Vector3 mouseWorldPosition = mainCamera.ScreenToWorldPoint(Input.mousePosition);
        Vector2 direction = (Vector2)mouseWorldPosition - rb.position;

        if (direction.sqrMagnitude < 0.0001f)
            return;

        targetAngle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg + rotationOffset;
    }

    private void OnDisable()
    {
        if (rb != null)
        {
            rb.velocity = Vector2.zero;
            rb.angularVelocity = 0f;
        }
    }
}
