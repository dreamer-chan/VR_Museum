using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Video;

/// <summary>
/// Включает объект после окончания видео.
///
/// Скрипт можно повесить как на тот же GameObject, где стоит Video Player,
/// так и на отдельный объект-менеджер. В инспекторе нужно указать видео
/// и объект, который должен появиться в конце.
///
/// Дополнительно можно:
/// — скрывать объект до окончания видео;
/// — включать его с задержкой;
/// — вызывать UnityEvent после включения.
/// </summary>
[DisallowMultipleComponent]
public class VideoEndActivator : MonoBehaviour
{
    [Header("Ссылки")]
    [Tooltip("Video Player, окончание которого отслеживается. " +
             "Если оставить пустым, скрипт попробует взять Video Player с этого же объекта.")]
    [SerializeField] private VideoPlayer videoPlayer;

    [Tooltip("Объект, который нужно включить после окончания видео.")]
    [SerializeField] private GameObject objectToActivate;

    [Header("Поведение")]
    [Tooltip("Скрыть объект при запуске сцены и показать его только после окончания видео. " +
             "Не сработает, если объект содержит сам Video Player или этот скрипт — иначе видео не запустится.")]
    [SerializeField] private bool hideObjectUntilVideoEnds = true;

    [Tooltip("Задержка перед включением объекта в секундах. 0 — включить сразу.")]
    [SerializeField, Min(0f)] private float delayBeforeActivation;

    [Tooltip("Включать объект только один раз, даже если видео запустят повторно.")]
    [SerializeField] private bool activateOnlyOnce = true;

    [Header("Событие")]
    [Tooltip("Вызывается после включения объекта. Сюда можно добавить звук, анимацию и т.п.")]
    [SerializeField] private UnityEvent onVideoEnded;

    private bool activated;
    private Coroutine activationRoutine;
    private bool subscribed;

    // Вызывается Unity при добавлении компонента: сразу подставляем Video Player
    // с этого же объекта, чтобы не назначать его вручную.
    private void Reset()
    {
        videoPlayer = GetComponent<VideoPlayer>();
    }

    private void Awake()
    {
        if (videoPlayer == null)
            videoPlayer = GetComponent<VideoPlayer>();

        if (!ValidateReferences())
            return;

        if (!hideObjectUntilVideoEnds)
            return;

        // Нельзя выключать объект, в котором находится Video Player или сам скрипт:
        // вместе с ним перестанет работать воспроизведение/обработка события.
        if (objectToActivate == gameObject ||
            transform.IsChildOf(objectToActivate.transform) ||
            videoPlayer.transform.IsChildOf(objectToActivate.transform))
        {
            Debug.LogWarning(
                "VideoEndActivator: объект \"" + objectToActivate.name + "\" содержит Video Player " +
                "или этот скрипт, поэтому он не будет скрыт автоматически. " +
                "Отключите его вручную в сцене или укажите другой объект.",
                this);
            return;
        }

        objectToActivate.SetActive(false);
    }

    private void OnEnable()
    {
        if (!ValidateReferences())
            return;

        videoPlayer.loopPointReached += OnLoopPointReached;
        subscribed = true;
    }

    private void OnDisable()
    {
        if (subscribed && videoPlayer != null)
        {
            videoPlayer.loopPointReached -= OnLoopPointReached;
        }

        subscribed = false;

        if (activationRoutine != null)
        {
            StopCoroutine(activationRoutine);
            activationRoutine = null;
        }
    }

    private IEnumerator Start()
    {
        // Страховка на случай, если видео уже успело закончиться до подписки на события
        // (например, Video Player запустился в Awake).
        yield return null;

        if (!activated && videoPlayer != null && HasReachedEnd(videoPlayer))
            HandleVideoEnded();
    }

    private void OnLoopPointReached(VideoPlayer source)
    {
        // Событие приходит и в конце видео, и в конце каждого цикла при зацикливании.
        HandleVideoEnded();
    }

    private void HandleVideoEnded()
    {
        if (activated && activateOnlyOnce)
            return;

        if (!ValidateReferences())
            return;

        activated = true;

        if (activationRoutine != null)
            StopCoroutine(activationRoutine);

        activationRoutine = StartCoroutine(ActivateAfterDelay());
    }

    private IEnumerator ActivateAfterDelay()
    {
        if (delayBeforeActivation > 0f)
            yield return new WaitForSecondsRealtime(delayBeforeActivation);

        activationRoutine = null;

        if (objectToActivate == null)
            yield break;

        objectToActivate.SetActive(true);

        if (onVideoEnded != null)
            onVideoEnded.Invoke();
    }

    private static bool HasReachedEnd(VideoPlayer player)
    {
        if (player == null || !player.isPrepared)
            return false;

        if (player.length > 0.0)
            return player.time >= player.length - 0.05;

        return player.frameCount > 0 &&
               player.frame >= (long)player.frameCount - 1;
    }

    private bool ValidateReferences()
    {
        if (videoPlayer == null)
        {
            Debug.LogError(
                "VideoEndActivator: не назначен Video Player. " +
                "Повесьте скрипт на объект с Video Player или укажите его в инспекторе.",
                this);
            return false;
        }

        if (objectToActivate == null)
        {
            Debug.LogError(
                "VideoEndActivator: не назначен объект для включения (Object To Activate).",
                this);
            return false;
        }

        return true;
    }
}
