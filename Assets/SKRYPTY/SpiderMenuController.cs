using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

public class SpiderMenuController : MonoBehaviour
{
    [Header("Odwołania na scenie")]
    public Transform antlerAnchor;          // Punkt na porożu, z którego zwisa pająk
    public GameObject webHandleObject;      // Osobny obiekt supełka (NIE dziecko pająka!)
    public LineRenderer webLine;            // LineRenderer na tym obiekcie
    public GameObject settingsCanvas;       // Panel ustawień (SettingsCanvas)
    public GameObject settingsLabel;        // Napis "Settings" nad pająkiem (gdy wisi na rogu)

    [Header("Ustawienia pozycji i wyciągania")]
    public float hangDistance = 0.45f;      // Jak nisko pod rogiem wisi pająk przed złapaniem
    public float labelHeightOffset = 0.08f; // Jak wysoko nad pająkiem unosi się napis "Settings"
    public Vector3 webHandleOffset = new Vector3(0f, 0f, -0.15f); // Przesunięcie supełka względem pająka
    public float pullDistanceToOpen = 0.20f; // Na ile metrów trzeba rozciągnąć nitkę, by otworzyć UI
    public float canvasDropOffset = 0.05f;  // Jak nisko pod nitką rozwija się panel

    private XRGrabInteractable spiderGrab;
    private XRGrabInteractable handleGrab;
    private IXRSelectInteractor spiderHand;   // Zapamiętujemy rękę trzymającą pająka
    private Rigidbody rb;
    private bool isHeld = false;
    private bool isHandleHeld = false;
    private bool isHanging = false;
    private bool isMenuOpen = false;
    private bool wasThrown = false;
    private Vector3 initialSpiderScale;
    private Vector3 initialHandleScale;
    private Vector3 fullCanvasScale;

    void Awake()
    {
        spiderGrab = GetComponent<XRGrabInteractable>();
        rb = GetComponent<Rigidbody>();
        initialSpiderScale = transform.localScale;

        if (webHandleObject != null)
        {
            handleGrab = webHandleObject.GetComponent<XRGrabInteractable>();
            initialHandleScale = webHandleObject.transform.localScale;
        }

        if (webLine != null)
        {
            webLine.positionCount = 2;
            webLine.startWidth = 0.003f;
            webLine.endWidth = 0.003f;
        }

        if (settingsCanvas != null)
            fullCanvasScale = settingsCanvas.transform.localScale;
    }

    void OnEnable()
    {
        if (spiderGrab != null)
        {
            spiderGrab.selectEntered.AddListener(OnGrabbed);
            spiderGrab.selectExited.AddListener(OnReleased);
        }

        if (handleGrab != null)
        {
            handleGrab.selectEntered.AddListener(OnHandleGrabbed);
            handleGrab.selectExited.AddListener(OnHandleReleased);
        }
    }

    void OnDisable()
    {
        if (spiderGrab != null)
        {
            spiderGrab.selectEntered.RemoveListener(OnGrabbed);
            spiderGrab.selectExited.RemoveListener(OnReleased);
        }

        if (handleGrab != null)
        {
            handleGrab.selectEntered.RemoveListener(OnHandleGrabbed);
            handleGrab.selectExited.RemoveListener(OnHandleReleased);
        }
    }

    void Start()
    {
        HideAll();
    }

    void LateUpdate()
    {
        if (!gameObject.activeSelf) return;

        // 1. Gdy wisi na rogu — rysuje nitkę do poroża i utrzymuje napis
        if (isHanging && !isHeld && !wasThrown && antlerAnchor != null)
        {
            if (webLine != null)
            {
                webLine.enabled = true;
                webLine.SetPosition(0, antlerAnchor.position);
                webLine.SetPosition(1, transform.position);
            }

            if (settingsLabel != null && settingsLabel.activeSelf)
            {
                settingsLabel.transform.position = transform.position + Vector3.up * labelHeightOffset;
                if (Camera.main != null)
                {
                    Vector3 lookDir = settingsLabel.transform.position - Camera.main.transform.position;
                    if (lookDir.sqrMagnitude > 0.001f)
                        settingsLabel.transform.rotation = Quaternion.LookRotation(lookDir);
                }
            }
        }

        // 2. Gdy trzymasz pająka w ręce
        if (isHeld && webHandleObject != null && webHandleObject.activeSelf)
        {
            Vector3 handleAnchorWorldPos = transform.position + (transform.rotation * webHandleOffset);

            // Dopóki druga ręka NIE złapała supełka — supełek jest przyklejony do odwłoka
            if (!isHandleHeld && !isMenuOpen)
            {
                webHandleObject.transform.position = handleAnchorWorldPos;
                webHandleObject.transform.rotation = transform.rotation;
                webHandleObject.transform.localScale = initialHandleScale;
            }

            // Rysujemy pajęczynę od odwłoka pająka do supełka
            if (webLine != null)
            {
                webLine.enabled = true;
                webLine.SetPosition(0, handleAnchorWorldPos);
                webLine.SetPosition(1, webHandleObject.transform.position);
            }

            float dist = Vector3.Distance(handleAnchorWorldPos, webHandleObject.transform.position);
            if (!isMenuOpen && isHandleHeld && dist >= pullDistanceToOpen)
            {
                OpenMenu();
            }
        }

        // 3. Gdy menu jest otwarte — trzyma się pod nitką i patrzy na gracza
        if (isMenuOpen && settingsCanvas != null && webHandleObject != null)
        {
            Vector3 handleAnchorWorldPos = transform.position + (transform.rotation * webHandleOffset);
            Vector3 mid = (handleAnchorWorldPos + webHandleObject.transform.position) * 0.5f;
            settingsCanvas.transform.position = mid + Vector3.down * canvasDropOffset;

            if (Camera.main != null)
            {
                Vector3 dir = settingsCanvas.transform.position - Camera.main.transform.position;
                dir.y = 0;
                if (dir.sqrMagnitude > 0.001f)
                    settingsCanvas.transform.rotation = Quaternion.LookRotation(dir);
            }
        }
    }

    public void SummonSpider()
    {
        isHanging = true;
        isHeld = false;
        isHandleHeld = false;
        isMenuOpen = false;
        wasThrown = false;
        spiderHand = null;

        rb.isKinematic = true;
        rb.useGravity = false;

        if (antlerAnchor != null)
        {
            transform.SetParent(null);
            transform.localScale = initialSpiderScale;
            transform.position = antlerAnchor.position + Vector3.down * hangDistance;
            transform.SetParent(antlerAnchor, true);
        }

        if (webHandleObject != null) webHandleObject.SetActive(false);
        if (settingsCanvas != null) settingsCanvas.SetActive(false);
        if (settingsLabel != null) settingsLabel.SetActive(true);

        gameObject.SetActive(true);
    }

    private void OnGrabbed(SelectEnterEventArgs args)
    {
        isHeld = true;
        isHanging = false;
        wasThrown = false;
        spiderHand = args.interactorObject;

        transform.SetParent(null);
        transform.localScale = initialSpiderScale;

        if (settingsLabel != null) settingsLabel.SetActive(false);

        if (webHandleObject != null)
        {
            webHandleObject.SetActive(true);
            webHandleObject.transform.localScale = initialHandleScale;
            webHandleObject.transform.position = transform.position + (transform.rotation * webHandleOffset);
        }
    }

    private void OnReleased(SelectExitEventArgs args)
    {
        if (args.interactorObject == spiderHand)
        {
            isHeld = false;
            isHandleHeld = false;
            wasThrown = true;
            spiderHand = null;

            if (settingsLabel != null) settingsLabel.SetActive(false);
            if (webHandleObject != null) webHandleObject.SetActive(false);
            if (webLine != null) webLine.enabled = false;

            rb.isKinematic = false;
            rb.useGravity = true;
        }
    }

    private void OnHandleGrabbed(SelectEnterEventArgs args)
    {
        if (args.interactorObject == spiderHand)
        {
            if (handleGrab != null && handleGrab.interactionManager != null)
                handleGrab.interactionManager.SelectExit(args.interactorObject, handleGrab);
            return;
        }

        isHandleHeld = true;
        if (webHandleObject != null)
            webHandleObject.transform.localScale = initialHandleScale;
    }

    private void OnHandleReleased(SelectExitEventArgs args)
    {
        if (args.interactorObject != spiderHand)
            isHandleHeld = false;
    }

    private void OpenMenu()
    {
        isMenuOpen = true;
        if (settingsCanvas != null)
        {
            settingsCanvas.SetActive(true);
            StartCoroutine(UnrollRoutine());
        }
    }

    private IEnumerator UnrollRoutine()
    {
        float t = 0f;
        while (t < 0.3f)
        {
            t += Time.deltaTime;
            float factor = Mathf.SmoothStep(0f, 1f, t / 0.3f);
            settingsCanvas.transform.localScale = new Vector3(fullCanvasScale.x, fullCanvasScale.y * factor, fullCanvasScale.z);
            yield return null;
        }
        settingsCanvas.transform.localScale = fullCanvasScale;
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("Hand") || collision.gameObject.CompareTag("Player"))
            return;

        if (wasThrown && !isHeld)
        {
            HideAll();
        }
    }

    public void HideAll()
    {
        transform.SetParent(null);
        transform.localScale = initialSpiderScale;
        isHanging = false;
        isHeld = false;
        isHandleHeld = false;
        isMenuOpen = false;
        wasThrown = false;
        spiderHand = null;

        if (webLine != null) webLine.enabled = false;
        if (webHandleObject != null) webHandleObject.SetActive(false);
        if (settingsCanvas != null) settingsCanvas.SetActive(false);
        if (settingsLabel != null) settingsLabel.SetActive(false);
        gameObject.SetActive(false);
    }
}