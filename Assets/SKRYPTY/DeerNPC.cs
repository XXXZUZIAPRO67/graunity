using System.Collections;
using UnityEngine;

public class DeerNPC : MonoBehaviour
{
    [Header("Ustawienia ruchu")]
    public float walkSpeed = 2.5f;
    public float runSpeed = 6.5f;
    public float rotationSpeed = 5f;

    [Header("Opcjonalny Animator (zostaw puste, jeśli model nie ma animacji)")]
    public Animator animator;
    [Tooltip("Nazwa parametru Float w Animatorze sterującego prędkością (np. Speed)")]
    public string speedParamName = "Speed";

    private Coroutine currentMoveCoroutine;

    // 1. Wywołaj z StoryPoint: Jeleń podchodzi powoli na widok gracza
    public void WalkTo(Transform destination)
    {
        StartMoving(destination, walkSpeed, false);
    }

    // 2. Wywołaj z StoryPoint: Jeleń ucieka biegiem (np. w stronę łąki lub po strzale)
    public void RunTo(Transform destination)
    {
        StartMoving(destination, runSpeed, false);
    }

    // 3. Wywołaj z StoryPoint: Jeleń ucieka i znika w lesie po dotarciu na miejsce
    public void RunAndHide(Transform destination)
    {
        StartMoving(destination, runSpeed, true);
    }

    private void StartMoving(Transform destination, float speed, bool hideAtEnd)
    {
        if (destination == null) return;

        // Upewnij się, że jeleń jest widoczny na scenie
        gameObject.SetActive(true);

        if (currentMoveCoroutine != null)
        {
            StopCoroutine(currentMoveCoroutine);
        }
        currentMoveCoroutine = StartCoroutine(MoveRoutine(destination.position, speed, hideAtEnd));
    }

    private IEnumerator MoveRoutine(Vector3 targetPos, float speed, bool hideAtEnd)
    {
        if (animator != null && !string.IsNullOrEmpty(speedParamName))
        {
            animator.SetFloat(speedParamName, speed);
        }

        // Poruszaj się, dopóki jeleń nie dotrze blisko celu (ignorując różnicę wysokości Y)
        while (Vector2.Distance(new Vector2(transform.position.x, transform.position.z), new Vector2(targetPos.x, targetPos.z)) > 0.25f)
        {
            // Utrzymaj wysokość jelenia przy ziemi (lub dostosuj do terenu)
            Vector3 flatTarget = new Vector3(targetPos.x, transform.position.y, targetPos.z);
            Vector3 direction = (flatTarget - transform.position).normalized;

            if (direction != Vector3.zero)
            {
                Quaternion lookRotation = Quaternion.LookRotation(direction);
                transform.rotation = Quaternion.Slerp(transform.rotation, lookRotation, Time.deltaTime * rotationSpeed);
            }

            transform.position = Vector3.MoveTowards(transform.position, flatTarget, speed * Time.deltaTime);
            yield return null;
        }

        // Zatrzymaj animację biegu/chodu
        if (animator != null && !string.IsNullOrEmpty(speedParamName))
        {
            animator.SetFloat(speedParamName, 0f);
        }

        if (hideAtEnd)
        {
            gameObject.SetActive(false);
        }
    }
}