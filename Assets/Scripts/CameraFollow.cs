using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private float smoothTime = 0.08f;

    [SerializeField] private float holdThreshold = 0.01f;

    private Vector3 velocity = Vector3.zero;

    private void Start()
    {
        if (target == null)
            return;

        transform.position = new Vector3(target.position.x, target.position.y, -10f);
    }

    private void LateUpdate()
    {
        if (target == null)
            return;

        Vector3 targetPosition = new Vector3(target.position.x, target.position.y, -10f);
        Vector3 delta = targetPosition - transform.position;

        float hold = holdThreshold;
        if (delta.sqrMagnitude <= hold * hold)
        {
            velocity = Vector3.zero;
            return;
        }

        transform.position = Vector3.SmoothDamp(transform.position, targetPosition, ref velocity, smoothTime);
    }
}
