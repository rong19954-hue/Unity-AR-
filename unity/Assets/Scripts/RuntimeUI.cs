using System;
using UnityEngine;
using UnityEngine.UI;

namespace Inspection.AR
{
    public sealed class RuntimeUI
    {
        public event Action<string, string, string> SubmitRequested;
        public event Action<string> ApiUrlChanged;

        private readonly Font font;
        private readonly InputField apiUrl;
        private readonly InputField title;
        private readonly InputField description;
        private readonly Dropdown priority;
        private readonly Text position;
        private readonly Text status;
        private readonly Button submit;

        public RuntimeUI()
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            GameObject canvasObject = new GameObject("Inspection UI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;

            RectTransform panel = Panel(canvas.transform, "Form Panel", new Color(0.04f, 0.08f, 0.07f, 0.88f));
            SetAnchors(panel, new Vector2(0.03f, 0.02f), new Vector2(0.97f, 0.47f), Vector2.zero, Vector2.zero);

            apiUrl = Input(panel, "后端地址，例如 http://192.168.1.10:8080", 0.82f, 0.96f, false);
            apiUrl.onEndEdit.AddListener(value => ApiUrlChanged?.Invoke(value));
            title = Input(panel, "问题标题（必填）", 0.65f, 0.79f, false);
            description = Input(panel, "问题描述（可选）", 0.43f, 0.62f, true);
            priority = DropdownControl(panel, 0.28f, 0.40f);
            position = Label(panel, "位置：请先放置标记", 0.18f, 0.27f, 28, TextAnchor.MiddleLeft);
            submit = ButtonControl(panel, "提交问题", 0.03f, 0.16f);
            submit.onClick.AddListener(() => SubmitRequested?.Invoke(
                title.text,
                description.text,
                priority.options[priority.value].text));

            RectTransform statusPanel = Panel(canvas.transform, "Status Panel", new Color(0.04f, 0.08f, 0.07f, 0.78f));
            SetAnchors(statusPanel, new Vector2(0.03f, 0.89f), new Vector2(0.97f, 0.98f), Vector2.zero, Vector2.zero);
            status = Label(statusPanel, string.Empty, 0f, 1f, 30, TextAnchor.MiddleCenter);
        }

        public void SetApiUrl(string value) => apiUrl.text = value;

        public void SetPosition(Vector3 value)
        {
            position.text = $"位置：x {value.x:F2} / y {value.y:F2} / z {value.z:F2}";
        }

        public void ShowStatus(string message, bool isError)
        {
            status.text = message;
            status.color = isError ? new Color(1f, 0.63f, 0.55f) : Color.white;
        }

        public void SetSubmitting(bool value)
        {
            submit.interactable = !value;
            submit.GetComponentInChildren<Text>().text = value ? "提交中…" : "提交问题";
        }

        public void ClearForm()
        {
            title.text = string.Empty;
            description.text = string.Empty;
        }

        private RectTransform Panel(Transform parent, string name, Color color)
        {
            GameObject gameObject = new GameObject(name, typeof(RectTransform), typeof(Image));
            gameObject.transform.SetParent(parent, false);
            gameObject.GetComponent<Image>().color = color;
            return gameObject.GetComponent<RectTransform>();
        }

        private InputField Input(RectTransform parent, string placeholderText, float bottom, float top, bool multiline)
        {
            RectTransform root = Panel(parent, placeholderText, new Color(1f, 1f, 1f, 0.12f));
            SetAnchors(root, new Vector2(0.04f, bottom), new Vector2(0.96f, top), Vector2.zero, Vector2.zero);
            Text value = CreateText(root, string.Empty, 29, TextAnchor.MiddleLeft);
            value.color = Color.white;
            value.rectTransform.offsetMin = new Vector2(22, 6);
            value.rectTransform.offsetMax = new Vector2(-22, -6);
            Text placeholder = CreateText(root, placeholderText, 27, TextAnchor.MiddleLeft);
            placeholder.color = new Color(1f, 1f, 1f, 0.48f);
            placeholder.rectTransform.offsetMin = new Vector2(22, 6);
            placeholder.rectTransform.offsetMax = new Vector2(-22, -6);
            InputField field = root.gameObject.AddComponent<InputField>();
            field.textComponent = value;
            field.placeholder = placeholder;
            field.lineType = multiline ? InputField.LineType.MultiLineNewline : InputField.LineType.SingleLine;
            return field;
        }

        private Dropdown DropdownControl(RectTransform parent, float bottom, float top)
        {
            RectTransform root = Panel(parent, "Priority", new Color(1f, 1f, 1f, 0.12f));
            SetAnchors(root, new Vector2(0.04f, bottom), new Vector2(0.52f, top), Vector2.zero, Vector2.zero);
            Text caption = CreateText(root, "medium", 29, TextAnchor.MiddleLeft);
            caption.rectTransform.offsetMin = new Vector2(22, 0);
            caption.rectTransform.offsetMax = new Vector2(-22, 0);
            Dropdown dropdown = root.gameObject.AddComponent<Dropdown>();
            dropdown.captionText = caption;
            dropdown.options.Clear();
            dropdown.options.Add(new Dropdown.OptionData("low"));
            dropdown.options.Add(new Dropdown.OptionData("medium"));
            dropdown.options.Add(new Dropdown.OptionData("high"));
            dropdown.value = 1;

            RectTransform template = Panel(root, "Template", new Color(0.08f, 0.12f, 0.11f, 0.98f));
            SetAnchors(template, new Vector2(0, -2.7f), new Vector2(1, 0), Vector2.zero, Vector2.zero);
            template.gameObject.SetActive(false);
            ScrollRect scrollRect = template.gameObject.AddComponent<ScrollRect>();
            RectTransform viewport = Panel(template, "Viewport", Color.clear);
            SetAnchors(viewport, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            RectTransform content = Panel(viewport, "Content", Color.clear);
            SetAnchors(content, new Vector2(0, 0), new Vector2(1, 1), Vector2.zero, Vector2.zero);
            Toggle item = new GameObject("Item", typeof(RectTransform), typeof(Toggle)).GetComponent<Toggle>();
            item.transform.SetParent(content, false);
            RectTransform itemRect = item.GetComponent<RectTransform>();
            itemRect.anchorMin = new Vector2(0, 1);
            itemRect.anchorMax = new Vector2(1, 1);
            itemRect.sizeDelta = new Vector2(0, 64);
            Text itemLabel = CreateText(itemRect, "Option", 27, TextAnchor.MiddleLeft);
            itemLabel.rectTransform.offsetMin = new Vector2(22, 0);
            item.toggleTransition = Toggle.ToggleTransition.None;
            scrollRect.viewport = viewport;
            scrollRect.content = content;
            dropdown.template = template;
            dropdown.itemText = itemLabel;
            return dropdown;
        }

        private Text Label(RectTransform parent, string value, float bottom, float top, int size, TextAnchor alignment)
        {
            Text text = CreateText(parent, value, size, alignment);
            SetAnchors(text.rectTransform, new Vector2(0.04f, bottom), new Vector2(0.96f, top), Vector2.zero, Vector2.zero);
            return text;
        }

        private Button ButtonControl(RectTransform parent, string value, float bottom, float top)
        {
            RectTransform root = Panel(parent, value, new Color(0.12f, 0.63f, 0.38f, 1f));
            SetAnchors(root, new Vector2(0.56f, bottom), new Vector2(0.96f, top), Vector2.zero, Vector2.zero);
            Button button = root.gameObject.AddComponent<Button>();
            button.targetGraphic = root.GetComponent<Image>();
            CreateText(root, value, 29, TextAnchor.MiddleCenter);
            return button;
        }

        private Text CreateText(RectTransform parent, string value, int size, TextAnchor alignment)
        {
            GameObject gameObject = new GameObject("Text", typeof(RectTransform), typeof(Text));
            gameObject.transform.SetParent(parent, false);
            Text text = gameObject.GetComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.text = value;
            text.alignment = alignment;
            text.color = Color.white;
            SetAnchors(text.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            return text;
        }

        private static void SetAnchors(RectTransform rect, Vector2 min, Vector2 max, Vector2 offsetMin, Vector2 offsetMax)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
        }
    }
}
