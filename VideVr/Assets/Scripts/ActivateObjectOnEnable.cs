using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Включает выбранный объект из четырёх внутри префаба, когда GameObject с
/// этим компонентом становится активным.
///
/// Уже включённые объекты скрипт не выключает: ActivateVariant() только
/// добавляет нужный вариант. Поэтому можно включить несколько объектов
/// подряд, и все они останутся активными.
///
/// Скрипт запоминает, какие варианты были включены, и восстанавливает их при
/// следующем появлении префаба. Поэтому ActivateVariant() достаточно вызвать
/// один раз — новые экземпляры откроются с тем же набором объектов.
///
/// Важно: во время игры SetActive меняет только экземпляр префаба, а не сам
/// prefab-ассет. Чтобы объекты были выключены уже в ассете, снимите у них
/// галочку Active в режиме редактирования префаба.
/// </summary>
[DisallowMultipleComponent]
[AddComponentMenu("Prefabs/Activate Object On Enable")]
public class ActivateObjectOnEnable : MonoBehaviour
{
    private const int VariantCount = 4;
    private const string CloneSuffix = "(Clone)";

    // Общее состояние на время игровой сессии: имя префаба -> битовая маска
    // включённых вариантов (бит 0 — первый объект и т.д.).
    private static readonly Dictionary<string, int> rememberedStates =
        new Dictionary<string, int>();

    [Header("Варианты")]
    [Tooltip("Четыре объекта внутри префаба. При активации включится выбранный; " +
             "ранее включённые объекты останутся активными.")]
    [SerializeField] private GameObject[] variants = new GameObject[VariantCount];

    [Header("Выбор варианта")]
    [Tooltip("Какой объект включать по умолчанию: 0 — первый, 1 — второй, " +
             "2 — третий, 3 — четвёртый. Используется, пока скрипт ещё ничего не запомнил. " +
             "У экземпляра префаба в сцене значение можно переопределить.")]
    [SerializeField, Range(0, VariantCount - 1)] private int variantIndex;

    [Header("Память")]
    [Tooltip("Запоминать включённые варианты и восстанавливать их при следующем появлении " +
             "префаба — без повторного вызова ActivateVariant(). Память живёт в течение " +
             "игровой сессии и привязана к имени префаба.")]
    [SerializeField] private bool rememberLastState = true;

    [Header("Поведение")]
    [Tooltip("Включать выбранный объект при активации этого GameObject (OnEnable).")]
    [SerializeField] private bool activateOnEnable = true;

    [Tooltip("Задержка перед включением объекта в секундах. 0 — включить сразу.")]
    [SerializeField, Min(0f)] private float delay;

    private Coroutine activationRoutine;
    private int activeVariantIndex = -1;

    /// <summary>Индекс варианта, включённого последним, или -1.</summary>
    public int ActiveVariantIndex => activeVariantIndex;

    private void OnEnable()
    {
        if (!activateOnEnable || !ValidateVariants())
            return;

        CancelPendingActivation();

        // Если скрипт уже запоминал состояние, восстанавливаем его вместо
        // значения из инспектора.
        if (rememberLastState && TryGetRememberedState(out int savedState))
        {
            if (delay > 0f)
            {
                activationRoutine = StartCoroutine(RestoreAfterDelay(savedState));
            }
            else
            {
                RestoreState(savedState);
            }

            return;
        }

        int index = Mathf.Clamp(variantIndex, 0, VariantCount - 1);

        if (delay > 0f)
            activationRoutine = StartCoroutine(ActivateAfterDelay(index));
        else
            ActivateVariant(index);
    }

    private void OnDisable()
    {
        // Если префаб выключили до конца задержки, отложенное включение отменяем.
        CancelPendingActivation();
    }

    private void OnValidate()
    {
        // Массив всегда должен содержать ровно четыре слота.
        if (variants == null || variants.Length != VariantCount)
            System.Array.Resize(ref variants, VariantCount);

        variantIndex = Mathf.Clamp(variantIndex, 0, VariantCount - 1);
    }

    private IEnumerator ActivateAfterDelay(int index)
    {
        yield return new WaitForSecondsRealtime(delay);

        activationRoutine = null;
        ActivateVariant(index);
    }

    private IEnumerator RestoreAfterDelay(int savedState)
    {
        yield return new WaitForSecondsRealtime(delay);

        activationRoutine = null;
        RestoreState(savedState);
    }

    /// <summary>Включает выбранный в инспекторе вариант. Удобно вешать на UnityEvent.</summary>
    [ContextMenu("Включить выбранный вариант")]
    public void ActivateSelectedVariant()
    {
        ActivateVariant(variantIndex);
    }

    /// <summary>Включает вариант по индексу (0–3) сразу, без учёта задержки.</summary>
    public void ActivateVariant(int index)
    {
        if (!ValidateVariants())
            return;

        if (index < 0 || index >= variants.Length || variants[index] == null)
        {
            Debug.LogError(
                "ActivateObjectOnEnable: вариант с индексом " + index + " не задан. " +
                "Проверьте массив Variants.", this);
            return;
        }

        CancelPendingActivation();

        activeVariantIndex = index;

        if (!variants[index].activeSelf)
            variants[index].SetActive(true);

        // Запоминаем, что именно сейчас включено, чтобы новый экземпляр
        // префаба открылся в этом же состоянии.
        RememberState();

    }

    // Готовые методы для UnityEvent: кнопка в инспекторе может включать
    // конкретный вариант, не требуя писать код.
    public void ActivateFirstVariant() => ActivateVariant(0);
    public void ActivateSecondVariant() => ActivateVariant(1);
    public void ActivateThirdVariant() => ActivateVariant(2);
    public void ActivateFourthVariant() => ActivateVariant(3);

    /// <summary>Забывает состояние, запомненное для этого префаба.</summary>
    [ContextMenu("Забыть запомненное состояние")]
    public void ForgetRememberedState()
    {
        rememberedStates.Remove(GetMemoryKey());
    }

    /// <summary>Сбрасывает запомненное состояние для всех префабов.</summary>
    public static void ResetRememberedStates()
    {
        rememberedStates.Clear();
    }

    private void RestoreState(int savedState)
    {
        int firstActive = -1;

        for (int i = 0; i < variants.Length; i++)
        {
            if ((savedState & (1 << i)) == 0 || variants[i] == null)
                continue;

            if (firstActive < 0)
                firstActive = i;

            if (!variants[i].activeSelf)
                variants[i].SetActive(true);
        }

        activeVariantIndex = firstActive;
    }

    private int CaptureState()
    {
        int state = 0;

        for (int i = 0; i < variants.Length; i++)
        {
            if (variants[i] != null && variants[i].activeSelf)
                state |= 1 << i;
        }

        return state;
    }

    private void RememberState()
    {
        if (!rememberLastState)
            return;

        rememberedStates[GetMemoryKey()] = CaptureState();
    }

    private bool TryGetRememberedState(out int state)
    {
        return rememberedStates.TryGetValue(GetMemoryKey(), out state);
    }

    // Instantiate добавляет к имени суффикс "(Clone)". Убираем его, чтобы
    // новый экземпляр префаба находил состояние, сохранённое предыдущим.
    private string GetMemoryKey()
    {
        string key = gameObject.name;

        while (key.EndsWith(CloneSuffix, System.StringComparison.Ordinal))
            key = key.Substring(0, key.Length - CloneSuffix.Length).TrimEnd();

        return key;
    }

    private void CancelPendingActivation()
    {
        if (activationRoutine == null)
            return;

        StopCoroutine(activationRoutine);
        activationRoutine = null;
    }


    private bool ValidateVariants()
    {
        if (variants == null || variants.Length != VariantCount)
        {
            Debug.LogError(
                "ActivateObjectOnEnable: массив Variants должен содержать ровно " +
                VariantCount + " объектов.", this);
            return false;
        }

        return true;
    }
}
