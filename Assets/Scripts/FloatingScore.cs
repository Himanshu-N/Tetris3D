using UnityEngine;
using UnityEngine.UI;

public class FloatingScore : MonoBehaviour
{
    public float riseDistance = 40f;
    public float lifetime = 0.8f;
    public Vector3 startScale = Vector3.one;
    public Vector3 endScale = Vector3.one * 1.3f;
    private Text txt;
    private float t = 0f;
    private RectTransform rt;

    void Awake()
    {
        txt = GetComponentInChildren<Text>();
        rt = GetComponent<RectTransform>();
    }

    void Update()
    {
        t += Time.deltaTime;
        float n = Mathf.Clamp01(t / lifetime);
        // move upward in anchored space
        rt.anchoredPosition += new Vector2(0f, riseDistance * Time.deltaTime / lifetime);
        // scale
        transform.localScale = Vector3.Lerp(startScale, endScale, n);
        // fade
        if (txt != null)
        {
            var c = txt.color;
            c.a = 1f - n;
            txt.color = c;
        }
        if (t >= lifetime) Destroy(gameObject);
    }
}
