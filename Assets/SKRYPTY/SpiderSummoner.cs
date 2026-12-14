using UnityEngine;
using UnityEngine.InputSystem;

public class SpiderSummoner : MonoBehaviour
{
    public SpiderMenuController spiderController;
    public InputActionProperty summonButton;

    void OnEnable()
    {
        if (summonButton.action != null)
        {
            summonButton.action.Enable();
            summonButton.action.performed += ctx => spiderController.SummonSpider();
        }
    }
}