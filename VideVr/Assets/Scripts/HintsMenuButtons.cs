using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Обработчики кнопок меню Hints (Play / ReStart).
/// Play закрывает меню и возобновляет анимации сцены,
/// ReStart перезапускает текущую сцену.
/// </summary>
public class HintsMenuButtons : MonoBehaviour
{
    public void Play()
    {
        ToggleUIOnButton toggle = FindObjectOfType<ToggleUIOnButton>();
        if (toggle != null)
        {
            toggle.Toggle();
            return;
        }

        // Меню не спавнилось через ToggleUIOnButton — просто закрываем его сами.
        SceneAnimationPause.Resume();
        Destroy(gameObject);
    }

    public void Restart()
    {
        SceneAnimationPause.Resume();
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
