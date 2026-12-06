using System.Collections;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Через заданное время выключает один объект и включает другой.
///
/// Скрипт лучше вешать на отдельный объект-менеджер, который сам остаётся
/// включённым (например, на пустышку в сцене). В инспекторе указываются два
/// объекта и задержка — по умолчанию 5 секунд.
///
/// Отсчёт стартует автоматически при включении этого объекта, но его также
/// можно запустить вручную из кнопки UI через StartCountdown() или переключить
/// объекты сразу через SwitchNow().
///
/// Пока открыто меню паузы (SceneAnimationPause), отсчёт останавливается
/// и продолжается после закрытия меню.
/// </summary>
[DisallowMultipleComponent]
public class SwitchObjectsAfterDelay : MonoBehaviour
{
    [Header("Объекты")]
    [Tooltip("Объект, который нужно выключить через заданное время.")]
    [SerializeField] private GameObject objectToDisable;

    [Tooltip("Объект, который нужно включить через заданное время.")]
    [SerializeField] private GameObject objectToEnable;
    [SerializeField] private GameObject objectToEnable1;

    [Header("Тайминг")]
    [Tooltip("Задержка перед переключением в секундах. По умолчанию 5. " +
             "Пока открыто меню паузы (SceneAnimationPause), отсчёт стоит.")]
    [SerializeField, Min(0f)] private float delaySeconds = 5f;

    [Tooltip("Запускать отсчёт автоматически при включении этого объекта.")]
    [SerializeField] private bool startAutomatically = true;

    [Header("Событие")]
    [Tooltip("Вызывается сразу после переключения объектов.")]
    [SerializeField] private UnityEvent onSwitched;

    private Coroutine countdownCoroutine;

    private void OnEnable()
    {
        if (startAutomatically)
            StartCountdown();
    }

    private void OnDisable()
    {
        StopCountdown();
    }

    /// <summary>
    /// Запускает (или перезапускает) отсчёт заново.
    /// Можно вызывать из UnityEvent, например из OnClick() кнопки.
    /// </summary>
    public void StartCountdown()
    {
        if (!ValidateReferences())
            return;

        StopCountdown();
        countdownCoroutine = StartCoroutine(CountdownRoutine());
    }

    /// <summary>Останавливает отсчёт, не переключая объекты.</summary>
    public void StopCountdown()
    {
        if (countdownCoroutine == null)
            return;

        StopCoroutine(countdownCoroutine);
        countdownCoroutine = null;
    }

    /// <summary>Переключает объекты прямо сейчас, не дожидаясь задержки.</summary>
    public void SwitchNow()
    {
        if (!ValidateReferences())
            return;

        StopCountdown();
        ApplySwitch();
    }

    private IEnumerator CountdownRoutine()
    {
        float remaining = Mathf.Max(0f, delaySeconds);

        while (remaining > 0f)
        {
            // Пока меню открыто — стоим на паузе и не уменьшаем оставшееся время.
            // Используем неигровое время, чтобы отсчёт не зависел от Time.timeScale.
            if (!SceneAnimationPause.IsPaused)
                remaining -= Time.unscaledDeltaTime;

            yield return null;
        }

        countdownCoroutine = null;
        ApplySwitch();
    }

    private void ApplySwitch()
    {
        // Если указан один и тот же объект, не выключаем его — иначе он тут же
        // включится обратно и смысла в паре вызовов не будет.
        if (objectToDisable != null && objectToDisable != objectToEnable)
            objectToDisable.SetActive(false);

        if (objectToEnable != null)
            objectToEnable.SetActive(true);
            objectToEnable1.SetActive(true);

        if (onSwitched != null)
            onSwitched.Invoke();
    }

    private bool ValidateReferences()
    {
        if (objectToDisable == null && objectToEnable == null)
        {
            Debug.LogError(
                "SwitchObjectsAfterDelay: не назначены объекты для переключения. " +
                "Укажите Object To Disable и/или Object To Enable в инспекторе.",
                this);
            return false;
        }

        if (objectToDisable != null && objectToDisable == objectToEnable)
        {
            Debug.LogWarning(
                "SwitchObjectsAfterDelay: один и тот же объект указан и для выключения, " +
                "и для включения. Он будет только включён.",
                this);
        }

        return true;
    }
}
