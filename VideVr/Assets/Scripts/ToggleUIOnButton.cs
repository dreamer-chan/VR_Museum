using UnityEngine;
using Valve.VR;

/// <summary>
/// По нажатию кнопки SteamVR спавнит объект в 1 метре перед камерой.
/// Повторное нажатие удаляет заспавненный объект.
/// Вешать на отдельный объект сцены (например, на Player rig).
/// </summary>
[DisallowMultipleComponent]
public class ToggleUIOnButton : MonoBehaviour
{
    [Header("Ввод")]
    [Tooltip("Действие SteamVR, по нажатию которого объект спавнится/удаляется. " +
             "Выберите его в инспекторе из выпадающего списка, например InteractUI (курок), GrabGrip и т.д.")]
    public SteamVR_Action_Boolean toggleAction = SteamVR_Input.GetBooleanAction("InteractUI");

    [Tooltip("Кнопка какого контроллера обрабатывается. Any — любой из двух.")]
    public SteamVR_Input_Sources inputSource = SteamVR_Input_Sources.Any;

    [Header("Спавн")]
    [Tooltip("Префаб, который будет появляться перед камерой.")]
    public GameObject prefab;

    [Tooltip("Камера, от которой отсчитывается позиция. Если не задана — берётся Camera.main.")]
    public Transform cameraTransform;

    [Tooltip("Расстояние от камеры в метрах.")]
    public float distance = 1f;

    [Tooltip("Ставить объект на ту же глобальную высоту (Y), что и камера. " +
             "Если выключено — высота зависит от наклона камеры и Position Offset Y.")]
    public bool lockHeightToCamera = true;

    [Tooltip("Совмещать поворот объекта с поворотом камеры. Ниже можно отключить отдельные оси. " +
             "Если выключено — объект сохраняет исходный поворот префаба, поверх которого применяется Rotation Offset.")]
    public bool matchCameraRotation = true;

    [Tooltip("Совмещать поворот по оси X (наклон вперёд/назад). Работает при включённом Match Camera Rotation.")]
    public bool matchCameraRotationX = true;

    [Tooltip("Совмещать поворот по оси Y (поворот влево/вправо). Работает при включённом Match Camera Rotation.")]
    public bool matchCameraRotationY = true;

    [Tooltip("Совмещать поворот по оси Z (крен вбок). Работает при включённом Match Camera Rotation.")]
    public bool matchCameraRotationZ = true;

    [Header("Точная настройка Transform")]
    [Tooltip("Дополнительное смещение относительно камеры: X — вправо, Y — вверх, Z — вперёд. " +
             "Применяется после Distance. При включённом Lock Height To Camera смещение по Y " +
             "не меняет итоговую высоту.")]
    public Vector3 positionOffset = Vector3.zero;

    [Tooltip("Дополнительный поворот в градусах относительно камеры. " +
             "Применяется после поворота по камере.")]
    public Vector3 rotationOffset = Vector3.zero;

    [Tooltip("Дополнительный множитель масштаба префаба. (1, 1, 1) — оставить исходный масштаб.")]
    public Vector3 scaleMultiplier = Vector3.one;

    [Header("Пауза сцены")]
    [Tooltip("Пока объект заспавнен, анимации сцены стоят на паузе, " +
             "а после удаления продолжаются с того же места. Анимации самого объекта не затрагиваются.")]
    public bool pauseAnimationsWhileSpawned = true;

    private GameObject spawnedObject;
    private bool wasSpawned;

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

        if (prefab == null)
        {
            Debug.LogError("<b>[SteamVR]</b> ToggleUIOnButton: не задан префаб (поле Prefab).", this);
            enabled = false;
            return;
        }

        if (cameraTransform == null && Camera.main != null)
            cameraTransform = Camera.main.transform;

        toggleAction.AddOnStateDownListener(OnButtonDown, inputSource);
    }

    private void Update()
    {
        // Если объект удалили извне — снимаем паузу, чтобы сцена не осталась замороженной.
        if (!wasSpawned || spawnedObject != null)
            return;

        wasSpawned = false;
        if (pauseAnimationsWhileSpawned)
            SceneAnimationPause.Resume();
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

    /// <summary>Первое нажатие — спавнит объект, второе — удаляет. Можно вызывать из UnityEvent.</summary>
    public void Toggle()
    {
        if (spawnedObject != null)
        {
            Destroy(spawnedObject);
            spawnedObject = null;
            wasSpawned = false;

            if (pauseAnimationsWhileSpawned)
                SceneAnimationPause.Resume();

            return;
        }

        Spawn();
    }

    private void Spawn()
    {
        if (cameraTransform == null)
        {
            if (Camera.main != null)
                cameraTransform = Camera.main.transform;
            else
            {
                Debug.LogError("<b>[SteamVR]</b> ToggleUIOnButton: не найдена камера (Camera.main).", this);
                return;
            }
        }

        // Направление «вперёд» в горизонтальной плоскости (XZ), без наклона головы.
        // Так объект оказывается ровно в Distance метрах по XZ от камеры,
        // даже если пользователь смотрит вверх или вниз.
        Vector3 flatForward = cameraTransform.forward;
        flatForward.y = 0f;

        if (flatForward.sqrMagnitude < 0.0001f)
        {
            // Камера смотрит строго вверх/вниз — берём её горизонтальный поворот.
            flatForward = Quaternion.Euler(0f, cameraTransform.eulerAngles.y, 0f) * Vector3.forward;
        }

        flatForward.Normalize();

        Vector3 flatRight = Vector3.Cross(Vector3.up, flatForward);

        Vector3 cameraPosition = cameraTransform.position;
        cameraPosition.y = 0f;

        // Смещение задаётся в горизонтальных осях камеры: X — вправо, Z — вперёд; Y — вверх.
        Vector3 position = cameraPosition
            + flatForward * (distance + positionOffset.z)
            + flatRight * positionOffset.x
            + Vector3.up * positionOffset.y;

        // Выравниваем объект по глобальной высоте камеры, убирая вертикальный перекос от наклона головы.
        if (lockHeightToCamera)
            position.y = cameraTransform.position.y;

        // Берём за основу поворот префаба и заменяем только те оси, которые выбраны для камеры.
        Vector3 euler = prefab.transform.eulerAngles;

        if (matchCameraRotation)
        {
            Vector3 cameraEuler = cameraTransform.eulerAngles;

            if (matchCameraRotationX) euler.x = cameraEuler.x;
            if (matchCameraRotationY) euler.y = cameraEuler.y;
            if (matchCameraRotationZ) euler.z = cameraEuler.z;
        }

        Quaternion rotation = Quaternion.Euler(euler);
        rotation *= Quaternion.Euler(rotationOffset);

        spawnedObject = Instantiate(prefab, position, rotation);
        spawnedObject.transform.localScale = Vector3.Scale(
            spawnedObject.transform.localScale, scaleMultiplier);
        wasSpawned = true;

        if (pauseAnimationsWhileSpawned)
            SceneAnimationPause.Pause(spawnedObject.transform);
    }
}
