using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Bullet : MonoBehaviour
{
    [SerializeField] private float speed = 12f;
    [SerializeField] private float screenMargin = 0.1f;

    private Rigidbody2D rb;
    private Camera mainCamera;
    private bool launched = false;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        mainCamera = Camera.main;
    }

    private void Update()
    {
        if(launched && IsOutOfScreen())
        {
            Destroy(gameObject);
        }
    }

    public void Launch(Vector2 direction)
    {
        direction.Normalize();
        rb.velocity = direction * speed;
        launched = true;
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        Destroy(gameObject);
    }

    private bool IsOutOfScreen()
    {
        if (mainCamera == null)
            return false;

        Vector3 viewportPos = mainCamera.WorldToViewportPoint(transform.position);
        return viewportPos.x < -screenMargin || viewportPos.x > 1f + screenMargin ||
               viewportPos.y < -screenMargin || viewportPos.y > 1f + screenMargin;
    }
}
