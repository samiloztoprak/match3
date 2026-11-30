using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Builds the "privacy options" entry of the settings dropdown at runtime from an existing item,
// so no prefab or scene has to change. It only appears where the consent SDK requires it (EEA, UK, Switzerland).
public static class PrivacyOptionsItem
{
    private const string IconResource = "icon_privacy";

    public static RectTransform Create(RectTransform template, RectTransform parent)
    {
        bool templateWasActive = template.gameObject.activeSelf;
        template.gameObject.SetActive(false);
        RectTransform item = Object.Instantiate(template, parent);
        template.gameObject.SetActive(templateWasActive);
        item.name = "ui_button_privacy";

        // Keep the UI components (image, button, effects). Game scripts from the template, such as the
        // settings toggle, must not run on the copy.
        foreach (MonoBehaviour behaviour in item.GetComponentsInChildren<MonoBehaviour>(true))
        {
            if (behaviour is UIBehaviour) continue;
            Object.DestroyImmediate(behaviour);
        }

        Sprite icon = Resources.Load<Sprite>(IconResource);
        for (int i = item.childCount - 1; i >= 0; i--)
        {
            Transform child = item.GetChild(i);
            if (child.name.Contains("off"))
            {
                Object.DestroyImmediate(child.gameObject);
            }
            else if (child.name.Contains("icon") && icon != null && child.TryGetComponent(out Image image))
            {
                image.sprite = icon;
                image.preserveAspect = true;
            }
        }

        Button button = item.GetComponent<Button>();
        button.onClick = new Button.ButtonClickedEvent();
        button.onClick.AddListener(() =>
        {
            item.DOKill(true);
            item.DOPunchScale(Vector3.one * 0.12f, 0.2f, 6, 0.5f);
            Ads.Service.ShowPrivacyOptions();
        });

        return item;
    }
}
