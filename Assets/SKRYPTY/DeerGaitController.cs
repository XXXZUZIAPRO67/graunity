using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Movement;

[RequireComponent(typeof(CharacterController))]
public class DeerGaitController : MonoBehaviour
{
    [Header("Odwołania na scenie")]
    public ContinuousMoveProvider smoothMoveProvider; // Twój zwykły płynny chód
    public Transform cameraOffset;                   // Obiekt Camera Offset wewnątrz VR playyer
    public InputActionProperty moveInput;            // Ta sama akcja gałki co w Continuous Move Provider
    public AudioSource hoofAudioSource;              // Głośnik dla dźwięku kopyt

    [Header("Dźwięki kopyt (dodasz później)")]
    public AudioClip[] hoofClips;                    // Lista różnych odgłosów kopyt (losuje przy każdym kroku)

    [Header("Ustawienia chodu jelenia")]
    public bool isDeerModeActive = true;
    public float baseWalkSpeed = 1.4f;               // Wolny, spokojny chód jelenia
    public float stepFrequency = 2.2f;               // Ile kroków na sekundę
    public float headBobForwardBack = 0.018f;        // Ruch głowy przód-tył (w metrach - ok. 1.8 cm)
    public float headBobUpDown = 0.012f;             // Ruch głowy góra-dół (w metrach - ok. 1.2 cm)

    private CharacterController characterController;
    private float stepCycle = 0f;
    private Vector3 defaultCameraOffsetPos;
    private bool stepSoundPlayedThisHalfCycle = false;

    void Awake()
    {
        characterController = GetComponent<CharacterController>();
        if (cameraOffset != null)
            defaultCameraOffsetPos = cameraOffset.localPosition;
    }

    void OnEnable()
    {
        if (moveInput.action != null)
            moveInput.action.Enable();
    }

    void Start()
    {
        SetMovementMode(isDeerModeActive ? 1 : 0);
    }

    // Wywoływane z menu ustawień: 0 = Płynny chód, 1 = Chód jelenia
    public void SetMovementMode(int modeIndex)
    {
        isDeerModeActive = (modeIndex == 1);

        // Włączamy zwykły ContinuousMoveProvider tylko wtedy, gdy wybrano tryb 0 (Płynny)
        if (smoothMoveProvider != null)
            smoothMoveProvider.enabled = !isDeerModeActive;

        // Resetujemy pozycję kamery przy zmianie trybu
        if (cameraOffset != null)
            cameraOffset.localPosition = defaultCameraOffsetPos;
    }

    void Update()
    {
        if (!isDeerModeActive) return;

        Vector2 input = moveInput.action != null ? moveInput.action.ReadValue<Vector2>() : Vector2.zero;

        // Jeśli gracz wychyla gałkę ruchu
        if (input.sqrMagnitude > 0.05f)
        {
            // 1. Kierunek ruchu zgodny z tym, gdzie patrzy głowa jelenia
            Transform head = Camera.main != null ? Camera.main.transform : transform;
            Vector3 forward = Vector3.ProjectOnPlane(head.forward, Vector3.up).normalized;
            Vector3 right = Vector3.ProjectOnPlane(head.right, Vector3.up).normalized;
            Vector3 moveDir = (forward * input.y + right * input.x).normalized;

            // 2. Postęp cyklu kroku
            stepCycle += Time.deltaTime * stepFrequency * Mathf.PI * 2f;

            // Zamiast jednostajnej prędkości: lekkie przyspieszenie przy wykroku i zwolnienie przy postawieniu kopyta
            float stridePulse = 0.65f + 0.35f * Mathf.Abs(Mathf.Sin(stepCycle));
            Vector3 finalMove = moveDir * (baseWalkSpeed * input.magnitude * stridePulse);

            // Grawitacja, żeby jeleń trzymał się ścieżki
            if (!characterController.isGrounded)
                finalMove.y = -9.81f;

            characterController.Move(finalMove * Time.deltaTime);

            // 3. Ruch głowy jelenia: przód-tył (Cos) i góra-dół (Abs Sin)
            if (cameraOffset != null)
            {
                float zOffset = Mathf.Cos(stepCycle * 2f) * headBobForwardBack; // Kiwanie przód-tył na każdy krok
                float yOffset = Mathf.Abs(Mathf.Sin(stepCycle)) * headBobUpDown;
                Vector3 targetLocalPos = defaultCameraOffsetPos + new Vector3(0f, yOffset, zOffset);
                cameraOffset.localPosition = Vector3.Lerp(cameraOffset.localPosition, targetLocalPos, Time.deltaTime * 12f);
            }

            // 4. Wyzwolenie dźwięku kopyta w najniższym punkcie kroku
            float sinVal = Mathf.Sin(stepCycle);
            if (Mathf.Abs(sinVal) < 0.2f && !stepSoundPlayedThisHalfCycle)
            {
                PlayHoofSound();
                stepSoundPlayedThisHalfCycle = true;
            }
            else if (Mathf.Abs(sinVal) > 0.5f)
            {
                stepSoundPlayedThisHalfCycle = false;
            }
        }
        else
        {
            // Gdy jeleń stoi w miejscu — płynny powrót głowy do pozycji spoczynkowej
            stepCycle = 0f;
            if (cameraOffset != null)
            {
                cameraOffset.localPosition = Vector3.Lerp(cameraOffset.localPosition, defaultCameraOffsetPos, Time.deltaTime * 8f);
            }
        }
    }

    private void PlayHoofSound()
    {
        if (hoofAudioSource == null || hoofClips == null || hoofClips.Length == 0) return;

        int randomIndex = Random.Range(0, hoofClips.Length);
        hoofAudioSource.pitch = Random.Range(0.92f, 1.08f); // Lekka zmiana tonu, żeby kroki nie brzmiały identycznie
        hoofAudioSource.PlayOneShot(hoofClips[randomIndex]);
    }
}