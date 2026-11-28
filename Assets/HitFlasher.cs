using UnityEngine;
using System.Collections;

public class HitFlasher : MonoBehaviour
{
    [Header("Flash Settings")]
    public Color flashColor = Color.red;
    public float flashDuration = 0.15f;

    private Renderer[] renderers;
    private Color[][] originalColors;
    private Coroutine flashCoroutine;

    void Awake()
    {
        renderers = GetComponentsInChildren<Renderer>();

        if (renderers.Length == 0)
        {
            Debug.LogError($" [HitFlasher] No Renderers found on {gameObject.name} or its children!");
            return;
        }

        originalColors = new Color[renderers.Length][];
        for (int i = 0; i < renderers.Length; i++)
        {
            Material[] materials = renderers[i].materials;
            originalColors[i] = new Color[materials.Length];
            for (int j = 0; j < materials.Length; j++)
            {
                if (materials[j].HasProperty("_BaseColor"))
                {
                    originalColors[i][j] = materials[j].GetColor("_BaseColor");
                }
                else if (materials[j].HasProperty("_Color"))
                {
                    originalColors[i][j] = materials[j].GetColor("_Color");
                }
                else
                {
                    originalColors[i][j] = Color.white;
                }
            }
        }
    }

    public void Flash()
    {
        if (renderers == null || renderers.Length == 0) return;

        if (flashCoroutine != null)
        {
            StopCoroutine(flashCoroutine);
        }
        flashCoroutine = StartCoroutine(FlashSequence());
    }

    private IEnumerator FlashSequence()
    {
        SetModelColor(flashColor);

        yield return new WaitForSeconds(flashDuration);

        ResetModelColor();
    }

    private void SetModelColor(Color color)
    {
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] == null) continue;
            Material[] materials = renderers[i].materials;
            for (int j = 0; j < materials.Length; j++)
            {
                if (materials[j].HasProperty("_BaseColor"))
                    materials[j].SetColor("_BaseColor", color);
                else if (materials[j].HasProperty("_Color"))
                    materials[j].SetColor("_Color", color);
            }
        }
    }

    private void ResetModelColor()
    {
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] == null) continue;
            Material[] materials = renderers[i].materials;
            for (int j = 0; j < materials.Length; j++)
            {
                if (materials[j].HasProperty("_BaseColor"))
                    materials[j].SetColor("_BaseColor", originalColors[i][j]);
                else if (materials[j].HasProperty("_Color"))
                    materials[j].SetColor("_Color", originalColors[i][j]);
            }
        }
    }
}