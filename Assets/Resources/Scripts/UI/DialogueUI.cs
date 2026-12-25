using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

// Thoại NPC: hiện dấu A trên đầu NPC đứng gần, bấm A mở khung thoại, chữ chạy từng ký tự.
// Bấm A khi chữ đang chạy: hiện hết câu. Bấm khi đã hết câu: sang câu tiếp, hết câu cuối thì đóng. Game dừng trong lúc thoại.
public class DialogueUI : MonoBehaviour
{
    [Tooltip("Phần hiển thị được bật/tắt: lớp phủ tối và khung thoại của từng NPC.")]
    [SerializeField] private GameObject panel;
    [Tooltip("Dấu A hiện trên đầu NPC.")]
    [SerializeField] private RectTransform prompt;
    [Tooltip("Tốc độ chữ chạy (ký tự/giây). Video demo: khoảng 17.")]
    [SerializeField] private float charactersPerSecond = 17f;

    [SerializeField] private InputAction talkAction = new InputAction("Talk", InputActionType.Button);
    [SerializeField] private InputAction nextAction = new InputAction("NextLine", InputActionType.Button);

    public bool IsOpen { get; private set; }
    public event Action<bool> OpenChanged;
    // Đang có NPC để nói chuyện: Player bỏ qua nút A (nhảy) của tay cầm.
    public bool HasTarget => target != null;

    private Player player;
    private NpcTalk target;
    private NpcTalk speaker;
    private TMP_Text text;
    private int line;
    private float shown;
    private float previousTimeScale = 1f;
    private bool menuWasOpen;

    private void Awake()
    {
        if (talkAction.bindings.Count == 0)
        {
            talkAction.AddBinding("<Gamepad>/buttonSouth");
            talkAction.AddBinding("<Keyboard>/e");
        }
        if (nextAction.bindings.Count == 0)
        {
            nextAction.AddBinding("<Gamepad>/buttonSouth");
            nextAction.AddBinding("<Keyboard>/e");
            nextAction.AddBinding("<Keyboard>/space");
            nextAction.AddBinding("<Keyboard>/enter");
            nextAction.AddBinding("<Mouse>/leftButton");
        }
        talkAction.performed += OnTalk;
        nextAction.performed += OnNext;
        talkAction.Enable();
        player = FindAnyObjectByType<Player>();
        panel.SetActive(false);
        prompt.gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        talkAction.performed -= OnTalk;
        nextAction.performed -= OnNext;
        talkAction.Disable();
        nextAction.Disable();
        if (IsOpen)
            Time.timeScale = previousTimeScale;
    }

    private void Update()
    {
        if (!IsOpen || player.IsMenuOpen || text.maxVisibleCharacters >= text.textInfo.characterCount)
            return;
        shown += charactersPerSecond * Time.unscaledDeltaTime;
        text.maxVisibleCharacters = Mathf.FloorToInt(shown);
    }

    private void LateUpdate()
    {
        // Nhớ trạng thái cuối frame: cú bấm A đóng popup/menu không được mở luôn thoại.
        menuWasOpen = player.IsMenuOpen;
        target = IsOpen || menuWasOpen || !player.CanTalk ? null : NpcTalk.FindInRange(player.transform.position);
        prompt.gameObject.SetActive(target != null);
        if (target != null)
            prompt.position = (Vector2)Camera.main.WorldToScreenPoint(target.PromptPosition);
    }

    private void OnTalk(InputAction.CallbackContext _)
    {
        if (IsOpen || target == null || menuWasOpen || player.IsMenuOpen)
            return;
        speaker = target;
        target = null;
        IsOpen = true;
        previousTimeScale = Time.timeScale;
        Time.timeScale = 0f;
        prompt.gameObject.SetActive(false);
        panel.SetActive(true);
        speaker.Frame.SetActive(true);
        text = speaker.Frame.GetComponentInChildren<TMP_Text>(true);
        ShowLine(0);
        talkAction.Disable();
        nextAction.Enable();
        OpenChanged?.Invoke(true);
    }

    private void OnNext(InputAction.CallbackContext _)
    {
        if (!IsOpen || menuWasOpen || player.IsMenuOpen)
            return;
        if (text.maxVisibleCharacters < text.textInfo.characterCount)
            text.maxVisibleCharacters = text.textInfo.characterCount;
        else if (line + 1 < speaker.Lines.Length)
            ShowLine(line + 1);
        else
            Close();
    }

    private void ShowLine(int index)
    {
        line = index;
        shown = 0f;
        text.text = speaker.Lines[index];
        text.maxVisibleCharacters = 0;
        text.ForceMeshUpdate();
    }

    private void Close()
    {
        IsOpen = false;
        speaker.Frame.SetActive(false);
        panel.SetActive(false);
        nextAction.Disable();
        talkAction.Enable();
        Time.timeScale = previousTimeScale;
        OpenChanged?.Invoke(false);
    }
}
