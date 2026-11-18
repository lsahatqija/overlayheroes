using System.Collections;
using UnityEngine;

namespace OverlayHeroes.Runtime
{

public class DelayedDestroy : MonoBehaviour
{
    [SerializeField] float Delay = 5f;
    [SerializeField] bool OnlyDeactivate = false;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void OnEnable()
    {
        StartCoroutine(DelayCoroutine());
    }

    IEnumerator DelayCoroutine()
    {
        yield return new WaitForSeconds(Delay);

        if (OnlyDeactivate)
            gameObject.SetActive(false);
        else
            Destroy(gameObject);
    }
}
}
