using System.Collections.Generic;
using UnityEngine;

public class DeerNPC : MonoBehaviour
{
    [Header("Prędkości ruchu")]
    public float szybkoscChodu = 3f;
    public float szybkoscUcieczki = 6.5f;

    [Header("Gracz i dystans ucieczki")]
    [Tooltip("Przeciągnij tu Main Camera (głowę gracza VR)")]
    public Transform gracz;
    [Tooltip("Na ile metrów gracz musi podejść do jelenia, żeby ten znowu uciekł dalej")]
    public float dystansPodejsciaGracza = 3.5f;

    [Header("Trasa jelenia (lista chorągiewek po kolei)")]
    public List<Transform> przystanki = new List<Transform>();

    private int aktualnyIndeks = -1;
    private bool czyBiegnie = false;
    private bool czekaNaGracza = false;

    void Update()
    {
        if (aktualnyIndeks < 0 || aktualnyIndeks >= przystanki.Count || gracz == null)
            return;

        Transform cel = przystanki[aktualnyIndeks];
        if (cel == null) return;

        // 1. Jeleń biegnie/idzie do aktualnej chorągiewki
        if (czyBiegnie)
        {
            float predkosc = (aktualnyIndeks == 0) ? szybkoscChodu : szybkoscUcieczki;
            transform.position = Vector3.MoveTowards(transform.position, cel.position, predkosc * Time.deltaTime);

            // Obracanie się przodem w stronę ruchu
            Vector3 kierunekRuchu = new Vector3(cel.position.x, transform.position.y, cel.position.z);
            transform.LookAt(kierunekRuchu);

            // Sprawdzamy, czy dotarł do chorągiewki
            if (Vector3.Distance(transform.position, cel.position) < 0.25f)
            {
                czyBiegnie = false;
                czekaNaGracza = true;
            }
        }
        // 2. Jeleń stoi na przystanku, patrzy na gracza i czeka, aż podejdziesz
        else if (czekaNaGracza)
        {
            // Cały czas obraca się w stronę gracza
            Vector3 kierunekNaGracza = new Vector3(gracz.position.x, transform.position.y, gracz.position.z);
            transform.LookAt(kierunekNaGracza);

            // Jeśli są jeszcze kolejne chorągiewki na liście i gracz podszedł wystarczająco blisko
            if (aktualnyIndeks < przystanki.Count - 1)
            {
                float odlegloscDoGracza = Vector3.Distance(transform.position, gracz.position);
                if (odlegloscDoGracza <= dystansPodejsciaGracza)
                {
                    czekaNaGracza = false;
                    aktualnyIndeks++; // Przełącz na kolejną chorągiewkę
                    czyBiegnie = true;
                }
            }
        }
    }

    // Wywołaj tę funkcję w swoim Punkcie 1 (w On Player Enter), żeby rozpocząć prowadzenie!
    public void RozpocznijProwadzenie()
    {
        if (przystanki.Count == 0) return;

        gameObject.SetActive(true);
        aktualnyIndeks = 0;
        czyBiegnie = true;
        czekaNaGracza = false;
    }
}