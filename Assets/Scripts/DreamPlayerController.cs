using System;
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

public class DreamPlayerController : MonoBehaviour
{
    [SerializeField] private Image wakeUpVignetteImage;
    [SerializeField] private Light lightSource;

    public bool LightEnabled;

    public float VignetteFadeValue
    {
        set
        {
            wakeUpVignetteImage.color = new Color(1f, 1f, 1f, value);
        }
    }

    public void EnableLight(bool value)
    {
        Debug.Log(value);
        LightEnabled = value;
        lightSource.DOIntensity(Convert.ToInt32(value), 0.4f);
    }
}
