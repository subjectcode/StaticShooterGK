using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class MenuButtonEffect : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    public float hoverScale = 1.025f;
    public float shiftX = 6f;
    public Image borderImage;
    public AudioSource audioSource;
    public AudioClip hoverClip;
    public AudioClip clickClip;

    RectTransform rt;
    Vector2 basePos;
    Vector3 targetScale = Vector3.one;
    Vector2 targetPos;
    Color baseBorderColor;
    Color targetBorderColor;

    void Awake()
    {
        rt = GetComponent<RectTransform>();
        basePos = rt.anchoredPosition;
        targetPos = basePos;

        if (borderImage != null)
        {
            baseBorderColor = borderImage.color;
            targetBorderColor = baseBorderColor;
        }
    }

    void Update()
    {
        transform.localScale = Vector3.Lerp(transform.localScale, targetScale, Time.unscaledDeltaTime * 14f);
        rt.anchoredPosition = Vector2.Lerp(rt.anchoredPosition, targetPos, Time.unscaledDeltaTime * 14f);

        if (borderImage != null)
        {
            borderImage.color = Color.Lerp(borderImage.color, targetBorderColor, Time.unscaledDeltaTime * 14f);
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        targetScale = Vector3.one * hoverScale;
        targetPos = basePos + new Vector2(shiftX, 0f);
        if (borderImage != null)
        {
            targetBorderColor = Color.Lerp(baseBorderColor, Color.white, 0.45f);
        }
        if (audioSource != null && hoverClip != null)
        {
            audioSource.PlayOneShot(hoverClip, 0.5f);
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        targetScale = Vector3.one;
        targetPos = basePos;
        if (borderImage != null)
        {
            targetBorderColor = baseBorderColor;
        }
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        targetScale = Vector3.one * 0.985f;
        if (audioSource != null && clickClip != null)
        {
            audioSource.PlayOneShot(clickClip, 0.7f);
        }
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        targetScale = Vector3.one * hoverScale;
    }
}
