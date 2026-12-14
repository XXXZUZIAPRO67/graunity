using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[RequireComponent(typeof(LineRenderer))]
public class SpiderMenuTrigger : MonoBehaviour
{
    [Header("Odwołania na scenie")]
    public GameObject spiderObject;     // TWOJA KULKA (pająk), która ma się pojawiać i chować
    public Transform antlerAnchor;      // Punkt startowy na porożu
    public GameObject settingsCanvas;   // Twój panel UI ustawień (SettingsCanvas)
    public InputActionProperty leftControllerButton; // Przycisk na lewym kontrolerze

    [Header("Ustawienia zjazdu pająka")]
    public float dropDistance = 0.35f;  // Jak nisko zjeżdża od rogu (w metrach)
    public float dropDuration = 0.6f;   // Czas zjazdu

    private LineRenderer webLine;
    private XRGrabInteractable grabInteractable;
    private bool isDeployed = false;
    private Coroutine moveCoroutine;

    void Awake()
    {
        webLine = GetComponent<LineRenderer>();

        if (spiderObject != null)
            grabInteractable = spiderObject.GetComponent<XRGrabInteractable>();

        // Ustawienia białej nici pajęczyny
        webLine.positionCount = 2;
        webLine.startWidth = 0.003f;
        webLine.endWidth = 0.003f;
        webLine.enabled = false;
    }

    void OnEnable()
    {
        if (leftControllerButton.action != null)
        {
            leftControllerButton.action.Enable();
            leftControllerButton.action.performed += OnLeftButtonPressed;
        }

        if (grabInteractable != null)
            grabInteractable.selectEntered.AddListener(OnSpiderGrabbed);
    }

    void OnDisable()
    {
        if (leftControllerButton.action != null)
            leftControllerButton.action.performed -= OnLeftButtonPressed;

        if (grabInteractable != null)
            grabInteractable.selectEntered.RemoveListener(OnSpiderGrabbed);
    }

    void Start()
    {
        // Na starcie chowamy kulkę, pajęczynę i menu (ale ten skrypt dalej działa!)
        if (spiderObject != null) spiderObject.SetActive(false);
        if (settingsCanvas != null) settingsCanvas.SetActive(false);
        webLine.enabled = false;
    }

    void LateUpdate()
    {
        // Gdy kulka wisi, rysujemy pajęczynę od rogu do kulki
        if (isDeployed && antlerAnchor != null && spiderObject != null && spiderObject.activeSelf)
        {
            webLine.SetPosition(0, antlerAnchor.position);
            webLine.SetPosition(1, spiderObject.transform.position);
        }
    }

    private void OnLeftButtonPressed(InputAction.CallbackContext context)
    {
        if (!isDeployed)
            DeploySpider();
        else
            HideSpiderAndMenu();
    }

    public void DeploySpider()
    {
        if (spiderObject == null || antlerAnchor == null) return;

        isDeployed = true;
        spiderObject.SetActive(true);
        webLine.enabled = true;

        if (moveCoroutine != null) StopCoroutine(moveCoroutine);
        moveCoroutine = StartCoroutine(AnimateDrop());
    }

    private IEnumerator AnimateDrop()
    {
        float timer = 0f;
        while (timer < dropDuration)
        {
            timer += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, timer / dropDuration);
            spiderObject.transform.position = antlerAnchor.position + Vector3.down * (dropDistance * t);
            yield return null;
        }
    }

    // Wywoła się, gdy gracz złapie kulkę przyciskiem Grab
    private void OnSpiderGrabbed(SelectEnterEventArgs args)
    {
        OpenSettings();
    }

    public void OpenSettings()
    {
        if (settingsCanvas != null)
            settingsCanvas.SetActive(true);
    }

    public void HideSpiderAndMenu()
    {
        isDeployed = false;
        webLine.enabled = false;
        if (settingsCanvas != null) settingsCanvas.SetActive(false);
        if (spiderObject != null) spiderObject.SetActive(false);
    }
}