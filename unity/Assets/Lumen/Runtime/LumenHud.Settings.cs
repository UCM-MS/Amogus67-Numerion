using System;
using UnityEngine;
using UnityEngine.UI;

namespace Lumen.Runtime
{
    public sealed partial class LumenHud
    {
        public void ApplyInterfaceScale(float value)
        { ConfigureInterfaceScale(value); }

        public void ShowSettings() => ShowSettingsSection(0);

        private void ShowSettingsSection(int section)
        {
            Open("Nastavenia", ""); FeaturePanel = "SETTINGS";
            SetModalScrollContext("settings/" + section);
            var options = game.Save.Options;
            var tabs = CSSRow(body, MinimumTargetSize, true);
            string[] sections = { "Zvuk", "Ovládanie", "Hra" };
            for (int i = 0; i < sections.Length; i++)
            {
                int selected = i;
                var tab = CompactButton(tabs, sections[i], () => ShowSettingsSection(selected), i == section ? Selected : Lavender, 16);
                ButtonText(tab).alignment = TextAnchor.MiddleCenter;
            }
            if (section == 0) BuildAudioSettings(options);
            else if (section == 1) BuildControlSettings(options);
            else BuildGameSettings(options);
            ApplyViewportLayout(true);
        }

        private void BuildAudioSettings(GameOptions options)
        {
            OptionSlider("Celková hlasitosť", options.MasterVolume, 0, 1, v => options.MasterVolume = v, v => Mathf.RoundToInt(v * 100) + " %");
            OptionSlider("Hudba", options.MusicVolume, 0, 1, v => options.MusicVolume = v, v => Mathf.RoundToInt(v * 100) + " %");
            OptionSlider("Zvuky prostredia", options.AmbienceVolume, 0, 1, v => options.AmbienceVolume = v, v => Mathf.RoundToInt(v * 100) + " %");
            OptionSlider("Herné efekty", options.EffectsVolume, 0, 1, v => options.EffectsVolume = v, v => Mathf.RoundToInt(v * 100) + " %");
            var samples = CSSRow(body, MinimumTargetSize, true);
            CompactButton(samples, "Otestovať kroky", () => game.Audio?.PreviewTravelSound(), Lavender, 16);
            CompactButton(samples, "Otestovať odmenu", () => game.Audio?.Answer(true), Lavender, 16);
            var guide = SettingsToggle("Hovorené rady Miry", !options.MuteMira);
            guide.onValueChanged.AddListener(v => { options.MuteMira = !v; game.ApplyUserOptions(); });
        }

        private void BuildControlSettings(GameOptions options)
        {
            OptionSlider("Citlivosť kamery · myš a dotyk", options.MouseSensitivity, .4f, 2.5f, v => options.MouseSensitivity = v, v => v.ToString("0.0") + "×");
            OptionSlider("Zorné pole kamery", options.FieldOfView, 50, 85, v => options.FieldOfView = v, v => Mathf.RoundToInt(v) + "°");
            OptionSlider("Veľkosť rozhrania", options.InterfaceScale, .85f, 1.2f, v => options.InterfaceScale = v, v => Mathf.RoundToInt(v * 100) + " %");
            var invert = SettingsToggle("Obrátiť zvislý pohyb kamery", options.InvertCamera); invert.onValueChanged.AddListener(v => { options.InvertCamera = v; game.ApplyUserOptions(); });
            var motion = SettingsToggle("Obmedziť pohyblivé dekorácie", options.ReduceMotion); motion.onValueChanged.AddListener(v => { options.ReduceMotion = v; game.ApplyUserOptions(); });
            var handed = SettingsToggle("Ovládanie pre ľavákov", options.TouchLeftHanded); handed.onValueChanged.AddListener(v => { options.TouchLeftHanded = v; game.ApplyUserOptions(); });
            var sprintToggle = SettingsToggle("Beh prepínať ťuknutím", options.TouchSprintToggle); sprintToggle.onValueChanged.AddListener(v => { options.TouchSprintToggle = v; game.ApplyUserOptions(); });
            CompactButton(body, "Ako hrať", ShowTutorial, Lavender, 16);
        }

        private void BuildGameSettings(GameOptions options)
        {
            var names = SettingsToggle("Zobrazovať mená spoluhráčov", options.ShowNames); names.onValueChanged.AddListener(v => { options.ShowNames = v; game.ApplyUserOptions(); });
            var helper = SettingsToggle("Zobrazovať pomoc peta pri úlohách", options.PetHelp); helper.onValueChanged.AddListener(v => { options.PetHelp = v; game.ApplyUserOptions(); });
            CompactButton(body, "Grafika a výkon", ShowGraphics, Lavender, 16);
            CompactButton(body, "Celá obrazovka / okno", () => Screen.fullScreen = !Screen.fullScreen, Cream, 16);
            CompactButton(body, "Postava a ročník", () => ShowProfile(false), Cream, 16);
            CompactButton(body, "Uložený postup", ShowCloud, Cream, 16);
            CompactButton(body, "Obnoviť nastavenia…", ShowSettingsReset, Cream, 16);
        }

        private void ShowSettingsReset()
        {
            Open("Obnoviť nastavenia?", ""); FeaturePanel = "SETTINGS";
            CompactLabel(body, "Zvuk, kamera a rozhranie sa vrátia na predvolené hodnoty.", 17, Ink);
            CompactButton(body, "Obnoviť nastavenia", () =>
            {
                game.Save.Options = new GameOptions();
                game.ApplyUserOptions();
                ProfileStore.Save(game.Save);
                ShowSettingsSection(2);
            }, Lavender, 16);
            CompactButton(body, "Späť do nastavení", () => ShowSettingsSection(2), Lime, 16);
            ApplyViewportLayout(true);
        }
        private Toggle SettingsToggle(string label,bool value)
        {
            var toggle=CheckBox(body,label,value);
            var text=toggle.transform.parent.GetComponentInChildren<Text>();
            if(text){text.raycastTarget=true;text.gameObject.AddComponent<LumenToggleCaptionTap>().Owner=toggle;}
            return toggle;
        }
        private void OptionSlider(string name, float value, float min, float max, Action<float> changed, Func<float,string> format)
        {
            float unit=TouchInterface?1/interfaceScale:1;
            float hitSize=44/interfaceScale;
            var card = Card(body, Cream); var label = CompactLabel(card, name + " · " + format(value), Mathf.RoundToInt(16*unit), Ink);
            var stack=card.GetComponent<VerticalLayoutGroup>();if(stack){int pad=Mathf.RoundToInt(8*unit);stack.padding=new RectOffset(pad,pad,pad,pad);stack.spacing=4*unit;}
            var track = ImageNode("Slider / " + name, card, Color.clear); SetHeight(track.rectTransform, Mathf.Max(44*unit,MinimumTargetSize));
            var slider = track.gameObject.AddComponent<Slider>(); slider.minValue = min; slider.maxValue = max;
            var rail=ImageNode("Slider rail",track.transform,Lavender);Stretch(rail.rectTransform,new Vector2(0,.5f),new Vector2(1,.5f));rail.rectTransform.offsetMin=new Vector2(22*unit,-2*unit);rail.rectTransform.offsetMax=new Vector2(-22*unit,2*unit);rail.raycastTarget=false;
            var fillArea = new GameObject("Fill area", typeof(RectTransform)).GetComponent<RectTransform>(); fillArea.SetParent(track.transform, false); Stretch(fillArea, new Vector2(0,.5f), new Vector2(1,.5f)); fillArea.offsetMin = new Vector2(22*unit,-2*unit); fillArea.offsetMax = new Vector2(-22*unit,2*unit);
            var fill = ImageNode("Fill", fillArea, Brass); Stretch(fill.rectTransform, Vector2.zero, Vector2.one);fill.raycastTarget=false;slider.fillRect = fill.rectTransform;
            var handleArea = new GameObject("Handle area", typeof(RectTransform)).GetComponent<RectTransform>(); handleArea.SetParent(track.transform, false); Stretch(handleArea, new Vector2(0,.5f), new Vector2(1,.5f)); handleArea.offsetMin = new Vector2(hitSize*.5f,-hitSize*.5f); handleArea.offsetMax = new Vector2(-hitSize*.5f,hitSize*.5f);
            // Slider.UpdateVisuals owns the handle's stretch-Y anchors. A zero Y delta preserves
            // the container's44CSS hit area instead of adding another44CSS to it on every update.
            var handle = ImageNode("Handle", handleArea, Color.clear); handle.rectTransform.sizeDelta = new Vector2(hitSize,0); slider.handleRect = handle.rectTransform;
            var grip=ImageNode("Visible brass grip",handle.transform,Brass);Anchor(grip.rectTransform,new Vector2(.5f,.5f),new Vector2(.5f,.5f),Vector2.zero,new Vector2(12*unit,26*unit));grip.raycastTarget=false;slider.targetGraphic=grip;
            slider.SetValueWithoutNotify(value); slider.onValueChanged.AddListener(v => { changed(v); label.text = name + " · " + format(v); game.ApplyUserOptions(); });
        }
    }
    public sealed class LumenToggleCaptionTap : UnityEngine.MonoBehaviour, UnityEngine.EventSystems.IPointerClickHandler
    {
        public Toggle Owner;
        public void OnPointerClick(UnityEngine.EventSystems.PointerEventData data)
        {if(data.button==UnityEngine.EventSystems.PointerEventData.InputButton.Left&&data.eligibleForClick&&Owner&&Owner.IsActive()&&Owner.IsInteractable())Owner.isOn=!Owner.isOn;}
    }
}
