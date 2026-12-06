using UnityEngine;
using UnityEngine.Events;
using Valve.VR.InteractionSystem;

/// <summary>
/// Телепортирует VR-игрока (риг SteamVR) в указанный GameObject.
///
/// После телепорта камера (HMD) оказывается в позиции Target, а её поворот
/// по оси Y (yaw) совпадает с поворотом Target. Наклон и крен не трогаются,
/// чтобы не наклонять VR-риг игрока.
/// Чтобы это работало при активном трекинге, поворачивается не сама камера,
/// а tracking origin игрока: HMD остаётся отслеживаемым и может свободно
/// вращаться головой после телепорта.
///
/// Компонент можно повесить на кнопку или объект-телепорт и вызвать
/// Teleport() из UnityEvent (OnClick), либо дёрнуть
/// PlayerTeleporter.TeleportPlayer(target) из любого места кода.
/// </summary>
[AddComponentMenu("VR/Player Teleporter")]
[DisallowMultipleComponent]
public class PlayerTeleporter : MonoBehaviour
{
    [Header("Куда телепортировать")]
    [Tooltip("Целевой объект. После телепорта камера окажется в его позиции " +
             "и с его поворотом.")]
    [SerializeField] private Transform target;

    [Tooltip("Если Target не задан, использовать объект, на котором висит этот компонент.")]
    [SerializeField] private bool useSelfWhenTargetMissing = true;

    [Header("Ориентация")]
    [Tooltip("Совместить поворот камеры с поворотом Target только по оси Y (yaw), без наклона и крена.")]
    [SerializeField] private bool matchRotation = true;

    [Tooltip("Учитывать высоту Target. Если выключено, меняется только позиция на полу, " +
             "а текущая высота головы сохраняется.")]
    [SerializeField] private bool matchHeight = true;

    [Header("События")]
    [Tooltip("Вызывается после успешного телепорта (например, для звука или затемнения).")]
    [SerializeField] private UnityEvent onTeleported;

    /// <summary>Целевой объект телепорта.</summary>
    public Transform Target
    {
        get { return target; }
        set { target = value; }
    }

    /// <summary>
    /// Телепортирует игрока в Target. Если Target не задан — в объект с этим компонентом.
    /// Удобно вешать на OnClick кнопки.
    /// </summary>
    [ContextMenu("Телепортировать игрока")]
    public void Teleport()
    {
        Transform destination = target != null
            ? target
            : (useSelfWhenTargetMissing ? transform : null);

        TeleportTo(destination);
    }

    /// <summary>Телепортирует игрока в произвольный Transform с настройками из инспектора.</summary>
    public void TeleportTo(Transform destination)
    {
        if (TeleportPlayer(destination, matchRotation, matchHeight))
        {
            if (onTeleported != null)
                onTeleported.Invoke();
        }
    }

    /// <summary>
    /// Статическая версия телепорта: ставит камеру игрока в позицию destination
    /// и (при rotateToTarget) совмещает её поворот по оси Y с поворотом destination.
    /// </summary>
    public static bool TeleportPlayer(Transform destination, bool rotateToTarget = true, bool useTargetHeight = true)
    {
        if (destination == null)
        {
            Debug.LogError("PlayerTeleporter: не задан целевой объект телепорта.");
            return false;
        }

        Player player = Player.instance;
        if (player == null)
        {
            Debug.LogError("PlayerTeleporter: в сцене не найден Player (SteamVR Interaction System).");
            return false;
        }

        Transform origin = player.trackingOriginTransform;
        Transform hmd = player.hmdTransform;
        if (origin == null || hmd == null)
        {
            Debug.LogError("PlayerTeleporter: у Player не заданы trackingOriginTransform или hmdTransform.", player);
            return false;
        }

        // CharacterController лучше отключить на время переноса, иначе он может
        // «отменить» изменение позиции своим внутренним состоянием.
        CharacterController controller = player.GetComponentInChildren<CharacterController>(true);
        bool controllerWasEnabled = controller != null && controller.enabled;
        if (controllerWasEnabled)
            controller.enabled = false;

        // Поворачиваем tracking origin так, чтобы мировая ориентация камеры по Y
        // совпала с ориентацией Target. Наклон/крен не трогаем, иначе VR-риг наклонится.
        // Саму камеру трогать нельзя — её задаёт трекинг.
        if (rotateToTarget)
        {
            float deltaYaw = destination.eulerAngles.y - hmd.eulerAngles.y;
            origin.RotateAround(hmd.position, Vector3.up, deltaYaw);
        }

        // После поворота камера сместилась — компенсируем это переносом рига,
        // чтобы камера попала точно в позицию Target.
        Vector3 offset = destination.position - hmd.position;
        if (!useTargetHeight)
            offset.y = 0f;

        origin.position += offset;

        if (controllerWasEnabled)
            controller.enabled = true;

        // Чтобы коллайдеры и CharacterController сразу увидели новую позицию.
        Physics.SyncTransforms();
        return true;
    }
}
