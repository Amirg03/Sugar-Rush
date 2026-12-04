using System;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public partial class SkinPicker
{
    RectTransform editor, frame;
    CustomPhotoPicker picker;
    Image photoView;
    TMP_InputField photoName;
    TMP_Text notice;
    Button confirmPhoto;
    Sprite draft;
    Vector2 pan;
    bool EditingEquipped => existingPhoto != null && existingPhoto == DooghBackgrounds.Inventory.Current;
    string existingPhoto;
    bool browsingCollection => collection == Collection.Backgrounds;

    void AddPhotoCard(RectTransform content, int index)
    {
        float x = (index % 3 - 1) * 275, y = -144 - index / 3 * 290;
        var card = MenuButton(content, "Create Background", "+", x, y, 253, 263, 110, () => OpenPhoto(null, ""));
        card.anchorMin = card.anchorMax = new Vector2(.5f, 1);
        card.anchoredPosition = new Vector2(x, y);
        Text(card, "2000 COINS", 0, -85, 200, 46, 35, Ink);
    }

    void OpenPhoto(string id, string name)
    {
        existingPhoto = id;
        grid.gameObject.SetActive(false);
        editor = Rect("Custom Background", page, 0, 0, 0, 0);
        Heading(editor, "YOUR BACKGROUND", 590, 840, 135, 85);
        float aspect = Camera.main != null ? Camera.main.aspect : (float)Screen.width / Screen.height;
        float width = Mathf.Min(700f, 660f * aspect), height = width / aspect;
        frame = Rect("Game Preview", editor, 0, 170, width, height);
        frame.gameObject.AddComponent<Image>().color = Ink;
        frame.gameObject.AddComponent<RectMask2D>();
        var drag = new EventTrigger.Entry { eventID = EventTriggerType.Drag };
        drag.callback.AddListener(data => DragPhoto((PointerEventData)data));
        frame.gameObject.AddComponent<EventTrigger>().triggers.Add(drag);
        photoView = Rect("Photo", frame, 0, 0, width, height).gameObject.AddComponent<Image>();
        photoView.enabled = false;
        var hero = Rect("Player", frame, 0, height * -.38f, width * .35f, height * .18f).gameObject.AddComponent<Image>();
        hero.sprite = DooghSkins.Art(DooghSkins.Current);
        hero.preserveAspect = true;
        hero.raycastTarget = false;

        var field = Rect("Background Name", editor, 0, -300, 610, 82);
        field.gameObject.AddComponent<Image>().color = Color.white;
        photoName = field.gameObject.AddComponent<TMP_InputField>();
        var label = Text(field, "", 0, 0, 570, 68, 42, Ink);
        label.richText = false;
        photoName.textViewport = (RectTransform)field.transform;
        photoName.textComponent = label;
        photoName.placeholder = Text(field, "BACKGROUND NAME", 0, 0, 570, 68, 40, Color.gray);
        photoName.characterLimit = 32;
        photoName.text = name;
        photoName.readOnly = id != null;
        notice = Text(editor, "JPG / PNG", 0, -395, 830, 64, 40, Ink);
        MenuButton(editor, "Back Button", "CANCEL", -200, -540, 295, 92, 48, CancelPhoto);
        confirmPhoto = MenuButton(editor, "Confirm Photo", EditingEquipped ? "SAVE" : "USE  2000", 178, -540, 345, 92, 48, SubmitPhoto).GetComponent<Button>();
        var joined = Text(field, "", 0, 0, 570, 68, 42, Ink);
        joined.richText = false;
        void DisplayName(string raw)
        {
            string normalized = raw.Replace('ي', 'ی').Replace('ك', 'ک').Replace('ى', 'ی');
            bool rtl = PersianText.HasPersian(normalized);
            label.color = rtl ? Color.clear : Ink;
            joined.text = rtl ? PersianText.Fix(normalized) : "";
        }
        DisplayName(name);
        photoName.onValueChanged.AddListener(raw => { DisplayName(raw); UpdatePhotoButton(); });
        if (id == null)
        {
            var receiver = new GameObject("PhotoPicker-" + Guid.NewGuid().ToString("N"));
            receiver.transform.SetParent(editor, false);
            picker = receiver.AddComponent<CustomPhotoPicker>();
            picker.Result = ReadPhoto;
            MenuButton(editor, "Choose Photo", "CHOOSE PHOTO", 0, -200, 460, 78, 44, picker.Browse);
        }
        else
        {
            SetDraft(DooghBackgrounds.LoadPhoto(id, false));
            var delete = MenuButton(editor, "Confirm Delete", "DELETE", 178, -540, 345, 92, 48, () =>
            {
                try { DooghBackgrounds.DeletePhoto(id); }
                catch (Exception ex)
                {
                    Debug.LogWarning(ex.Message);
                    notice.text = "COULD NOT DELETE PHOTO";
                    return;
                }
                RebuildPhotos("BACKGROUND DELETED");
            });
            delete.gameObject.SetActive(false);
            var ask = MenuButton(editor, "Delete Photo", "DELETE PHOTO", 0, -200, 460, 78, 44, () =>
            {
                notice.text = "PERMANENTLY DELETE THIS PHOTO?";
                confirmPhoto.gameObject.SetActive(false);
                delete.gameObject.SetActive(true);
            });
            ask.GetComponent<Button>().onClick.AddListener(() => ask.gameObject.SetActive(false));
        }
        UpdatePhotoButton();
    }

    void ReadPhoto(string path)
    {
        if (editor == null || !editor.gameObject.activeInHierarchy || string.IsNullOrEmpty(path)) return;
        Texture2D texture = null;
        try {
            if (path[0] == '!' || new FileInfo(path).Length > 16 * 1024 * 1024) throw new InvalidDataException();
            byte[] data = File.ReadAllBytes(path);
            if (!CustomPhotoPicker.Fits(data)) throw new InvalidDataException();
            texture = new Texture2D(2, 2, TextureFormat.RGB24, false);
            if (!texture.LoadImage(data, true)) throw new InvalidDataException();
            SetDraft(Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), Vector2.one * .5f));
            texture = null;
            notice.text = "DRAG PHOTO TO FRAME IT";
        } catch (Exception) {
            notice.text = "CHOOSE JPG / PNG UNDER 16 MB AND 20 MP";
        } finally { if (texture != null) Destroy(texture); }
        UpdatePhotoButton();
    }

    void SetDraft(Sprite value)
    {
        ReleasePhoto(draft);
        draft = value;
        photoView.sprite = draft;
        photoView.enabled = draft != null;
        if (draft == null) { notice.text = "PHOTO UNAVAILABLE"; return; }
        var size = draft.rect.size;
        var viewport = frame.sizeDelta;
        var rt = photoView.rectTransform;
        rt.sizeDelta = size * Mathf.Max(viewport.x / size.x, viewport.y / size.y);
        pan = existingPhoto == null ? new Vector2(.5f, 1f) : DooghBackgrounds.Pan(existingPhoto);
        ApplyPan();
        notice.text = "DRAG PHOTO TO FRAME IT";
    }

    void ApplyPan()
    {
        var rt = photoView.rectTransform;
        rt.anchoredPosition = Vector2.Scale(rt.sizeDelta - frame.sizeDelta, pan - Vector2.one * .5f);
    }

    void DragPhoto(PointerEventData pointer)
    {
        if (draft == null) return;
        var camera = pointer.pressEventCamera;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(frame, pointer.position, camera, out var end) ||
            !RectTransformUtility.ScreenPointToLocalPointInRectangle(frame, pointer.position - pointer.delta, camera, out var start)) return;
        Vector2 delta = end - start;
        Vector2 excess = photoView.rectTransform.sizeDelta - frame.sizeDelta;
        if (excess.x > .01f) pan.x = Mathf.Clamp01(pan.x + delta.x / excess.x);
        if (excess.y > .01f) pan.y = Mathf.Clamp01(pan.y + delta.y / excess.y);
        ApplyPan();
    }

    void UpdatePhotoButton() => confirmPhoto.interactable = draft != null && !string.IsNullOrWhiteSpace(photoName.text);

    void SubmitPhoto()
    {
        if (!confirmPhoto.interactable || editor == null) return;
        confirmPhoto.interactable = false;
        try {
            if (!DooghBackgrounds.Confirm(existingPhoto, photoName.text.Trim(), draft.texture, pan, frame.sizeDelta.x / frame.sizeDelta.y))
            {
                notice.text = "NEED " + (DooghBackgrounds.CustomPrice - Coin_Counter.WalletBalance) + " MORE COINS";
                UpdatePhotoButton();
                return;
            }
        } catch (Exception ex) {
            Debug.LogWarning(ex.Message);
            notice.text = "COULD NOT SAVE PHOTO";
            UpdatePhotoButton();
            return;
        }
        RebuildPhotos("BACKGROUND EQUIPPED");
    }

    void RebuildPhotos(string message)
    {
        CancelPhoto();
        ReleaseThumbnails();
        page.gameObject.SetActive(false);
        Destroy(page.gameObject);
        cards.Clear(); marks.Clear(); locks.Clear();
        Build();
        Refresh();
        purchaseMessage.text = message;
    }

    static void ReleasePhoto(Sprite sprite)
    {
        if (sprite == null) return;
        Destroy(sprite.texture);
        Destroy(sprite);
    }

    void ReleaseThumbnails()
    {
        if (!browsingCollection) return;
        foreach (var card in cards)
            if (card && DooghBackgrounds.IsCustom(card.name))
                ReleasePhoto(card.transform.Find("Preview").GetComponent<Image>().sprite);
    }

    void OnDestroy() { ReleasePhoto(draft); ReleaseThumbnails(); }

    void CancelPhoto()
    {
        if (editor == null) return;
        if (picker != null) picker.Result = null;
        ReleasePhoto(draft);
        draft = null;
        editor.gameObject.SetActive(false);
        Destroy(editor.gameObject);
        editor = null;
        grid.gameObject.SetActive(true);
    }
}
