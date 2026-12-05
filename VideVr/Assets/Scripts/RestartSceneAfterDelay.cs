using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class RestartSceneAfterDelay : MonoBehaviour
{
    [SerializeField] private float delaySeconds = 5f;

    [Tooltip("Пока открыто меню (SceneAnimationPause), отсчёт останавливается " +
             "и продолжается после закрытия меню.")]
    [SerializeField] private bool pauseWhileMenuOpen = true;

    private Coroutine _restartCoroutine;

    private void OnEnable()
    {
        // Запускаем отсчёт, когда объект становится активным
        _restartCoroutine = StartCoroutine(RestartAfterDelay());
    }

    private void OnDisable()
    {
        // Останавливаем отсчёт, если объект выключили до перезагрузки
        if (_restartCoroutine != null)
        {
            StopCoroutine(_restartCoroutine);
            _restartCoroutine = null;
        }
    }

    private IEnumerator RestartAfterDelay()
    {
        float remaining = Mathf.Max(0f, delaySeconds);

        while (remaining > 0f)
        {
            // Пока меню открыто — стоим на паузе и не уменьшаем оставшееся время.
            // Используем неигровое время, чтобы отсчёт не зависел от Time.timeScale.
            if (!pauseWhileMenuOpen || !SceneAnimationPause.IsPaused)
                remaining -= Time.unscaledDeltaTime;

            yield return null;
        }

        _restartCoroutine = null;

        // Снимаем паузу, чтобы её статическое состояние не осталось после
        // перезагрузки сцены.
        SceneAnimationPause.Resume();

        Scene currentScene = SceneManager.GetActiveScene();
        SceneManager.LoadScene(currentScene.buildIndex);
    }
}
