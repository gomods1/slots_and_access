using System;
using System.Collections.Generic;
using SlotsAndAccess.Core;
using SlotsAndAccess.Game;
using SlotsAndAccess.Speech;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SlotsAndAccess.Nav
{
    /// <summary>Navigator items for the game's controls. They are focused and pressed through the game's own event system, so its
    /// highlight, sounds and handlers run as they do for everybody.</summary>
    internal static class UiItems
    {
        /// <summary>The text shown on a control.</summary>
        public static string Label(GameObject go)
        {
            foreach (var t in go.GetComponentsInChildren<TMP_Text>(false))
            {
                string s = TextClean.Clean(t.text);
                if (!string.IsNullOrEmpty(s)) return TextClean.Soft(s);
            }
            return go.name;
        }

        public static NavItem Button(string id, Button b, Func<string> name = null, Func<string> after = null)
        {
            if (b == null || !b.gameObject.activeInHierarchy) return null;
            Func<string> label = name ?? (() => Label(b.gameObject));
            return new NavItem(id, () => b.IsInteractable() ? label() : label() + ", " + Loc.T("val_unavailable"))
            {
                Target = b.gameObject,
                Activate = () =>
                {
                    if (b == null || !b.IsInteractable()) return Loc.T("val_unavailable");
                    G.Submit(b.gameObject);
                    return after?.Invoke();
                },
            };
        }

        private static string Beside(Component c)
        {
            // The label is a text of the same row.
            for (var t = c.transform.parent; t != null; t = t.parent)
            {
                foreach (var x in t.GetComponentsInChildren<TMP_Text>(false))
                    if (!x.transform.IsChildOf(c.transform) && !string.IsNullOrEmpty(TextClean.Clean(x.text))) return TextClean.Soft(x.text);
            }
            return c.name;
        }

        public static NavItem Toggle(string id, Toggle t)
        {
            if (t == null || !t.gameObject.activeInHierarchy) return null;
            Func<string> state = () => Loc.T(t.isOn ? "ui_checked" : "ui_unchecked");
            return new NavItem(id, () => Loc.T("ui_checkbox", Beside(t), state())) { Target = t.gameObject, Activate = () => { t.isOn = !t.isOn; return state(); } };
        }

        public static NavItem Slider(string id, Slider s)
        {
            if (s == null || !s.gameObject.activeInHierarchy) return null;
            Func<string> value = () => Mathf.RoundToInt(100f * Mathf.InverseLerp(s.minValue, s.maxValue, s.value)) + "%";
            return new NavItem(id, () => Loc.T("ui_slider", Beside(s), value()))
            {
                Target = s.gameObject,
                Adjust = dir =>
                {
                    // Steps of 5 percent, on round values.
                    float now = Mathf.Round(20f * Mathf.InverseLerp(s.minValue, s.maxValue, s.value)) + dir;
                    s.value = Mathf.Lerp(s.minValue, s.maxValue, now / 20f);
                    return value();
                },
            };
        }

        public static NavItem Dropdown(string id, TMP_Dropdown d)
        {
            if (d == null || !d.gameObject.activeInHierarchy) return null;
            Func<string> value = () => d.value >= 0 && d.value < d.options.Count ? d.options[d.value].text : "";
            return new NavItem(id, () => Loc.T("ui_selector", Beside(d), value()))
            {
                Target = d.gameObject,
                Adjust = dir =>
                {
                    int n = d.value + dir;
                    if (n < 0 || n >= d.options.Count) return value();
                    d.value = n;
                    return value();
                },
                Details = () => new List<string> { Loc.T("ui_selector_n", d.value + 1, d.options.Count) },
            };
        }
    }
}
