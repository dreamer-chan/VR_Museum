using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Перезапуск текущей сцены.
/// Можно повесить компонент на объект и вызывать Restart() из UnityEvent
/// (например, OnClick кнопки) или дергать SceneRestarter.RestartCurrentScene()
/// из любого места кода.
/// </summary>
public class SceneRestarter : MonoBehaviour
{
    [Tooltip("Задержка перед перезагрузкой сцены в секундах. 0 — сразу.")]
    [SerializeField] private float delay;

    private Coroutine restartRoutine;

    /// <summary>Перезапустить сцену с задержкой из инспектора.</summary>
    public void Restart()
    {
        RestartWithDelay(delay);
    }

    /// <summary>Перезапустить сцену через pauseBeforeRestart секунд.</summary>
    public void RestartWithDelay(float pauseBeforeRestart)
    {
        if (restartRoutine != null)
            return;

        restartRoutine = StartCoroutine(RestartRoutine(Mathf.Max(0f, pauseBeforeRestart)));
    }

    /// <summary>Отменить отложенный перезапуск.</summary>
    public void CancelRestart()
    {
        if (restartRoutine == null)
            return;

        StopCoroutine(restartRoutine);
        restartRoutine = null;
    }

    [ContextMenu("Restart Scene")]
    private void RestartFromContextMenu()
    {
        RestartCurrentScene();
    }

    /// <summary>Перезапустить активную сцену.</summary>
    public static void RestartCurrentScene()
    {
        // Если сцена стоит на паузе через SceneAnimationPause, снимаем её,
        // чтобы статическое состояние не осталось висеть после перезагрузки.
        SceneAnimationPause.Resume();

        if (Time.timeScale == 0f)
            Time.timeScale = 1f;

        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private IEnumerator RestartRoutine(float wait)
    {
        // WaitForSecondsRealtime работает и при Time.timeScale == 0.
        if (wait > 0f)
            yield return new WaitForSecondsRealtime(wait);
        else
            yield return null;

        restartRoutine = null;
        RestartCurrentScene();
    }
}
