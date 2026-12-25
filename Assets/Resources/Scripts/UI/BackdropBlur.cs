using UnityEngine;
using UnityEngine.UI;

// Làm mờ cảnh game phía sau popup: chụp hình của Main Camera một lần, thu nhỏ dần rồi phóng lại, đặt dưới HUD (HUD vẫn nét).
// Chỉ dùng khi game đang dừng, vì hình chụp đứng yên. ItemPickupPopup tự gắn component này.
public class BackdropBlur : MonoBehaviour
{
    // Chiều cao (pixel) của các bước thu nhỏ rồi phóng lại; số nhỏ nhất quyết định độ mờ, không phụ thuộc độ phân giải màn hình.
    private static readonly int[] Heights = { 540, 270, 135, 270, 540 };
    private const int CaptureHeight = 1080;

    private RawImage image;
    private RenderTexture blurred;
    private bool pending;

    public void Show()
    {
        pending = true;
    }

    public void Hide()
    {
        pending = false;
        if (image != null)
            image.gameObject.SetActive(false);
        Release();
    }

    // Đợi tới LateUpdate để món vừa nhặt đã biến khỏi cảnh; vẫn kịp trước khi khung hình này được vẽ.
    private void LateUpdate()
    {
        if (!pending)
            return;
        pending = false;
        var cam = Camera.main;
        if (cam == null)
            return;
        if (image == null)
            image = CreateImage();
        Release();
        blurred = Blur(Capture(cam));
        image.texture = blurred;
        image.gameObject.SetActive(true);
    }

    private static RenderTexture Capture(Camera cam)
    {
        var shot = Temporary(CaptureHeight, 24);
        var target = cam.targetTexture;
        cam.targetTexture = shot;
        cam.Render();
        cam.targetTexture = target;
        return shot;
    }

    private static RenderTexture Blur(RenderTexture source)
    {
        foreach (int height in Heights)
        {
            var next = Temporary(height, 0);
            Graphics.Blit(source, next);
            RenderTexture.ReleaseTemporary(source);
            source = next;
        }
        return source;
    }

    private static RenderTexture Temporary(int height, int depth)
    {
        int width = Mathf.RoundToInt((float)height * Screen.width / Screen.height);
        var texture = RenderTexture.GetTemporary(width, height, depth);
        texture.filterMode = FilterMode.Bilinear;
        texture.wrapMode = TextureWrapMode.Clamp;
        return texture;
    }

    // Con đầu tiên của canvas gốc: nằm dưới HUD và mọi UI khác.
    private RawImage CreateImage()
    {
        var created = new GameObject("BackdropBlur", typeof(RectTransform)).AddComponent<RawImage>();
        created.transform.SetParent(GetComponentInParent<Canvas>().rootCanvas.transform, false);
        created.transform.SetAsFirstSibling();
        created.rectTransform.anchorMin = Vector2.zero;
        created.rectTransform.anchorMax = Vector2.one;
        created.rectTransform.sizeDelta = Vector2.zero;
        created.raycastTarget = false;
        return created;
    }

    private void Release()
    {
        if (blurred != null)
            RenderTexture.ReleaseTemporary(blurred);
        blurred = null;
    }

    private void OnDestroy()
    {
        Release();
    }
}
