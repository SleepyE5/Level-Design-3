using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class UIAudio : MonoBehaviour
{
    [SerializeField] private AudioClip click;
    [SerializeField] private AudioClip hover;
    [SerializeField, Range(0f, 1f)] private float volume = 0.8f;

    private void Awake()
    {
        foreach (Selectable selectable in GetComponentsInChildren<Selectable>(true))
        {
            if (selectable is Button button)
            {
                button.onClick.AddListener(PlayClick);
            }
            else if (selectable is Toggle toggle)
            {
                toggle.onValueChanged.AddListener(_ => PlayClick());
            }

            UIHoverSound hoverSound = selectable.gameObject.AddComponent<UIHoverSound>();
            hoverSound.Init(this);
        }
    }

    public void PlayClick() => AudioManager.PlayUi(click, volume);

    public void PlayHover() => AudioManager.PlayUi(hover, volume * 0.6f);
}

public class UIHoverSound : MonoBehaviour, IPointerEnterHandler, ISelectHandler
{
    private UIAudio owner;

    public void Init(UIAudio audio) => owner = audio;

    public void OnPointerEnter(PointerEventData eventData) => owner.PlayHover();

    public void OnSelect(BaseEventData eventData)
    {
        // Only when moving with keys or a stick, not when a menu picks its first button
        if (Input.GetAxisRaw("Vertical") != 0f || Input.GetAxisRaw("Horizontal") != 0f || GamepadInput.Move != Vector2.zero)
        {
            owner.PlayHover();
        }
    }
}
