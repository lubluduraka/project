using MistAndEcho.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MistAndEcho.Puzzles
{
    // Geometry belongs to the tabletop puzzle only. It never flips the 3D inspector or consumes a photo.
    public sealed class PhotoAlignmentUI : MonoBehaviour
    {
        public Sprite reverse;
        private PhotoAlignmentPuzzle owner;
        private GameObject canvas;
        private TMP_Text title, help, caption;
        private RectTransform post, window;
        private GameObject branch, swallow, front, back;
        private GameObject controls;
        private int frame;
        private static readonly Color32 Ink=new(27,31,36,255), Chalk=new(213,216,220,255), Timber=new(49,47,46,255),
            Memory=new(120,183,178,255), Warm=new(232,155,76,255), Fog=new(126,135,142,255);

        public void Present(PhotoAlignmentPuzzle puzzle)
        {
            owner=puzzle;frame=Time.frameCount;
            if(!canvas)Build();
            canvas.SetActive(true);LocalizationService.LanguageChanged+=Language;
            Refresh();
        }
        private void Language(string language)=>Refresh();
        private static RectTransform Box(Transform root,string label,float x,float y,float w,float h)
        {
            var r=new GameObject(label,typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(root,false);r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);
            r.anchoredPosition=new Vector2(x,y);r.sizeDelta=new Vector2(w,h);return r;
        }
        private static RectTransform Shape(Transform root,string name,float x,float y,float w,float h,Color32 colour,float angle=0)
        {
            var r=Box(root,name,x,y,w,h);r.localRotation=Quaternion.Euler(0,0,angle);
            var image=r.gameObject.AddComponent<Image>();image.color=colour;image.raycastTarget=false;return r;
        }
        private static TMP_Text Text(Transform parent,string name,float x,float y,float width,float height,int px)
        {
            var text=Box(parent,name,x,y,width,height).gameObject.AddComponent<TextMeshProUGUI>();
            text.alignment=TextAlignmentOptions.Center;text.fontSize=px;text.color=Chalk;
            text.enableAutoSizing=true;text.fontSizeMin=17;text.fontSizeMax=px;
            text.raycastTarget=false;return text;
        }
        private static void ButtonFor(Transform parent,string key,float x,int w,UnityEngine.Events.UnityAction action)
        {
            var b=Shape(parent,key,x,0,w,55,Timber).gameObject;
            var image=b.GetComponent<Image>();image.raycastTarget=true;
            var btn=b.AddComponent<Button>();btn.targetGraphic=image;btn.navigation=new Navigation{mode=Navigation.Mode.None};btn.onClick.AddListener(action);
            var label=Text(b.transform,key,0,0,w-8,50,24);label.text=LocalizationService.GetText(key);
        }
        private void Build()
        {
            canvas=new GameObject("Photo alignment",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            canvas.transform.SetParent(transform,false);
            var c=canvas.GetComponent<Canvas>();c.renderMode=RenderMode.ScreenSpaceOverlay;c.sortingOrder=180;
            var scale=canvas.GetComponent<CanvasScaler>();scale.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scale.referenceResolution=new Vector2(960,540);scale.matchWidthOrHeight=.5f;
            var root=canvas.transform;
            Shape(root,"Mat",0,0,2200,1400,new Color32(27,31,36,242)).GetComponent<Image>().raycastTarget=true;
            title=Text(root,"Frame",0,223,780,58,35);
            front=Box(root,"Porch",0,45,520,279).gameObject;
            var r=front.transform;
            Shape(r,"Negative",0,0,514,272,Fog);
            Shape(r,"Chimney",-54,67,17,101,Timber);
            Shape(r,"Chimney cap",-54,117,25,11,Timber);
            Shape(r,"Wall",0,-36,379,135,Chalk);
            Shape(r,"Roof left",-100,56,223,12,Timber,17);
            Shape(r,"Roof right",100,56,223,12,Timber,-17);
            Shape(r,"Eaves",0,22,418,12,Timber);
            Shape(r,"Threshold",0,-103,416,17,Timber);
            Shape(r,"Door",0,-51,62,92,Timber);
            post=Shape(r,"Post",0,8,31,234,Ink);
            window=Shape(r,"Window",0,-23,54,57,Warm);
            Shape(window,"Mullion",0,0,5,57,Timber);Shape(window,"Rail",0,0,54,5,Timber);
            branch=Box(r,"Branch",184,87,56,55).gameObject;
            Shape(branch.transform,"Twig",0,0,64,7,Ink,34);Shape(branch.transform,"Shoot",6,13,31,6,Ink,79);
            swallow=Box(r,"Swallow",184,87,56,55).gameObject;
            Shape(swallow.transform,"Left wing",-15,4,36,8,Ink,-31);
            Shape(swallow.transform,"Right wing",15,4,36,8,Ink,31);
            Shape(swallow.transform,"Tail",1,-12,21,6,Ink,63);
            back=Shape(root,"Reverse",0,40,393,295,Color.white).gameObject;
            back.GetComponent<Image>().sprite=reverse;
            caption=Text(root,"Message",0,-131,902,58,25);caption.color=Memory;
            controls=Box(root,"Controls",0,-191,790,55).gameObject;
            ButtonFor(controls.transform,"ep27.select",-286,239,SwitchFrame);
            ButtonFor(controls.transform,"ep27.flip",0,315,()=>owner.Flip());
            ButtonFor(controls.transform,"ep27.align",286,239,Submit);
            help=Text(root,"Help",0,-245,902,37,22);
        }

        private void SwitchFrame()=>owner.Choose(owner.Selected==PhotoAlignmentPuzzle.Frame.Branch?
            PhotoAlignmentPuzzle.Frame.Swallow:PhotoAlignmentPuzzle.Frame.Branch);
        private void Submit(){if(!owner || !owner.OnTop)return;if(owner.IsSolved)owner.Close();else owner.Align();}
        private void Update()
        {
            if (!owner || !owner.OnTop || frame==Time.frameCount) return;
            var k=Keyboard.current;var g=Gamepad.current;
            if ((k!=null && k.escapeKey.wasPressedThisFrame)||(g!=null && g.buttonEast.wasPressedThisFrame))
            {owner.Close();return;}
            if ((k!=null && (k.leftArrowKey.wasPressedThisFrame||k.rightArrowKey.wasPressedThisFrame))
                || (g!=null && (g.dpad.left.wasPressedThisFrame||g.dpad.right.wasPressedThisFrame))) SwitchFrame();
            if ((k!=null && k.fKey.wasPressedThisFrame)||(g!=null && g.buttonWest.wasPressedThisFrame)) owner.Flip();
            if ((k!=null && k.qKey.wasPressedThisFrame)||(g!=null && g.buttonNorth.wasPressedThisFrame)) owner.Hint();
            if ((k!=null && k.enterKey.wasPressedThisFrame)||(g!=null && g.buttonSouth.wasPressedThisFrame)) Submit();
        }
        public void Refresh()
        {
            if(!canvas || !owner)return;
            bool b=owner.Selected==PhotoAlignmentPuzzle.Frame.Branch, done=owner.IsSolved;
            front.SetActive(!done);back.SetActive(done);controls.SetActive(!done);
            title.text=LocalizationService.GetText(done?"ep27.photo":b?"ep27.branch":"ep27.swallow");
            help.text=LocalizationService.GetText(done?"ep27.back":"ep27.help");
            caption.text=LocalizationService.GetText(owner.Message);
            post.anchoredPosition=new Vector2((b?-136:-54)*(owner.Mirrored?1:-1),8);
            post.parent.Find("Chimney").GetComponent<RectTransform>().anchoredPosition=new Vector2(owner.Mirrored?-54:54,67);
            post.parent.Find("Chimney cap").GetComponent<RectTransform>().anchoredPosition=new Vector2(owner.Mirrored?-54:54,117);
            window.anchoredPosition=new Vector2(owner.Mirrored?94:-94,-23);
            branch.SetActive(b);swallow.SetActive(!b);
            foreach(var text in controls.GetComponentsInChildren<TMP_Text>(true)) text.text=LocalizationService.GetText(text.name);
        }
        public void Hide()
        {
            LocalizationService.LanguageChanged-=Language;
            if(canvas)canvas.SetActive(false);
            owner=null;
        }
        private void OnDisable(){if(owner) owner.Close();Hide();}
    }
}
