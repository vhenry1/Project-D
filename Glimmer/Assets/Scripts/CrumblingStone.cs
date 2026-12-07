using System.Collections;
using UnityEngine;

// A cracked floating stone (Level 3). It holds for a moment after you land on it, shakes,
// then drops away, and floats back into place a few seconds later.
[RequireComponent(typeof(Collider2D))]
public class CrumblingStone : MonoBehaviour
{
    [SerializeField] private float holdSeconds = 0.7f;
    [SerializeField] private float returnSeconds = 3f;

    private Collider2D solid;
    private SpriteRenderer[] sprites;
    private Color[] colors;
    private Vector3 home;
    private bool crumbling;

    private void Awake()
    {
        solid = GetComponent<Collider2D>();
        sprites = GetComponentsInChildren<SpriteRenderer>();
        colors = new Color[sprites.Length];
        for (int i = 0; i < sprites.Length; i++) colors[i] = sprites[i].color;
        home = transform.position;
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (crumbling || !collision.collider.CompareTag("Player")) return;
        // Only when landing on top, not bumping the side or the bottom.
        if (collision.collider.bounds.min.y >= solid.bounds.max.y - 0.15f)
        {
            StartCoroutine(Crumble());
        }
    }

    private IEnumerator Crumble()
    {
        crumbling = true;
        for (float t = 0f; t < holdSeconds; t += Time.deltaTime)
        {
            float shake = 0.06f * (t / holdSeconds);
            transform.position = home + new Vector3(Random.Range(-shake, shake), Random.Range(-shake, shake), 0f);
            yield return null;
        }

        solid.enabled = false;
        for (float t = 0f; t < 0.6f; t += Time.deltaTime)
        {
            transform.position = home + Vector3.down * (t * t * 12f);
            SetAlpha(1f - t / 0.6f);
            yield return null;
        }
        SetAlpha(0f);

        yield return new WaitForSeconds(returnSeconds);
        transform.position = home;
        solid.enabled = true;
        for (float t = 0f; t < 0.5f; t += Time.deltaTime)
        {
            SetAlpha(t / 0.5f);
            yield return null;
        }
        SetAlpha(1f);
        crumbling = false;
    }

    private void SetAlpha(float alpha)
    {
        for (int i = 0; i < sprites.Length; i++)
        {
            Color c = colors[i];
            c.a *= alpha;
            sprites[i].color = c;
        }
    }
}
