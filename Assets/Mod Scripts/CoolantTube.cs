using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CoolantTube : MonoBehaviour
{
    public MeshRenderer Coolant;

    private Coroutine AnimationCoroutine;

    private void Awake()
    {
        SetT(3);
    }

    public void SetColour(Color colour)
    {
        Coolant.material.color = colour;
    }

    public void Animate()
    {
        if (AnimationCoroutine != null)
            StopCoroutine(AnimationCoroutine);
        AnimationCoroutine = StartCoroutine(RunAnimation());
    }

    private IEnumerator RunAnimation(float duration = 0.3f)
    {
        float timer = 0;
        float duration_a = duration / 2;
        while (timer < duration_a)
        {
            SetT(timer / duration_a);
            yield return null;
            timer += Time.deltaTime;
        }

        SetT(1);
        yield return new WaitForSeconds(0.4f);

        timer = 0;
        float duration_b = duration / 2;
        while (timer < duration_b)
        {
            SetT((timer / duration_b) + 1);
            yield return null;
            timer += Time.deltaTime;
        }
        SetT(3);
    }

    private void SetT(float t)
    {
        if (t < 1)
        {
            Coolant.transform.localPosition = new Vector3(Coolant.transform.localPosition.x, t - 1, Coolant.transform.localPosition.z);
            Coolant.transform.localScale = new Vector3(Coolant.transform.localScale.x, t, Coolant.transform.localScale.z);
        }
        else if (t < 2)
        {
            Coolant.transform.localPosition = new Vector3(Coolant.transform.localPosition.x, t - 1, Coolant.transform.localPosition.z);
            Coolant.transform.localScale = new Vector3(Coolant.transform.localScale.x, 2 - t, Coolant.transform.localScale.z);
        }
        else
        {
            Coolant.transform.localPosition = new Vector3(Coolant.transform.localPosition.x, 1.1f, Coolant.transform.localPosition.z);
            Coolant.transform.localScale = new Vector3(Coolant.transform.localScale.x, 0, Coolant.transform.localScale.z);
        }
    }
}
