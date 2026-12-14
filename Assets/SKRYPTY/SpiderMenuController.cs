using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public class SpiderMenuController : MonoBehaviour
{
    [Header("Odwołania na scenie")]
    public Transform antlerAnchor;          // Punkt na porożu, z którego zwisa pająk
    public GameObject webHandleObject;      // Osobny obiekt supełka (NIE dziecko pająka!)
    public LineRenderer webLine;            // LineRenderer na tym obiekcie
    public GameObject settingsCanvas;       // Panel ustawień (SettingsCanvas)
    public GameObject settingsLabel;        // Napis "Settings" nad pająkiem (gdy wisi na rogu)

    [Header("Ustawienia")]
    public float hangDistance = 0.25f;      // Jak nisko pod rogiem wisi pająk przed złapaniem
    public float labelHeightOffset = 0.08f; // Jak wysoko nad pająkiem unosi się napis "Settings"
    public float pullDistanceToOpen = 0.20f; // Na ile metrów trzeba rozciągnąć nitkę, by otworzyć UI
    public float canvasDropOffset = 0.35f;  // Jak nisko pod nitką rozwija się panel

    private XRGrabInteractable spiderGrab;
    private Rigidbody rb;
    private bool isHeld = false;
    private bool isHanging = false;
    private bool isMenuOpen = false;
    private bool wasThrown = false;
    private Vector3 fullCanvasScale;

    void Awake()
    {
        spiderGrab = GetComponent<XRGrabInteractable>();
        rb = GetComponent<Rigidbody>();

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
    }

    void OnDisable()
    {
        if (spiderGrab != null)
        {
            spiderGrab.selectEntered.RemoveListener(OnGrabbed);
            spiderGrab.selectExited.RemoveListener(OnReleased);
        }
    }

    void Start()
    {
        HideAll();
    }

    void LateUpdate()
    {
        if (!gameObject.activeSelf) return;

        // 1. Gdy pająk wisi na rogu — podąża za głową, rysuje nitkę i utrzymuje napis "Settings" nad sobą
        if (isHanging && !isHeld && !wasThrown && antlerAnchor != null)
        {
            transform.position = antlerAnchor.position + Vector3.down * hangDistance;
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

        // 2. Gdy trzymasz pająka w ręce — rysujemy nitkę do uchwytu w drugiej ręce
        if (isHeld && webHandleObject != null && webHandleObject.activeSelf)
        {
            if (webLine != null)
            {
                webLine.enabled = true;
                webLine.SetPosition(0, transform.position);
                webLine.SetPosition(1, webHandleObject.transform.position);
            }

            float dist = Vector3.Distance(transform.position, webHandleObject.transform.position);
            if (!isMenuOpen && dist >= pullDistanceToOpen)
            {
                OpenMenu();
            }
        }

        // 3. Gdy menu jest otwarte — trzyma się pod nitką i patrzy na gracza
        if (isMenuOpen && settingsCanvas != null && webHandleObject != null)
        {
            Vector3 mid = (transform.position + webHandleObject.transform.position) * 0.5f;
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
        isMenuOpen = false;
        wasThrown = false;

        rb.isKinematic = true;
        rb.useGravity = false;

        if (webHandleObject != null) webHandleObject.SetActive(false);
        if (settingsCanvas != null) settingsCanvas.SetActive(false);
        if (settingsLabel != null) settingsLabel.SetActive(true); // Włączamy napis nad pająkiem

        gameObject.SetActive(true);
    }

    private void OnGrabbed(SelectEnterEventArgs args)
    {
        isHeld = true;
        isHanging = false;
        wasThrown = false;

        // Chowamy napis "Settings", bo gracz już złapał pająka
        if (settingsLabel != null) settingsLabel.SetActive(false);

        if (webHandleObject != null)
        {
            webHandleObject.SetActive(true);
            webHandleObject.transform.position = transform.position + Vector3.right * 0.05f;
        }
    }

    private void OnReleased(SelectExitEventArgs args)
    {
        isHeld = false;
        wasThrown = true;

        if (settingsLabel != null) settingsLabel.SetActive(false);
        if (webHandleObject != null) webHandleObject.SetActive(false);
        if (webLine != null) webLine.enabled = false;

        rb.isKinematic = false;
        rb.useGravity = true;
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
        isHanging = false;
        isHeld = false;
        isMenuOpen = false;
        wasThrown = false;

        if (webLine != null) webLine.enabled = false;
        if (webHandleObject != null) webHandleObject.SetActive(false);
        if (settingsCanvas != null) settingsCanvas.SetActive(false);
        if (settingsLabel != null) settingsLabel.SetActive(false);
        gameObject.SetActive(false);
    }
}