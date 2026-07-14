using UnityEngine;
using System.Collections;

public class Target : MonoBehaviour
{
    [Header("Animation")]
    public float fallAngle = 90f;
    public float fallSpeed = 5f;

    [Header("Reset")]
    public float resetTime = 3f;

    private bool isDown = false;
    private Quaternion startRotation;
    private Quaternion downRotation;

    void Start()
    {
        startRotation = transform.rotation;
        downRotation = Quaternion.Euler(transform.eulerAngles + new Vector3(-fallAngle, 0, 0));
    }

    public void Hit()
    {
        if (isDown) return;

        StartCoroutine(FallTarget());
    }

    IEnumerator FallTarget()
    {
        isDown = true;

        float t = 0;

        while (t < 1)
        {
            t += Time.deltaTime * fallSpeed;
            transform.rotation = Quaternion.Lerp(startRotation, downRotation, t);
            yield return null;
        }

        yield return new WaitForSeconds(resetTime);

        StartCoroutine(ResetTarget());
    }

    IEnumerator ResetTarget()
    {
        float t = 0;

        while (t < 1)
        {
            t += Time.deltaTime * fallSpeed;
            transform.rotation = Quaternion.Lerp(downRotation, startRotation, t);
            yield return null;
        }

        isDown = false;
    }
}