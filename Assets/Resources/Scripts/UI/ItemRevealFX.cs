using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Bản thử: hiệu ứng mở khóa của popup nhặt vật phẩm. Lóe sáng → icon nảy ra giữa màn hình → icon trượt về chỗ của nó
// cạnh khung, khung và tiêu đề lao vào từ bên phải, nút nhận hiện dần. Diễn xong thì popup trở về đúng bố cục đặt trong scene.
// Gắn cùng object với ItemPickupPopup. Hình phụ lấy từ bộ VFX Phong Design (nền đen, vẽ kiểu cộng màu nên phần đen không hiện).
// Chạy theo thời gian thực vì popup dừng game (timeScale = 0).
public class ItemRevealFX : MonoBehaviour
{
    // Mốc thời gian (giây).
    private const float FlashPeak = 0.18f, FlashHold = 0.26f, FlashEnd = 0.5f;
    private const float PopStart = 0.3f, PopEnd = 0.68f;
    private const float RingStart = 0.42f, RingEnd = 0.9f;
    private const float ShineStart = 0.7f, ShineEnd = 1f;
    private const float SlideStart = 1.02f, SlideEnd = 1.4f;
    private const float CardStart = 1.06f, CardEnd = 1.46f;
    private const float TitleDelay = 0.06f;
    private const float Duration = CardEnd + TitleDelay;

    private const float CenterScale = 1.15f;
    // Cỡ vòng xoáy và vòng sáng so với ô icon.
    private const float SwirlScale = 2f;
    private const float SwirlSpeed = -120f; // độ / giây
    private const float CardOffset = 2600f;
    private const float GlintPeriod = 1.8f;
    // Không lóe trắng hẳn để đỡ chói.
    private const float FlashAlpha = 0.85f;
    private static readonly Color FlashColor = new Color(0.8f, 1f, 0.95f);
    private static readonly Color Cyan = new Color(0.1f, 1f, 0.8f);

    [Header("Hình của hiệu ứng (nền đen)")]
    [Tooltip("Quầng sáng sau icon, cũng dùng cho lớp chớp trắng trên icon.")]
    [SerializeField] private Texture glowTexture;
    [Tooltip("Vòng xoáy xoay sau icon khi icon ở giữa màn hình.")]
    [SerializeField] private Texture swirlTexture;
    [Tooltip("Vòng sáng tỏa ra lúc icon nảy.")]
    [SerializeField] private Texture ringTexture;
    [Tooltip("Tia lấp lánh ở góc icon sau khi diễn xong.")]
    [SerializeField] private Texture glintTexture;

    public bool IsPlaying { get; private set; }

    private RectTransform card, title, slot;
    private Image slotIcon, button;
    private CanvasGroup slotGroup;
    private Vector2 cardBase, titleBase, slotPosition;

    private RectTransform badge;
    private Image badgeIcon;
    private RawImage glow, swirl, ring, shine, glint, flash;
    private Coroutine routine;

    public void Init(GameObject panel, ItemDetailUI detail)
    {
        card = (RectTransform)detail.transform;
        title = (RectTransform)card.Find("Title");
        slotIcon = detail.icon;
        slot = (RectTransform)slotIcon.transform.parent;
        button = panel.transform.Find("Button").GetComponent<Image>();
        slotGroup = slot.gameObject.AddComponent<CanvasGroup>();
        cardBase = card.anchoredPosition;
        titleBase = title.anchoredPosition;
        slotPosition = panel.transform.InverseTransformPoint(slot.position);
        Build(panel.transform);
    }

    // Gọi sau khi panel đã bật và ItemDetailUI đã hiện item.
    public void Play()
    {
        badgeIcon.sprite = slotIcon.sprite;
        badgeIcon.enabled = slotIcon.enabled;
        if (routine != null)
            StopCoroutine(routine);
        routine = StartCoroutine(Run());
    }

    // Bỏ qua phần còn lại: về ngay bố cục cuối.
    public void Skip()
    {
        IsPlaying = false;
        Apply(Duration);
    }

    private IEnumerator Run()
    {
        IsPlaying = true;
        float t = 0f;
        for (; IsPlaying && t < Duration; t += Step())
        {
            Apply(t);
            yield return null;
        }
        Skip();

        // Đốm sáng lấp lánh ở góc ô icon, lặp tới khi popup đóng.
        for (t = 0f; glint.gameObject.activeInHierarchy; t += Step())
        {
            float k = Phase(t % GlintPeriod, 0f, 0.5f);
            SetAlpha(glint, Mathf.Sin(k * Mathf.PI));
            glint.rectTransform.localScale = Vector3.one * Mathf.Sin(k * Mathf.PI);
            glint.rectTransform.localEulerAngles = new Vector3(0f, 0f, k * 90f);
            yield return null;
        }
    }

    // Khung hình bị khựng thì không nhảy cóc qua một đoạn hiệu ứng.
    private static float Step() => Mathf.Min(Time.unscaledDeltaTime, 0.05f);

    // Trạng thái của mọi thứ tại thời điểm t.
    private void Apply(float t)
    {
        SetAlpha(flash, FlashAlpha * (t < FlashHold ? Phase(t, 0f, FlashPeak) : 1f - Phase(t, FlashHold, FlashEnd)));

        // Quầng sáng hiện lúc màn hình đang lóe sáng nhất, mờ đi khi khung bay vào.
        float backdrop = t < FlashPeak ? 0f : 1f - Phase(t, CardStart, CardEnd);
        SetAlpha(glow, 0.55f * backdrop);

        float slide = EaseInOut(Phase(t, SlideStart, SlideEnd));
        bool landed = t >= Duration;
        badge.gameObject.SetActive(t >= PopStart && !landed);
        slotGroup.alpha = landed ? 1f : 0f;
        badge.anchoredPosition = Vector2.Lerp(Vector2.zero, slotPosition, slide);
        badge.localScale = Vector3.one * (Mathf.Lerp(CenterScale, 1f, slide) * Pop(Phase(t, PopStart, PopEnd)));
        SetAlpha(swirl, 1f - slide);
        swirl.rectTransform.localEulerAngles = new Vector3(0f, 0f, t * SwirlSpeed);

        float burst = Phase(t, RingStart, RingEnd);
        SetAlpha(ring, burst > 0f ? 1f - burst : 0f);
        ring.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.6f, 2f, 1f - (1f - burst) * (1f - burst));
        SetAlpha(shine, 0.8f * Mathf.Sin(Phase(t, ShineStart, ShineEnd) * Mathf.PI));
        SetAlpha(glint, 0f);
        SetAlpha(button, Phase(t, SlideEnd, Duration));

        float cardX = CardOffset * (1f - OutBack(Phase(t, CardStart, CardEnd)));
        float titleX = CardOffset * (1f - OutBack(Phase(t, CardStart + TitleDelay, CardEnd + TitleDelay)));
        card.anchoredPosition = cardBase + new Vector2(cardX, 0f);
        title.anchoredPosition = titleBase + new Vector2(titleX - cardX, 0f); // title là con của card
    }

    private static float Phase(float t, float from, float to) => Mathf.Clamp01((t - from) / (to - from));

    private static float EaseInOut(float k) => k * k * (3f - 2f * k);

    // Vượt quá đích một chút rồi lùi về.
    private static float OutBack(float k)
    {
        const float over = 0.7f;
        float p = k - 1f;
        return 1f + (over + 1f) * p * p * p + over * p * p;
    }

    // Hiện to 1.5 → co 0.75 → nảy 1.12 → 1.
    private static float Pop(float k)
    {
        if (k < 0.35f) return Mathf.Lerp(1.5f, 0.75f, EaseInOut(k / 0.35f));
        if (k < 0.7f) return Mathf.Lerp(0.75f, 1.12f, EaseInOut((k - 0.35f) / 0.35f));
        return Mathf.Lerp(1.12f, 1f, EaseInOut((k - 0.7f) / 0.3f));
    }

    private static void SetAlpha(Graphic g, float a)
    {
        var c = g.color;
        c.a = a;
        g.color = c;
    }

    private void Build(Transform panel)
    {
        var additive = Resources.Load<Material>("Shaders/UIAdditive");
        glow = Layer("Glow", panel, glowTexture, Cyan, Vector2.one * 2600f, additive);
        glow.transform.SetSiblingIndex(card.GetSiblingIndex()); // trên nền, dưới khung

        badge = new GameObject("RevealBadge", typeof(RectTransform)).GetComponent<RectTransform>();
        badge.SetParent(panel, false);
        var swirlSize = slot.rect.size * SwirlScale;
        ring = Layer("Ring", badge, ringTexture, Cyan, swirlSize, additive);
        swirl = Layer("Swirl", badge, swirlTexture, Cyan, swirlSize, additive);
        badgeIcon = Instantiate(slotIcon, badge); // giữ cả độ nghiêng và bóng đổ của icon
        shine = Layer("Shine", badge, glowTexture, FlashColor, swirlSize, additive);

        glint = Layer("Glint", slot, glintTexture, Color.white, Vector2.one * 320f, additive);
        glint.rectTransform.anchoredPosition = slot.rect.size * new Vector2(0.2f, 0.28f); // trên thân món đồ
        flash = Layer("Flash", panel, null, FlashColor, Vector2.zero, null);
        Stretch(flash);
    }

    private static RawImage Layer(string name, Transform parent, Texture texture, Color color, Vector2 size, Material material)
    {
        var image = new GameObject(name, typeof(RectTransform)).AddComponent<RawImage>();
        image.transform.SetParent(parent, false);
        image.rectTransform.sizeDelta = size;
        image.texture = texture;
        image.color = color;
        image.material = material;
        image.raycastTarget = false;
        return image;
    }

    private static void Stretch(Graphic g)
    {
        g.rectTransform.anchorMin = Vector2.zero;
        g.rectTransform.anchorMax = Vector2.one;
    }
}
