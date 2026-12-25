using FunkyCode;
using UnityEngine;

// Đèn chập chờn kiểu hỏng: sáng một lúc, rồi chớp tắt vài lần liên tiếp. Gắn cùng Light2D (Smart Lighting 2D).
[RequireComponent(typeof(Light2D))]
public class LightStrobe2D : MonoBehaviour
{
    [Tooltip("Thời gian sáng ổn định giữa hai đợt chớp (giây, ngẫu nhiên trong khoảng).")]
    public Vector2 steadyTime = new Vector2(1.5f, 4f);
    [Tooltip("Số lần chớp tắt mỗi đợt (ngẫu nhiên trong khoảng, gồm cả hai đầu).")]
    public Vector2Int blinksPerBurst = new Vector2Int(2, 5);
    [Tooltip("Thời gian mỗi lần tắt / sáng lại trong đợt chớp (giây).")]
    public Vector2 blinkTime = new Vector2(0.04f, 0.15f);

    Light2D light2D;
    float onAlpha;
    float timer;
    int blinksLeft;
    bool isOn = true;

    void Awake()
    {
        light2D = GetComponent<Light2D>();
        onAlpha = light2D.color.a;
        timer = Random.Range(steadyTime.x, steadyTime.y);
    }

    void OnDisable() => SetOn(true);

    void Update()
    {
        timer -= Time.deltaTime;
        if (timer > 0f) return;

        if (isOn && blinksLeft == 0)
            blinksLeft = Random.Range(blinksPerBurst.x, blinksPerBurst.y + 1);

        if (blinksLeft > 0)
        {
            SetOn(!isOn);
            if (isOn) blinksLeft--;
            timer = (blinksLeft == 0 && isOn)
                ? Random.Range(steadyTime.x, steadyTime.y)
                : Random.Range(blinkTime.x, blinkTime.y);
        }
    }

    void SetOn(bool on)
    {
        isOn = on;
        if (light2D) light2D.color.a = on ? onAlpha : 0f;
    }
}
