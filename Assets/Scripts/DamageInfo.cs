using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public struct DamageInfo
{
    public float Amount;
    public GameObject Source;
    public Vector2 HitPoint;
    public float KnockbackForce;

    public DamageInfo(float amount,GameObject source,Vector2 hitPoint,float knockbackForce = 0f)
    {
        Amount = amount;
        Source = source;
        HitPoint = hitPoint;
        KnockbackForce = knockbackForce;
    }
}
