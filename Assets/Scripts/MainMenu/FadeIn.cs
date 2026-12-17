using System.Collections;
using UnityEngine;

// Starts the scene black, then fades it in.
[RequireComponent(typeof(ScreenFader))]
public class FadeIn : MonoBehaviour
{
    [SerializeField] float duration = 1f;

    IEnumerator Start()
    {
        ScreenFader fader = GetComponent<ScreenFader>();
        yield return fader.FadeTo(1f, 0f); // go black immediately
        yield return null;                 // skip the long first frame
        yield return fader.FadeTo(0f, duration);
    }
}
