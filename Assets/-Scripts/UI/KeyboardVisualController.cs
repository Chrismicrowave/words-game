using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class KeyboardVisualController : MonoBehaviour
{
    [Serializable]
    public struct KeyMapping
    {
        public KeyCode keyCode;
        public Image keyImage;
    }

    [Serializable]
    private sealed class SkinArtwork
    {
        public string skinId;
        public Sprite body;
        public Sprite key;
        public Sprite unusedKey;
        public Sprite heldKey;
    }

    private sealed class KeyVisual
    {
        public readonly Image Image;
        public readonly Sprite OriginalSprite;
        public readonly Color OriginalColor;
        public readonly TMP_Text[] Legends;
        public bool Held;
        public Color? CustomColor;
        public Color? FlashColor;
        public Coroutine FlashRoutine;

        public KeyVisual(Image image)
        {
            Image = image;
            OriginalSprite = image.sprite;
            OriginalColor = image.color;
            Legends = image.GetComponentsInChildren<TMP_Text>(true);
        }
    }

    [SerializeField] private List<KeyMapping> keyMappings = new();
    [SerializeField, Tooltip("Optional sliced sprites for an existing skin ID.")]
    private SkinArtwork[] skinArtwork = Array.Empty<SkinArtwork>();

    private readonly Dictionary<KeyCode, KeyVisual> keys = new();
    private readonly List<KeyVisual> unusedKeys = new();
    private Image body;
    private Sprite originalBodySprite;
    private GameStateManager gameState;
    private KeyboardSkin skin;
    private SkinArtwork artwork;
    private string appliedSkinId;

    private void Awake()
    {
        body = GetComponent<Image>();
        originalBodySprite = body != null ? body.sprite : null;

        var mappedImages = new HashSet<Image>();
        var mappedSprites = new HashSet<Sprite>();
        foreach (KeyMapping mapping in keyMappings)
        {
            if (mapping.keyImage == null)
                continue;

            keys[mapping.keyCode] = new KeyVisual(mapping.keyImage);
            mappedImages.Add(mapping.keyImage);
            mappedSprites.Add(mapping.keyImage.sprite);
        }

        // The scene's unmapped keys use the same sprite as playable keys.
        // Check only direct children so graphics such as the Enter icon keep their colors.
        foreach (Transform child in transform)
        {
            if (child.TryGetComponent(out Image image) && image.sprite != null
                && !mappedImages.Contains(image) && mappedSprites.Contains(image.sprite))
                unusedKeys.Add(new KeyVisual(image));
        }
    }

    private void OnEnable()
    {
        AppearanceSettings.Changed += RefreshSkin;
        RefreshSkin();
        BindGameState();
    }

    private void Start()
    {
        // The service's Awake can run after our first OnEnable.
        BindGameState();
    }

    private void OnDisable()
    {
        AppearanceSettings.Changed -= RefreshSkin;
        if (gameState != null)
        {
            gameState.OnStepProcessed -= HandleStepProcessed;
            gameState.OnPhaseCompleted -= ResetAllKeys;
            gameState.OnPhaseRestarted -= ResetAllKeys;
            gameState.OnGameReset -= ResetAllKeys;
            gameState = null;
        }

        ResetAllKeys();
    }

    private void BindGameState()
    {
        if (gameState != null)
            return;

        gameState = Services.Get<GameStateManager>();
        if (gameState == null)
            return;

        gameState.OnStepProcessed += HandleStepProcessed;
        gameState.OnPhaseCompleted += ResetAllKeys;
        gameState.OnPhaseRestarted += ResetAllKeys;
        gameState.OnGameReset += ResetAllKeys;
    }

    private void RefreshSkin()
    {
        string id = AppearanceSettings.KeyboardId;
        if (skin != null && appliedSkinId == id)
            return;

        appliedSkinId = id;
        skin = KeyboardSkin.For(id);
        artwork = skinArtwork == null ? null
            : Array.Find(skinArtwork, item => item != null && item.skinId == id);
        if (body != null)
        {
            body.sprite = artwork?.body ?? originalBodySprite;
            body.color = skin.Body;
        }

        foreach (KeyVisual key in unusedKeys)
        {
            if (key.Image == null)
                continue;

            key.Image.sprite = artwork?.unusedKey ?? artwork?.key ?? key.OriginalSprite;
            // The original keyboard has two slightly different tints for inactive keys.
            key.Image.color = id == AppearanceSettings.DefaultKeyboardId ? key.OriginalColor : skin.Unused;
            ApplyLegendColor(key, skin.Legend);
        }

        foreach (KeyVisual key in keys.Values)
            RenderKey(key);
    }

    private void HandleStepProcessed(StepResult result, Step step)
    {
        if (result == StepResult.Failed || !keys.TryGetValue(step.Key, out KeyVisual key))
            return;

        key.Held = step.Action == StepAction.Hold;
        key.CustomColor = null;
        RenderKey(key);
    }

    public void SetKeyColor(KeyCode keyCode, Color color)
    {
        if (!keys.TryGetValue(keyCode, out KeyVisual key))
            return;

        key.CustomColor = color;
        RenderKey(key);
    }

    public void ResetAllKeys()
    {
        foreach (KeyVisual key in keys.Values)
        {
            CancelFlash(key);
            key.Held = false;
            key.CustomColor = null;
            RenderKey(key);
        }
    }

    public void FlashKey(KeyCode keyCode, Color color, float duration = 0.15f)
    {
        if (!isActiveAndEnabled || duration <= 0 || !keys.TryGetValue(keyCode, out KeyVisual key))
            return;

        CancelFlash(key);
        key.FlashColor = color;
        RenderKey(key);
        key.FlashRoutine = StartCoroutine(EndFlash(key, duration));
    }

    private IEnumerator EndFlash(KeyVisual key, float duration)
    {
        yield return new WaitForSeconds(duration);
        key.FlashRoutine = null;
        key.FlashColor = null;
        RenderKey(key);
    }

    private void CancelFlash(KeyVisual key)
    {
        if (key.FlashRoutine != null)
            StopCoroutine(key.FlashRoutine);

        key.FlashRoutine = null;
        key.FlashColor = null;
    }

    private void RenderKey(KeyVisual key)
    {
        if (skin == null || key.Image == null)
            return;

        Sprite stateSprite = key.Held ? artwork?.heldKey : null;
        key.Image.sprite = stateSprite ?? artwork?.key ?? key.OriginalSprite;
        Color? temporaryColor = key.FlashColor ?? key.CustomColor;
        key.Image.color = temporaryColor ?? (key.Held ? skin.Held : skin.Key);
        Color legend = temporaryColor.HasValue
            ? LegendFor(temporaryColor.Value)
            : (key.Held ? skin.HeldLegend : skin.Legend);
        ApplyLegendColor(key, legend);
    }

    private static void ApplyLegendColor(KeyVisual key, Color color)
    {
        foreach (TMP_Text legend in key.Legends)
            if (legend != null)
                legend.color = color;
    }

    private static Color LegendFor(Color background)
    {
        Color linear = background.linear;
        float luminance = 0.2126f * linear.r + 0.7152f * linear.g + 0.0722f * linear.b;
        return luminance > 0.18f ? new Color32(24, 25, 28, 255) : Color.white;
    }
}
