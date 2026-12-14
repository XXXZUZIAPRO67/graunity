using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Rendering;

// Pomocnicza klasa pozwalająca ustawić parametry dla każdego dźwięku osobno w Inspektorze
[System.Serializable]
public class SoundItem
{
    public AudioClip clip;
    [Range(0f, 1f)]
    public float volume = 0.7f;
    public bool loop = true;
}

public class StoryPoint : MonoBehaviour
{
    [Header("1. Kolejność punktów")]
    public GameObject nextStoryPoint;
    public bool disableAfterTrigger = true;

    [Header("2. Zmiana klimatu (Global Volume)")]
    public Volume targetVolume;
    public Volume previousVolume;
    public float transitionDuration = 2.5f;

    [Header("3. Dźwięki dla TEGO punktu (dodaj dowolną liczbę)")]
    [Tooltip("Zaznacz, jeśli dźwięki z poprzedniego punktu mają się wyłączyć po wejściu tutaj")]
    public bool stopPreviousSounds = true;
    public List<SoundItem> sounds = new List<SoundItem>();

    [Header("4. Dodatkowe akcje w Inspektorze")]
    public UnityEvent onPlayerEnter;

    // Lista przechowująca aktywne odtwarzacze tego punktu, żeby kolejny punkt mógł je zatrzymać
    private List<AudioSource> activeSources = new List<AudioSource>();
    private bool hasTriggered = false;

    private void OnTriggerEnter(Collider other)
    {
        if (!hasTriggered && other.CompareTag("Player"))
        {
            hasTriggered = true;

            // 1. Płynna zmiana kolorów (Global Volume)
            if (targetVolume != null)
            {
                StartCoroutine(FadeVolumes());
            }

            // 2. Zatrzymanie dźwięków z poprzedniego punktu (jeśli zaznaczono)
            if (stopPreviousSounds)
            {
                StopAllOtherStorySounds();
            }

            // 3. Uruchomienie wszystkich dźwięków z listy tego punktu
            PlayPointSounds();

            // 4. Dodatkowe akcje
            onPlayerEnter.Invoke();

            // 5. Odblokowanie kolejnego punktu
            if (nextStoryPoint != null)
            {
                nextStoryPoint.SetActive(true);
            }

            // 6. Wyłączenie triggera
            if (disableAfterTrigger)
            {
                GetComponent<Collider>().enabled = false;
            }
        }
    }

    private void PlayPointSounds()
    {
        foreach (SoundItem item in sounds)
        {
            if (item.clip != null)
            {
                // Tworzy osobny kanał audio dla każdego dźwięku na liście
                AudioSource source = gameObject.AddComponent<AudioSource>();
                source.clip = item.clip;
                source.volume = item.volume;
                source.loop = item.loop;
                source.spatialBlend = 0f; // 0 = dźwięk 2D (tło słyszalne równomiernie w słuchawkach VR)
                source.Play();

                activeSources.Add(source);
            }
        }
    }

    private void StopAllOtherStorySounds()
    {
        // Znajduje wszystkie punkty na scenie i wyłącza ich dźwięki (poza obecnym)
        StoryPoint[] allPoints = FindObjectsByType<StoryPoint>(FindObjectsSortMode.None);
        foreach (StoryPoint point in allPoints)
        {
            if (point != this)
            {
                point.StopMySounds();
            }
        }
    }

    public void StopMySounds()
    {
        foreach (AudioSource source in activeSources)
        {
            if (source != null)
            {
                source.Stop();
            }
        }
        activeSources.Clear();
    }

    private IEnumerator FadeVolumes()
    {
        float timer = 0f;
        float startPrevWeight = previousVolume != null ? previousVolume.weight : 0f;

        while (timer < transitionDuration)
        {
            timer += Time.deltaTime;
            float progress = timer / transitionDuration;

            targetVolume.weight = Mathf.Lerp(0f, 1f, progress);

            if (previousVolume != null)
            {
                previousVolume.weight = Mathf.Lerp(startPrevWeight, 0f, progress);
            }

            yield return null;
        }

        targetVolume.weight = 1f;
        if (previousVolume != null) previousVolume.weight = 0f;
    }
}