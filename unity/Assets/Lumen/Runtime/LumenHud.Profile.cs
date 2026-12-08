using System;
using System.Collections.Generic;
using System.Linq;
using Lumen.Core;
using Lumen.World;
using UnityEngine;
using UnityEngine.UI;

namespace Lumen.Runtime
{
    public sealed partial class LumenHud
    {
        private RectTransform profileEditorRoot, profilePreviewPanel, profileControlsPanel, profileFooter, profileImageRect;
        private LumenScrollRect profileControlsScroll;
        private LumenCharacterPreview profilePreview;
        private Text profilePreviewName, profilePreviewHint;
        private RectTransform profileRotationRow, profileTabs;
        private Vector2 profileLastSize;
        private bool profileWide;
        private bool profileKeyboardLayout;
        private CanvasGroup profilePreviewVisibility;
        private readonly RectTransform[] profileCategoryGroups = new RectTransform[3];
        private readonly Button[] profileCategoryTabs = new Button[3];
        private readonly float[] profileCategoryScrollOffsets = new float[3];
        private int profileCategory;

        public void ShowFirstPlayer()
        {
            Open("Priprav sa na výpravu", "");
            FeaturePanel = "FIRST-PLAYER";
            profileRequired = true;
            var identity = Card(body, Mint);
            CompactLabel(identity, "Ako ťa máme volať?", 19, Chalk);
            var name = ProfileNameInput(identity, game.Profile.DisplayName);
            CompactLabel(identity, "Vyber ročník pre svoje úlohy.", 16, Muted);
            int grade = CurriculumLabels.NormalizeGrade(game.Profile.Grade);
            AddGradePicker(identity, grade, selected => grade = selected);
            NavigationLink(body, "Vstúpiť do akadémie", () =>
            {
                var appearance = game.Profile.Appearance;
                int accessory = game.CanWearAccessory(appearance.Accessory) ? appearance.Accessory : 0;
                game.ApplyProfile(name.text, AgeBand.Ages13To15, appearance.SkinTone, appearance.OutfitColor,
                    appearance.HairStyle, accessory, grade);
                profileRequired = false;
                game.EnterAcademy(true);
            }, true);
            ApplyViewportLayout(true);
        }

        private void AddGradePicker(Transform parent, int selectedGrade, Action<int> select)
        {
            var row = CSSRow(parent, MinimumTargetSize, true);
            var buttons = new Button[3];
            for (int index = 0; index < buttons.Length; index++)
            {
                int grade = index + 7;
                var button = CompactButton(row, grade + ".", () =>
                {
                    for (int i = 0; i < buttons.Length; i++)
                        Tint(buttons[i], i + 7 == grade ? Selected : Lavender);
                    select(grade);
                }, grade == selectedGrade ? Selected : Lavender, 16);
                button.name = "Grade option " + grade;
                ButtonText(button).alignment = TextAnchor.MiddleCenter;
                buttons[index] = button;
            }
        }

        public void ShowProfileEditor(bool initial)
        {
            Open(initial ? "Nová postava" : "Tvoja postava", "");
            FeaturePanel = "PROFILE";
            profileRequired = initial && !game.Save.HasCreatedProfile;
            BuildProfileContent(game.Profile.DisplayName, game.Profile.Grade, game.Profile.Appearance,
                game.Appearance(), (name, grade, skin, outfit, hair, accessory) =>
                {
                    game.ApplyProfile(name, AgeBand.Ages13To15, skin, outfit, hair, accessory, grade);
                    profileRequired = false;
                    CleanupProfilePreview(); CloseModal();
                    if (initial) game.EnterAcademy(true);
                }, true, initial);
        }

        // Builds the production layout without needing to start a world or a network connection.
        // The validation fixture uses createPreview=false, so it never allocates a graphics target.
        private void BuildProfileContent(string playerName, int selectedGrade, PlayerAppearance sourceAppearance,
            AvatarAppearance sourceVisual, Action<string, int, int, int, int, int> apply, bool createPreview, bool initial)
        {
            var appearance = sourceAppearance ?? new PlayerAppearance();
            int skin = appearance.SkinTone, outfit = appearance.OutfitColor;
            int hair = Mathf.Clamp(appearance.HairStyle, 0, 3);
            int accessory = WardrobeCatalog.SanitizeAppearance(appearance.Accessory);
            int grade = CurriculumLabels.NormalizeGrade(selectedGrade);
            var visual = (sourceVisual ?? new AvatarAppearance()).Copy(); visual.Pet = 0;

            var outer = body.GetComponentInParent<ScrollRect>();
            DisablePanelScrolling(outer);
            ConfigureProfileFrame();
            body.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.Unconstrained;
            Stretch(body, Vector2.zero, Vector2.one); body.pivot = new Vector2(.5f, 1);

            profileEditorRoot = new GameObject("Character editor", typeof(RectTransform), typeof(LayoutElement)).GetComponent<RectTransform>();
            profileEditorRoot.SetParent(body, false);
            var flexible = profileEditorRoot.GetComponent<LayoutElement>(); flexible.minHeight = 0; flexible.preferredHeight = 0; flexible.flexibleHeight = 1;
            profilePreviewPanel = ImageNode("Fixed 3D character preview", profileEditorRoot, new Color(.055f, .075f, .09f)).rectTransform;
            profilePreviewVisibility=profilePreviewPanel.gameObject.AddComponent<CanvasGroup>();
            profilePreviewName = CompactLabel(profilePreviewPanel, playerName, 20, Ink);
            profilePreviewName.alignment = TextAnchor.MiddleCenter;
            profilePreviewHint = CompactLabel(profilePreviewPanel, "Potiahni a otoč · 0° = spredu", 13, Muted);
            profilePreviewHint.alignment = TextAnchor.MiddleCenter;
            var image = new GameObject("Live character render", typeof(RectTransform), typeof(RawImage), typeof(LumenCharacterPreview));
            image.transform.SetParent(profilePreviewPanel, false); profileImageRect = image.GetComponent<RectTransform>();
            profilePreview = image.GetComponent<LumenCharacterPreview>();
            image.GetComponent<RawImage>().color = Color.white;

            profileRotationRow = CSSRow(profilePreviewPanel, MinimumTargetSize, true);
            profileRotationRow.name = "Character rotation controls";
            CompactButton(profileRotationRow, "<", () => profilePreview?.Rotate(-35), Lavender, 20);
            CompactButton(profileRotationRow, "0°", () => profilePreview?.ResetRotation(), Lavender, 16);
            CompactButton(profileRotationRow, ">", () => profilePreview?.Rotate(35), Lavender, 20);

            profileControlsPanel = ImageNode("Character options", profileEditorRoot, new Color(.08f, .10f, .125f)).rectTransform;
            profileControlsScroll = profileControlsPanel.gameObject.AddComponent<LumenScrollRect>();
            profileControlsScroll.horizontal = false; profileControlsScroll.vertical = true;
            profileControlsScroll.movementType = ScrollRect.MovementType.Clamped;
            profileControlsScroll.scrollSensitivity = 28; profileControlsScroll.inertia = true;
            profileControlsScroll.decelerationRate = .08f;
            var viewport = new GameObject("Character options viewport", typeof(RectTransform), typeof(RectMask2D), typeof(Image)).GetComponent<RectTransform>();
            viewport.SetParent(profileControlsPanel, false); Stretch(viewport, Vector2.zero, Vector2.one);
            viewport.GetComponent<Image>().color = Color.clear;
            var content = new GameObject("Character options content", typeof(RectTransform)).GetComponent<RectTransform>();
            content.SetParent(viewport, false);
            content.anchorMin = new Vector2(0, 1); content.anchorMax = Vector2.one;
            content.pivot = new Vector2(.5f, 1); content.sizeDelta = Vector2.zero;
            Stack(content, 10, 7); content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            profileControlsScroll.viewport = viewport; profileControlsScroll.content = content;
            AddScrollIndicator(profileControlsScroll, profileControlsPanel, viewport);

            profileTabs = CSSRow(content, MinimumTargetSize, true); profileTabs.name = "Character category tabs";
            var categoryNames = new[] { "Profil", "Farby", "Šatník" };
            Action previewCategory = null;
            for (int i = 0; i < categoryNames.Length; i++)
            {
                int chosen = i;
                profileCategoryTabs[i] = CompactButton(profileTabs, categoryNames[i], () =>
                {
                    SelectProfileCategory(chosen);
                    previewCategory?.Invoke();
                }, i == 0 ? Selected : Lavender, 16);
                profileCategoryTabs[i].name = "Character category " + i;
                ButtonText(profileCategoryTabs[i]).alignment = TextAnchor.MiddleCenter;
                var group = new GameObject("Character category content " + i, typeof(RectTransform)).GetComponent<RectTransform>();
                group.SetParent(content, false); Stack(group, 0, 7);
                group.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
                profileCategoryGroups[i] = group;
            }
            var identity = profileCategoryGroups[0]; var style = profileCategoryGroups[1]; var accessories = profileCategoryGroups[2];
            CompactLabel(identity, "Meno a učivo", 20, Ink);
            var name = ProfileNameInput(identity, playerName);
            name.onValueChanged.AddListener(value => { Put(profilePreviewName, string.IsNullOrWhiteSpace(value) ? "Objaviteľ" : value); profilePreview?.SetPlayerName(value); });
            CompactLabel(identity, "Tvoje meno vidia spoluhráči.", 13, Muted);
            var gradeLabel = CompactLabel(identity, "Matematika · " + CurriculumLabels.Grade(grade), 16, Ink);
            gradeLabel.name = "Selected grade";
            AddGradePicker(identity, grade, chosen =>
            {
                grade = chosen;
                Put(gradeLabel, "Matematika · " + CurriculumLabels.Grade(grade));
            });
            CompactLabel(identity, "Ročník určuje otázky, lekcie a testy.", 14, Muted);

            int shownAccessory = accessory;
            void update()
            {
                visual.SkinIndex = skin; visual.ColorIndex = outfit; visual.Hair = hair;
                int head = WardrobeCatalog.GetSlot(shownAccessory, WardrobeSlot.Head);
                visual.Hat = head == 3 ? 2 : head == 1 ? 1 : 0;
                visual.Backpack = WardrobeCatalog.GetSlot(shownAccessory, WardrobeSlot.Back) == 2 ? 1 : 0;
                visual.Accessory = shownAccessory;
                profilePreview?.SetAppearance(visual);
            }
            ProfilePalette(identity, "POKOŽKA", LumenMaterials.SkinColors, skin, value => { skin = value; update(); });
            CompactLabel(style, "Farby a vlasy", 20, Ink);
            ProfilePalette(style, "OBLEČENIE", LumenMaterials.OutfitColors, outfit, value => { outfit = value; update(); });
            var hairButton = CompactButton(style, HairLabel(hair), null, Lavender, 17);
            hairButton.onClick.AddListener(() => { hair = (hair + 1) % 4; ButtonText(hairButton).text = HairLabel(hair); update(); });
            var framing = CompactButton(style, "Priblížiť tvár", null, Cream, 17); framing.name = "Character portrait framing";
            framing.onClick.AddListener(() => { if (profilePreview) { profilePreview.SetPortraitFraming(!profilePreview.PortraitFraming); ButtonText(framing).text = profilePreview.PortraitFraming ? "Zobraziť celú postavu" : "Priblížiť tvár"; } });

            var wallet = CompactLabel(accessories, "", 16, Ink); wallet.name = "Character wallet balance";
            var slots = new[] { WardrobeSlot.Head, WardrobeSlot.Face, WardrobeSlot.Neck, WardrobeSlot.Back, WardrobeSlot.Jacket, WardrobeSlot.Boots };
            var slotNames = new[] { "Hlava", "Tvár", "Krk", "Chrbát", "Bundy", "Topánky" };
            var slotItems = slots.Select(slot => WardrobeCatalog.Items.Where(item => item.Slot == slot)
                .Select(item => item.Accessory).Prepend(0).ToArray()).ToArray();
            var slotButtons = new Button[slots.Length];
            RectTransform slotRow = null;
            int currentSlot = 0;
            int itemIndex = 0;
            Action refreshAccessory = null;
            for (int i = 0; i < slots.Length; i++)
            {
                if (i % 3 == 0) slotRow = CSSRow(accessories, MinimumTargetSize, true);
                int chosen = i;
                var slotButton = CompactButton(slotRow, slotNames[i], () =>
                {
                    currentSlot = chosen;
                    itemIndex = Mathf.Max(0, Array.IndexOf(slotItems[chosen], WardrobeCatalog.GetSlot(accessory, slots[chosen])));
                    refreshAccessory?.Invoke();
                }, i == currentSlot ? Selected : Lavender, 15);
                slotButton.name = "Wardrobe slot " + slots[i];
                var caption = ButtonText(slotButton);
                caption.alignment = TextAnchor.MiddleCenter;
                caption.rectTransform.offsetMin = new Vector2(4, 6);
                caption.rectTransform.offsetMax = new Vector2(-4, -6);
                slotButtons[i] = slotButton;
            }
            var itemName = CompactLabel(accessories, "", 20, Ink); itemName.name = "Character accessory title";
            var navigation = CSSRow(accessories, MinimumTargetSize, true);
            var previous = CompactButton(navigation, "Predošlý", null, Lavender, 17); previous.name = "Character accessory previous";
            var next = CompactButton(navigation, "Ďalší", null, Lavender, 17); next.name = "Character accessory next";
            var itemStatus = CompactLabel(accessories, "", 15, Muted); itemStatus.name = "Character accessory ownership";
            var purchase = CompactButton(accessories, "", null, Lime, 17); purchase.name = "Character accessory purchase";
            var equip = CompactButton(accessories, "", null, Lime, 17); equip.name = "Character accessory equip";
            var description = CompactLabel(accessories, "", 16, Muted); description.name = "Character accessory description";

            profileFooter = CSSRow(profileEditorRoot, MinimumTargetSize, true); profileFooter.name = "Persistent profile confirmation";
            var cancel = CompactButton(profileFooter, "Zrušiť", () =>
            {
                if (!createPreview) { CleanupProfilePreview(); return; }
                if (initial && !game.Save.HasCreatedProfile) { profileRequired = false; ShowTitle(); }
                else CloseModal();
            }, Cream, 17); cancel.name = "Cancel character draft";
            bool ownsItem(int id) => WardrobeCatalog.IsOwned(game ? game.Save?.Purchases : null, id);
            // Old saves can contain cosmetics without a receipt. Keep the form usable and
            // discard only that item from the draft, without mutating the original profile.
            foreach (var slot in slots)
                if (!ownsItem(WardrobeCatalog.GetSlot(accessory, slot))) accessory = WardrobeCatalog.WithSlot(accessory, slot, 0);
            shownAccessory = accessory;
            itemIndex = Mathf.Max(0, Array.IndexOf(slotItems[0], WardrobeCatalog.GetSlot(accessory, slots[0])));
            int balance() => game && game.Save?.Profile?.Progress != null ? Math.Max(0, game.Save.Profile.Progress.Coins) : 0;
            var save = CompactButton(profileFooter, initial ? "Vytvoriť" : "Uložiť", () =>
            {
                apply?.Invoke(name.text, grade, skin, outfit, hair, accessory);
            }, Lime, 18);
            save.name = "Confirm character draft";
            int selectedItem() => slotItems[currentSlot][itemIndex];
            refreshAccessory = () =>
            {
                int id = selectedItem();
                var item = WardrobeCatalog.Find(id);
                bool owned = ownsItem(id);
                var chapter = WardrobeCatalog.RequiredChapter(item);
                bool chapterUnlocked = WardrobeCatalog.IsChapterUnlocked(game ? game.Save?.Purchases : null, item);
                bool canBuy = !owned && chapterUnlocked && item.Cost > 0;
                bool equipped = WardrobeCatalog.GetSlot(accessory, slots[currentSlot]) == id;
                for (int i = 0; i < slotButtons.Length; i++) Tint(slotButtons[i], i == currentSlot ? Selected : Lavender);
                Put(wallet, balance().ToString("N0") + " herných mincí");
                Put(itemName, (item?.Name ?? "Bez výbavy") + " · " + (itemIndex + 1) + "/" + slotItems[currentSlot].Length);
                Put(description, item?.Description ?? "Ostatné časti outfitu zostanú oblečené.");
                Put(itemStatus, equipped ? "Oblečené" : owned ? "V šatníku · náhľad"
                    : chapter != null && !chapterUnlocked ? "Dokonči „" + chapter.Title + "“" : "Zamknuté · náhľad");
                purchase.gameObject.SetActive(canBuy);
                Put(ButtonText(purchase), canBuy ? "Odomknúť za " + item.Cost + " mincí" : "");
                purchase.interactable = canBuy && balance() >= item.Cost && game && game.Save != null;
                equip.gameObject.SetActive(owned && !equipped);
                Put(ButtonText(equip), id == 0 ? "Vyzliecť" : "Obliecť");
                shownAccessory = profileCategory == 2 ? WardrobeCatalog.WithSlot(accessory, slots[currentSlot], id) : accessory;
                update();
            };
            void browse(int step)
            {
                int count = slotItems[currentSlot].Length;
                itemIndex = (itemIndex + step + count) % count;
                refreshAccessory();
            }
            previous.onClick.AddListener(() => browse(-1));
            next.onClick.AddListener(() => browse(1));
            equip.onClick.AddListener(() =>
            {
                if (!ownsItem(selectedItem())) return;
                accessory = WardrobeCatalog.WithSlot(accessory, slots[currentSlot], selectedItem());
                refreshAccessory();
            });
            purchase.onClick.AddListener(() =>
            {
                int id = selectedItem();
                if (!game || game.Save == null || ownsItem(id)) return;
                game.BuyWardrobeItem(id);
                if (ownsItem(id)) accessory = WardrobeCatalog.WithSlot(accessory, slots[currentSlot], id);
                refreshAccessory();
            });
            previewCategory = refreshAccessory;
            profileCategory = 0; SelectProfileCategory(0, false); refreshAccessory();
            var resize = profileEditorRoot.gameObject.AddComponent<LumenProfileLayoutRefresh>();
            resize.Refresh = RefreshProfileEditor;
            profileLastSize = Vector2.zero;
            Canvas.ForceUpdateCanvases(); LayoutRebuilder.ForceRebuildLayoutImmediate(modalPanel);
            RefreshProfileEditor();
            if (createPreview) { profilePreview.Initialize(visual); update(); }
        }

        private void SelectProfileCategory(int category, bool rememberCurrent = true)
        {
            if (rememberCurrent && profileControlsScroll)
                profileCategoryScrollOffsets[profileCategory] = profileControlsScroll.CaptureVerticalOffset();
            profileCategory = Mathf.Clamp(category, 0, profileCategoryGroups.Length - 1);
            for (int i = 0; i < profileCategoryGroups.Length; i++)
            {
                if (profileCategoryGroups[i]) profileCategoryGroups[i].gameObject.SetActive(i == profileCategory);
                if (profileCategoryTabs[i]) Tint(profileCategoryTabs[i], i == profileCategory ? Selected : Lavender);
            }
            if (!profileControlsScroll) return;
            Canvas.ForceUpdateCanvases(); LayoutRebuilder.ForceRebuildLayoutImmediate(profileControlsScroll.content);
            profileControlsScroll.StopMovement();
            profileControlsScroll.QueueVerticalOffset(profileCategoryScrollOffsets[profileCategory]);
            profileControlsScroll.Rebuild(CanvasUpdate.PostLayout);
        }

        private InputField ProfileNameInput(Transform parent, string value)
        {
            var image = ImageNode("Character name input", parent, new Color(.04f, .06f, .075f));
            var field = image.gameObject.AddComponent<InputField>(); field.targetGraphic = image;
            var caption = CompactLabel(image.transform, "", 19, Ink);
            Stretch(caption.rectTransform, Vector2.zero, Vector2.one);
            caption.rectTransform.offsetMin = new Vector2(10, 6); caption.rectTransform.offsetMax = new Vector2(-10, -6);
            caption.horizontalOverflow = HorizontalWrapMode.Overflow;
            field.textComponent = caption; field.lineType = InputField.LineType.SingleLine;
            field.characterLimit = 20; field.text = value ?? "";
            field.selectionColor = new Color(.91f, .67f, .30f, .35f);
            var size = image.gameObject.AddComponent<LayoutElement>(); size.minHeight = MinimumTargetSize; size.preferredHeight = MinimumTargetSize;
            return field;
        }

        private void ProfilePalette(Transform parent, string label, Color[] colors, int current, Action<int> change)
        {
            CompactLabel(parent, label, 13, Muted);
            var selectedMarks = new List<GameObject>();
            var row = new GameObject(label + " palette", typeof(RectTransform), typeof(LumenProfilePaletteGrid)).GetComponent<RectTransform>();
            row.SetParent(parent, false);
            row.GetComponent<LumenProfilePaletteGrid>().MinimumCell = MinimumTargetSize;
            for (int i = 0; i < colors.Length; i++)
            {
                int chosen = i;
                var button = CompactButton(row, "", () =>
                {
                    for (int j = 0; j < selectedMarks.Count; j++) selectedMarks[j].SetActive(j == chosen);
                    change(chosen);
                }, colors[i], 22);
                ButtonText(button).color = colors[i].grayscale > .55f ? ButtonInk : Color.white;
                button.name = label + " " + (i + 1);
                var mark = new GameObject("Selected colour", typeof(RectTransform), typeof(LumenProfileSelectionTick));
                mark.transform.SetParent(button.transform, false);
                var graphic = mark.GetComponent<LumenProfileSelectionTick>(); graphic.raycastTarget = false;
                graphic.color = colors[i].grayscale > .55f ? ButtonInk : Color.white;
                Anchor(graphic.rectTransform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(20, 20));
                mark.SetActive(i == current); selectedMarks.Add(mark);
            }
        }

        // The profile is a fixed editor, so the heading cannot consume the short
        // landscape canvas at the expense of the always-reachable save action.
        private bool ConfigureProfileFrame()
        {
            if (!modalHeading || !modalKicker) return false;
            bool compact = MobileKeyboardEditing || UiViewportSize.y < 500 || UiViewportSize.x < 360;
            bool changed = modalKicker.gameObject.activeSelf == compact;
            modalKicker.gameObject.SetActive(!compact);
            int headingSize = compact ? 22 : UiTextSize(38);
            changed |= modalHeading.fontSize != headingSize;
            modalHeading.fontSize = headingSize;
            var row = modalHeading.transform.parent.GetComponent<LumenAdaptiveRow>();
            if (row)
            {
                float height = compact ? MinimumTargetSize : 64 * .68f;
                changed |= Mathf.Abs(row.BaseHeight - height) > .1f;
                row.BaseHeight = height;
            }
            return changed;
        }

        private void RefreshProfileEditor()
        {
            if (!profileEditorRoot || !profilePreviewPanel || !profileControlsPanel || !profileFooter) return;
            bool typing=MobileKeyboardEditing;
            if(profileKeyboardLayout!=typing){profileKeyboardLayout=typing;profileLastSize=Vector2.zero;}
            if(profilePreviewVisibility){profilePreviewVisibility.alpha=typing?0:1;profilePreviewVisibility.blocksRaycasts=!typing;profilePreviewVisibility.interactable=!typing;}
            profilePreview?.SetRenderingSuspended(typing);
            if (ConfigureProfileFrame())
            {
                Canvas.ForceUpdateCanvases();
                LayoutRebuilder.ForceRebuildLayoutImmediate(modalPanel);
            }
            Vector2 size = profileEditorRoot.rect.size;
            if (size.x < 50 || size.y < 50 || (size - profileLastSize).sqrMagnitude < .2f) return;
            profileLastSize = size;
            foreach (var palette in profileControlsPanel.GetComponentsInChildren<LumenProfilePaletteGrid>())
                palette.MinimumCell = MinimumTargetSize;
            float footerHeight = MinimumTargetSize, gap = 10, availableHeight = size.y - footerHeight - gap;
            if(typing)
            {
                // Keep the draft/model alive while giving the name field and save action the visible space.
                profileWide=false;
                ProfileRect(profilePreviewPanel,0,0,size.x,0);
                ProfileRect(profileControlsPanel,0,0,size.x,availableHeight);
                ProfileRect(profileFooter,0,size.y-footerHeight,size.x,footerHeight);
                LayoutProfileTabs(true);
                return;
            }
            // Short landscape benefits from the available width even at a larger UI scale.
            profileWide = size.x >= 740 || (availableHeight < 260 && size.x >= 500);
            if (profileWide)
            {
                float previewWidth = availableHeight < 210
                    ? Mathf.Clamp(size.x * .34f, Mathf.Max(172, 3 * MinimumTargetSize + 28), 260)
                    : Mathf.Clamp(size.x * .36f, 260, 370);
                ProfileRect(profilePreviewPanel, 0, 0, previewWidth, availableHeight);
                ProfileRect(profileControlsPanel, previewWidth + gap, 0, size.x - previewWidth - gap, availableHeight);
            }
            else
            {
                // Give the model enough height for readable face/accessory details while preserving an options viewport.
                float previewHeight = Mathf.Clamp(availableHeight * .43f, 110, 270);
                previewHeight = Mathf.Min(previewHeight, availableHeight - gap - 80);
                ProfileRect(profilePreviewPanel, 0, 0, size.x, previewHeight);
                ProfileRect(profileControlsPanel, 0, previewHeight + gap, size.x, availableHeight - previewHeight - gap);
            }
            ProfileRect(profileFooter, 0, size.y - footerHeight, size.x, footerHeight);
            LayoutProfileTabs(false);
            float previewW = profilePreviewPanel.rect.width, previewH = profilePreviewPanel.rect.height;
            bool shortPreview = profileWide && previewH < 210;
            bool narrowPreview = !profileWide && UiViewportSize.x < 620;
            bool compactPreview = !profileWide && !narrowPreview;
            // The phone already has a page title and an editable name; reserve its preview for the actual model.
            bool captions = !shortPreview && !narrowPreview;
            profilePreviewName.gameObject.SetActive(captions);
            profilePreviewHint.gameObject.SetActive(captions);
            if (shortPreview || narrowPreview)
            {
                float top = captions ? 58 : 4;
                ProfileRect(profilePreviewName.rectTransform, 8, 6, previewW - 16, 26);
                ProfileRect(profilePreviewHint.rectTransform, 8, 34, previewW - 16, 20);
                ProfileRect(profileImageRect, 2, top, previewW - 4, previewH - top - footerHeight - 12);
                ProfileRect(profileRotationRow, 8, previewH - footerHeight - 6, previewW - 16, footerHeight);
            }
            else
            {
                ProfileRect(profilePreviewName.rectTransform, compactPreview ? previewW * .53f : 8, 6,
                    compactPreview ? previewW * .44f : previewW - 16, 26);
                ProfileRect(profilePreviewHint.rectTransform, compactPreview ? previewW * .53f : 8, 34,
                    compactPreview ? previewW * .44f : previewW - 16, compactPreview ? 34 : 20);
                ProfileRect(profileImageRect, 2, compactPreview ? 2 : 58,
                    compactPreview ? previewW * .51f : previewW - 4, compactPreview ? previewH - 4 : previewH - 58 - footerHeight - 16);
                ProfileRect(profileRotationRow, compactPreview ? previewW * .53f : 8,
                    previewH - footerHeight - 8, compactPreview ? previewW * .44f : previewW - 16, footerHeight);
            }
            LayoutRebuilder.ForceRebuildLayoutImmediate(profileRotationRow);
        }

        private void LayoutProfileTabs(bool typing)
        {
            float tabsHeight = MinimumTargetSize + 10;
            var viewport = profileControlsScroll.viewport;
            bool fixedTabs = !typing && profileControlsPanel.rect.height >= tabsHeight + 112;
            // Short viewports need the whole panel to scroll. On taller screens the tabs
            // stay within reach as the player explores the wardrobe options below them.
            var tabParent = fixedTabs ? profileControlsPanel : profileControlsScroll.content;
            if (profileTabs.parent != tabParent)
            {
                profileTabs.SetParent(tabParent, false);
                profileTabs.SetAsFirstSibling();
            }
            profileTabs.gameObject.SetActive(!typing);
            viewport.offsetMax = new Vector2(viewport.offsetMax.x, fixedTabs ? -tabsHeight : 0);
            if (fixedTabs)
                ProfileRect(profileTabs, 8, 4, viewport.rect.width - 16, MinimumTargetSize);
            LayoutRebuilder.ForceRebuildLayoutImmediate(profileTabs);
        }

        private static void ProfileRect(RectTransform rect, float left, float top, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0, 1); rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(left, -top); rect.sizeDelta = new Vector2(width, height);
        }

        public void CleanupProfilePreview()
        {
            if (profileControlsScroll && profileControlsScroll.isActiveAndEnabled)
                profileCategoryScrollOffsets[profileCategory] = profileControlsScroll.CaptureVerticalOffset();
            if (profilePreview) profilePreview.Release();
            profilePreview = null;
            profileEditorRoot = profilePreviewPanel = profileControlsPanel = profileFooter = profileImageRect = null;
            profileTabs = null;
            profileControlsScroll = null;
            profilePreviewVisibility=null;profileKeyboardLayout=false;
            Array.Clear(profileCategoryGroups, 0, profileCategoryGroups.Length);
            Array.Clear(profileCategoryTabs, 0, profileCategoryTabs.Length); profileCategory = 0;
        }
    }

    public sealed class LumenProfileLayoutRefresh : MonoBehaviour
    {
        public Action Refresh;
        private void LateUpdate() => Refresh?.Invoke();
    }

    /// <summary>Palette controls reflow by actual available width and keep their touch target at every UI scale.</summary>
    public sealed class LumenProfilePaletteGrid : GridLayoutGroup
    {
        public float MinimumCell = 44;
        public override float minWidth => 0;
        public override float preferredWidth => 0;
        public override float flexibleWidth => 1;
        private void Configure()
        {
            spacing = new Vector2(6,6);
            float width = Mathf.Max(1,rectTransform.rect.width - padding.horizontal);
            int columns = Mathf.Clamp(Mathf.FloorToInt((width + spacing.x) / (MinimumCell + spacing.x)),1,4);
            constraint = Constraint.FixedColumnCount; constraintCount = columns;
            cellSize = new Vector2((width - (columns-1) * spacing.x) / columns,MinimumCell);
        }
        public override void CalculateLayoutInputHorizontal() { Configure(); base.CalculateLayoutInputHorizontal(); }
        public override void CalculateLayoutInputVertical() { Configure(); base.CalculateLayoutInputVertical(); }
        public override void SetLayoutHorizontal() { Configure(); base.SetLayoutHorizontal(); }
        public override void SetLayoutVertical() { Configure(); base.SetLayoutVertical(); }
    }

    /// <summary>Font-independent selection mark shared by every character colour swatch.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class LumenProfileSelectionTick : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect rect = rectTransform.rect;
            Vector2 a = new Vector2(rect.xMin + rect.width * .16f, rect.yMin + rect.height * .48f);
            Vector2 b = new Vector2(rect.xMin + rect.width * .40f, rect.yMin + rect.height * .24f);
            Vector2 c = new Vector2(rect.xMin + rect.width * .85f, rect.yMin + rect.height * .78f);
            AddStroke(mesh, a, b, Mathf.Max(2, rect.width * .12f));
            AddStroke(mesh, b, c, Mathf.Max(2, rect.width * .12f));
        }

        private void AddStroke(VertexHelper mesh, Vector2 from, Vector2 to, float width)
        {
            Vector2 axis = to - from;
            Vector2 normal = new Vector2(-axis.y, axis.x).normalized * width * .5f;
            int first = mesh.currentVertCount;
            mesh.AddVert(from - normal, color, Vector2.zero); mesh.AddVert(from + normal, color, Vector2.zero);
            mesh.AddVert(to + normal, color, Vector2.zero); mesh.AddVert(to - normal, color, Vector2.zero);
            mesh.AddTriangle(first, first + 1, first + 2); mesh.AddTriangle(first, first + 2, first + 3);
        }
    }
}
