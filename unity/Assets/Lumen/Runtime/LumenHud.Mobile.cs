using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Lumen.Runtime
{
    public sealed partial class LumenHud
    {
        private bool mobileKeyboardEditing;
        private float mobileKeyboardInsetCss, mobileFullHeight, mobileFullWidth;
        private InputField mobileInput;
        private string mobilePage;
        private Vector2 mobileLayoutViewport;
        private bool MobileKeyboardEditing => TouchInterface && mobileKeyboardEditing;

        /// <summary>The same next step leads the menu on touch and desktop.</summary>
        private bool ShowMobileMenu()
        {
            if (!TouchInterface || !CompactViewport) return false;
            Open("Ponuka", game.WildWorldActive ? "DIVOČINA" : "AKADÉMIA"); windowKind=WindowKind.Menu; FeaturePanel="MOBILE-MENU";
            BuildCurrentJourney(body);
            AtlasMenuAction(body, "Príbeh akadémie", ShowAcademyStory, AtlasMark.Gates);
            var exploration = CSSRow(body, MinimumTargetSize, true);
            AtlasMenuAction(exploration,"Mapa",ShowMap,AtlasMark.Compass);
            CompactButton(exploration,"Denník úloh",ShowQuestJournal,Lavender,17);
            var learning = CSSRow(body, MinimumTargetSize, true);
            AtlasMenuAction(learning,"Učebnice a testy",ShowSchoolStudy,AtlasMark.Book);
            AtlasMenuAction(learning,"Herné zóny",ShowActivityZones,AtlasMark.Gates);
            var activities = CSSRow(body, MinimumTargetSize, true);
            AtlasMenuAction(activities,"Preteky",ShowRaceHub,AtlasMark.Race);
            CompactButton(activities,"Hrať spolu",ShowMultiplayer,Lavender,17);
            var social = CSSRow(body, MinimumTargetSize, true);
            AtlasMenuAction(social,"Gestá",ShowEmotes,AtlasMark.Gestures);
            AtlasMenuAction(social,"Obchod",ShowAcademyShop,AtlasMark.Shop);
            CompactButton(body,"Všetky funkcie",()=>ShowMenuGroup(1),Cream,17);
            ApplyViewportLayout(true); return true;
        }

        /// <summary>Polls geometry/focus only; never focuses an input or summons a keyboard.</summary>
        public void RefreshMobileExperience()
        {
            Vector2 viewport=UiViewportSize;
            var selected=EventSystem.current?EventSystem.current.currentSelectedGameObject:null;
            var field=selected?selected.GetComponent<InputField>():null;
            bool focused=TouchInterface&&ModalOpen&&field&&field.transform.IsChildOf(modal.transform)&&field.isFocused;
            if(!focused) {mobileFullHeight=viewport.y;mobileFullWidth=viewport.x;}
            float inset=0;bool keyboard=false;
            if(focused)
            {
                var touch=LumenTouchControls.Instance;
                inset=touch?touch.KeyboardInsetCss:0;
                keyboard=touch&&(touch.VirtualKeyboardVisible||inset>1);
                // Some browsers resize the canvas itself. Detect that shrink without subtracting it twice.
                keyboard|=Mathf.Abs(mobileFullWidth-viewport.x)<2&&mobileFullHeight-viewport.y>80;
#if UNITY_ANDROID || UNITY_IOS
                if(TouchScreenKeyboard.visible)
                {
                    Rect area=TouchScreenKeyboard.area;
                    float overlap=Mathf.Max(0,area.yMax-Mathf.Max(0,Screen.safeArea.yMin));
                    inset=Mathf.Max(inset,overlap*viewport.y/Mathf.Max(1,Screen.height));keyboard=true;
                }
#endif
            }
            inset=keyboard?Mathf.Clamp(inset,0,viewport.y):0;
            bool changed=mobilePage!=FeaturePanel||mobileInput!=field||mobileKeyboardEditing!=keyboard||Mathf.Abs(mobileKeyboardInsetCss-inset)>.5f||(mobileLayoutViewport-viewport).sqrMagnitude>.5f;
            mobileLayoutViewport=viewport;
            mobilePage=FeaturePanel;mobileInput=field;mobileKeyboardEditing=keyboard;mobileKeyboardInsetCss=inset;
            if(!changed)return;
            ApplyViewportLayout(true);
            if(!ModalOpen)return;
            Canvas.ForceUpdateCanvases();if(modalPanel)LayoutRebuilder.ForceRebuildLayoutImmediate(modalPanel);
            RefreshProfileEditor();RefreshChatLayout();
            if(keyboard&&field){Canvas.ForceUpdateCanvases();RevealMobileInput(field);}
        }

        private void ApplyMobileModalLayout(float safeWidth,float safeHeight)
        {
            if(!TouchInterface||!modalPanel)return;
            float unit=1/Mathf.Max(.5f,interfaceScale),height=safeHeight/unit;
            var stack=modalPanel.GetComponent<VerticalLayoutGroup>();
            if(stack){int pad=Mathf.RoundToInt(10*unit);stack.padding=new RectOffset(pad,pad,pad,pad);stack.spacing=6*unit;}
            bool title=windowKind==WindowKind.Title;
            if(title)
            {
                float panelHeight=Mathf.Min(height<420?218:252,height-72);
                Anchor(modalPanel,Vector2.zero,Vector2.zero,new Vector2(12,12)*unit,new Vector2(Mathf.Min(380*unit,safeWidth-24*unit),Mathf.Max(120,panelHeight)*unit));
                if(titleNavigation)
                {
                    float width=safeWidth-24*unit;int columns=width/unit<520?2:4;
                    var grid=titleNavigation.GetComponent<GridLayoutGroup>();if(grid)grid.spacing=Vector2.one*(8*unit);
                    var tabs=titleNavigation.GetComponent<LumenMenuTabLayout>();if(tabs){tabs.MinimumCellHeight=44*unit;tabs.ColumnThreshold=520*unit;}
                    Anchor(titleNavigation,new Vector2(0,1),new Vector2(0,1),new Vector2(12,-12)*unit,new Vector2(width,(44*(4/columns)+8*(4/columns-1))*unit));
                }
            }
            else if (windowKind != WindowKind.Battle)
                Anchor(modalPanel,new Vector2(.5f,.5f),new Vector2(.5f,.5f),Vector2.zero,new Vector2(Mathf.Min((ShortMenuSurface?620:FeaturePanel=="EMOTES"?520:980)*unit,safeWidth-16*unit),Mathf.Min(PageHeightLimit*unit,safeHeight-16*unit)));
            if(FeaturePanel!="PROFILE")
            {
                if(modalKicker)modalKicker.gameObject.SetActive((title || windowKind == WindowKind.Menu) && height >= 420);
                if(modalHeading)MobileLabelSize(modalHeading,title?(height<420?32:43):25,unit);
                if(modalClose)
                {
                    SetWidth(modalClose.GetComponent<RectTransform>(),(FeaturePanel=="PROLOGUE"?92:64)*unit);MobileLabelSize(ButtonText(modalClose),15,unit);
                    var row=modalClose.GetComponentInParent<LumenAdaptiveRow>();if(row){row.KeepHorizontal=true;row.BaseHeight=44*unit;}
                }
            }
        }
        private static void MobileLabelSize(Text text,int css,float unit)
        {text.fontSize=Mathf.Max(10,Mathf.RoundToInt(css*unit));var size=text.GetComponent<LayoutElement>();if(size)size.minHeight=css*unit*1.2f;}
        private static void RevealMobileInput(InputField input)
        {
            var scroll=input.GetComponentInParent<LumenScrollRect>();if(!scroll||!scroll.vertical||!scroll.content||!scroll.viewport)return;
            LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.content);scroll.Rebuild(CanvasUpdate.PostLayout);
            Bounds visible=RectTransformUtility.CalculateRelativeRectTransformBounds(scroll.viewport,input.transform);
            if(visible.min.y>=scroll.viewport.rect.yMin&&visible.max.y<=scroll.viewport.rect.yMax)return;
            Bounds bounds=RectTransformUtility.CalculateRelativeRectTransformBounds(scroll.content,input.transform);
            float hidden=Mathf.Max(0,scroll.content.rect.height-scroll.viewport.rect.height);
            float offset=Mathf.Clamp(scroll.content.rect.yMax-bounds.center.y-scroll.viewport.rect.height*.5f,0,hidden);
            scroll.StopMovement();scroll.verticalNormalizedPosition=hidden>.001f?1-offset/hidden:1;
        }
    }
}
