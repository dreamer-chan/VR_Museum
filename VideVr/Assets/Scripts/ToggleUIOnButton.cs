using UnityEngine;
using Valve.VR;

/// <summary>
/// Включает и выключает UI (Canvas/панель) по нажатию кнопки на контроллере SteamVR.
/// Вешать на отдельный объект сцены (например, на Player rig), НЕ на сам скрываемый Canvas:
/// выключенный GameObject перестаёт получать Update и не сможет включить себя обратно.
/// </summary>
[DisallowMultipleComponent]
public class ToggleUIOnButton : MonoBehaviour
{
    [Header("Ввод")]
    [Tooltip("Действие SteamVR, по нажатию которого панель переключается. " +
             "Выберите его в инспекторе из выпадающего списка, например InteractUI (курок), GrabGrip и т.д.")]
    public SteamVR_Action_Boolean toggleAction = SteamVR_Input.GetBooleanAction("InteractUI");

    [Tooltip("Кнопка какого контроллера обрабатывается. Any — любой из двух.")]
    public SteamVR_Input_Sources inputSource = SteamVR_Input_Sources.Any;

    [Header("UI")]
    [Tooltip("Объект, который включается и выключается. Обычно корень Canvas или панели.")]
    public GameObject target;

    [Tooltip("Необязательно. Если задан, вместо SetActive используется CanvasGroup " +
             "(меняются alpha / interactable / blocksRaycasts, объект остаётся активным).")]
    public CanvasGroup canvasGroup;

    [Tooltip("Показывать панель при старте.")]
    public bool visibleOnStart;

    [Header("Пауза сцены")]
    [Tooltip("Пока панель открыта, все анимации сцены стоят на паузе, " +
             "а после закрытия продолжаются с того же места. Анимации самой панели не затрагиваются.")]
    public bool pauseAnimationsWhileVisible = true;

    private bool isVisible;

    private Transform MenuRoot
    {
        get
        {
            if (target != null)
                return target.transform;
            return canvasGroup != null ? canvasGroup.transform : null;
        }
    }

    private void Start()
    {
        // Если в инспекторе действие не выбрано — берём курок по умолчанию.
        if (toggleAction == null)
            toggleAction = SteamVR_Input.GetBooleanAction("InteractUI");

        if (toggleAction == null || toggleAction.GetSourceMap() == null)
        {
            Debug.LogError("<b>[SteamVR]</b> ToggleUIOnButton: не найдено действие SteamVR. " +
                           "Выберите его в инспекторе (поле Toggle Action).", this);
            enabled = false;
            return;
        }

        if (target == null && canvasGroup == null)
        {
            Debug.LogError("<b>[SteamVR]</b> ToggleUIOnButton: не задан объект UI (поле Target).", this);
            enabled = false;
            return;
        }

        SetVisible(visibleOnStart);
        toggleAction.AddOnStateDownListener(OnButtonDown, inputSource);
    }

    private void OnDestroy()
    {
        if (toggleAction != null && toggleAction.GetSourceMap() != null)
            toggleAction.RemoveOnStateDownListener(OnButtonDown, inputSource);
    }

    private void OnButtonDown(SteamVR_Action_Boolean action, SteamVR_Input_Sources source)
    {
        Toggle();
    }

    /// <summary>Переключает видимость панели. Можно вызывать из UnityEvent.</summary>
    public void Toggle()
    {
        SetVisible(!isVisible);
    }

    /// <summary>Показать (true) или скрыть (false) панель.</summary>
    public void SetVisible(bool visible)
    {
        isVisible = visible;

        if (canvasGroup != null)
        {
            canvasGroup.alpha = visible ? 1f : 0f;
            canvasGroup.interactable = visible;
            canvasGroup.blocksRaycasts = visible;
        }
        else if (target != null)
        {
            target.SetActive(visible);
        }

        if (pauseAnimationsWhileVisible)
        {
            if (visible)
                SceneAnimationPause.Pause(MenuRoot);
            else
                SceneAnimationPause.Resume();
        }
    }
}
