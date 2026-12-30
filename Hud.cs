using TMPro;
using UnityEngine;

namespace BtrDriver;

/// <summary>The text at the bottom of the screen and the dot in the middle.</summary>
internal static class Hud
{
    private const string RootName = "BtrDriverHud";

    private static GameObject _root;
    private static TextMeshProUGUI _text;
    private static TextMeshProUGUI _dot;

    public static void Show(string text, bool aiming)
    {
        if (_root == null)
        {
            Build();
        }

        _root.SetActive(true);
        _text.text = text;
        _dot.enabled = aiming;
    }

    public static void Hide()
    {
        if (_root != null)
        {
            _root.SetActive(false);
        }
    }

    private static void Build()
    {
        // A live update leaves the previous version's text behind.
        var old = GameObject.Find(RootName);
        if (old != null)
        {
            Object.Destroy(old);
        }

        _root = new GameObject(RootName);
        Object.DontDestroyOnLoad(_root);
        var canvas = _root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 200;
        _text = Label(new Vector2(0.5f, 0f), new Vector2(0, 130), 22);
        _dot = Label(new Vector2(0.5f, 0.5f), Vector2.zero, 30);
        _dot.text = "+";
    }

    private static TextMeshProUGUI Label(Vector2 anchor, Vector2 offset, float size)
    {
        var label = new GameObject("Label").AddComponent<TextMeshProUGUI>();
        label.rectTransform.SetParent(_root.transform, false);
        label.rectTransform.anchorMin = label.rectTransform.anchorMax = anchor;
        label.rectTransform.sizeDelta = new Vector2(1200, 80);
        label.rectTransform.anchoredPosition = offset;
        label.alignment = TextAlignmentOptions.Center;
        label.fontSize = size;
        label.raycastTarget = false;
        return label;
    }
}
