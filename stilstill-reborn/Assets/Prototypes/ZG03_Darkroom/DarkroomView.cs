using MistAndEcho.Player;
using UnityEngine;

namespace Veil.Darkroom
{
    [DefaultExecutionOrder(180)]
    public sealed class DarkroomView : MonoBehaviour
    {
        public DarkroomPuzzle puzzle;
        public Texture2D[] prints;
        public Texture2D reference;
        GUIStyle text;
        static readonly Color Ink = new(.11f,.095f,.075f), Paper = new(.88f,.81f,.67f),
            Shade = new(.045f,.05f,.046f,.89f), Gold = new(1,.78f,.48f);
        static readonly string[] Notes = { "Навес. Одна стойка.", "Навес. Две стойки. Скол слева.", "Две стойки. Небо открыто." };

        static void Fill(Rect area, Color color)
        {
            GUI.color = color;
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = Color.white;
        }
        void Line(Rect area, string value, int size, Color color, TextAnchor align = TextAnchor.MiddleCenter)
        {
            text.fontSize = size;
            text.alignment = align;
            text.normal.textColor = color;
            GUI.Label(area, value, text);
        }
        void OnGUI()
        {
            if (puzzle.Crossing || Event.current.type != EventType.Repaint) return;
            text ??= new GUIStyle(GUI.skin.label) { wordWrap = true, padding = new RectOffset() };
            var matrix = GUI.matrix;
            float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
            GUI.matrix = Matrix4x4.TRS(new Vector3(Screen.width*.5f,Screen.height*.5f), Quaternion.identity, Vector3.one * scale);
            var r = puzzle.Roll;
            if (puzzle.Paused || puzzle.Book)
            {
                Fill(new(-Screen.width/scale,-Screen.height/scale,Screen.width*2/scale,Screen.height*2/scale),Shade);
                if (puzzle.Paused)
                {
                    Line(new(-400,-100,800,60),"П Р О Я В О Ч Н А Я     /     Пауза",27,Paper);
                    Line(new(-500,-20,1000,44),"WASD   идти     ·     Мышь   камера     ·     E   действие     ·     Q   Отголосок",19,Paper);
                    Line(new(-500,20,1000,44),"H   подсказка     ·     T   режим Q     ·     F5   сохранить     ·     F9   загрузить",18,Paper);
                    Line(new(-300,94,600,32),"Esc   продолжить",18,Gold);
                }
                else
                {
                    bool done = r.stage == PrintStage.Collected;
                    Fill(new(-406,-299,812,598),Paper);
                    Line(new(-370,-289,740,52),done ? "04    /    Снимок из фотокружка" : "04    /    Листок из фотокружка",26,Ink,TextAnchor.MiddleLeft);
                    if (done || r.remembered)
                        GUI.DrawTexture(new(-361,-227,722,433),done ? prints[puzzle.Backlight ? 3 : 1] : reference);
                    else Line(new(-324,-160,648,290),"«Снимали у озера».\n\nСравни рисунок на стене с негативами на боковом столе. Для печати нужен только красный свет.\n\nВ оправе чего-то не хватает…",23,Ink);
                    Line(new(-375,212,750,72),done ? "Пробел   сменить слой     /     Tab   закрыть" : (r.remembered ? "Две стойки под навесом. На левой скол.     /     " : "") + "Tab   закрыть",19,Ink);
                }
                GUI.matrix = matrix;
                return;
            }
            var point = puzzle.sensor.CurrentTarget as DarkroomPoint;
            string action = point && point.CanInteract() ? "[E]  " + point.GetPromptText() : "";
            if (point && ((point.station == Station.Ring && r.focus == 4 && puzzle.Echo) ||
                (point.station == Station.Tray && r.inspected && puzzle.Echo) ||
                (point.station >= Station.FilmA && point.station <= Station.FilmC && r.negative == DarkroomPuzzle.Number(point.station))))
                action = "";
            string goal = NextStep();
            // Anchor to the actual viewport even on 21:9 screens. The chapter uses a single brass rule.
            float left = 26 - Screen.width / (2 * scale), top = 23 - Screen.height / (2 * scale);
            string note = puzzle.Caption;
            string detail = action.Length > 0 ? action : note;
            if (note.Length > 0 && action.Length > 0 && point.station != Station.Exit) goal = note;
            float height = detail.Length == 0 ? 32 : 58;
            text.fontSize=17;
            float width=Mathf.Max(text.CalcSize(new GUIContent(goal)).x,text.CalcSize(new GUIContent(detail)).x)+28;
            Fill(new(left,top,width,height),new Color(.045f,.05f,.046f,.71f));
            Fill(new(left,top,2,height),Gold);
            Line(new(left+12,top,width-18,32),goal,17,Paper,TextAnchor.MiddleLeft);
            if(detail.Length>0)Line(new(left+12,top+27,width-18,26),detail,15,Gold,TextAnchor.MiddleLeft);
            GUI.matrix=matrix;
        }

        string NextStep()
        {
            var r=puzzle.Roll;
            if(puzzle.Exposing)return "Сохрани Отголосок до щелчка";
            if(r.stage==PrintStage.Collected)return puzzle.ReturnToCamp==null ? "Снимок в блокноте  ·  Tab" : "Снимок в блокноте  ·  Вернись к дверям";
            if(r.stage==PrintStage.Exposed)return "Опусти бумагу в ванночку справа";
            if(r.stage==PrintStage.Developing)return "Дождись проявления снимка";
            if(r.stage==PrintStage.Ready)
            {
                if(r.print!=2)return "Отложи снимок и попробуй другой негатив";
                if(!r.inspected)return puzzle.Echo ? "Рассмотри руку между детьми" : "Посмотри на снимок через Отголосок  ·  Q";
                return puzzle.Echo ? "Отключи Отголосок  ·  Q" : "Забери фотографию";
            }
            if(!r.closed)return "Изучи рисунок на дальней стене слева и погаси лампу";
            if(!r.safeLight)return "Включи красный фонарь справа от рисунка";
            if(r.negative==0)return "Сравни негативы слева с рисунком  ·  Две стойки, скол слева";
            if(!puzzle.Echo)return "У фотоувеличителя включи Отголосок  ·  Q";
            return r.focus==4 ? "Нажми на рамку, не выключая Отголосок" : "Поворачивай кольцо, пока контуры не совпадут";
        }

        // Approach the actual sheet, not a second preview. Turning away or walking immediately releases it.
        float inspection;
        Vector3 eye, subject;
        SimpleFollowCamera follow;
        ThirdPersonMover mover;
        void LateUpdate()
        {
            if(puzzle.Crossing){inspection=0;return;}
            if(!follow)follow=puzzle.film.GetComponent<SimpleFollowCamera>();
            if(!mover)mover=puzzle.sensor.GetComponent<ThirdPersonMover>();
            var at=transform.InverseTransformPoint(mover.transform.position);
            bool still=mover.CurrentHorizontalSpeed<.17f && (!puzzle.sensor.IsApproaching || inspection>.9f);
            bool look=still && Mathf.Abs(Mathf.DeltaAngle(follow.yaw,0))<30 && at.z>1.47f && at.z<2.25f;
            bool tray=look && Mathf.Abs(at.x-3.04f)<.67f && puzzle.wet.activeSelf;
            bool frame=look && at.x>.06f && at.x<1.92f && puzzle.projection.gameObject.activeSelf;
            bool film=still && at.x< -2.54f && Mathf.Abs(Mathf.DeltaAngle(follow.yaw,-90))<30 &&
                puzzle.sensor.CurrentTarget is DarkroomPoint filmPoint && filmPoint.station>=Station.FilmA && filmPoint.station<=Station.FilmC;
            if(film)
            {
                var point=(DarkroomPoint)puzzle.sensor.CurrentTarget;
                subject=transform.TransformPoint(-4.11f,1.35f,point.transform.position.z-transform.position.z);
                eye=subject+new Vector3(.728f,.108f,.333f);
            }
            else if(tray || frame)
            {
                subject=tray?puzzle.bath.transform.position:puzzle.projection.transform.position;
                eye=subject+(tray?new Vector3(.04f,.78f,-.5f):new Vector3(.04f,.47f,-.624f));
            }
            inspection=Mathf.MoveTowards(inspection,tray||frame||film?1:0,Time.deltaTime*2.35f);
            if(inspection<=0)return;
            float t=Mathf.SmoothStep(0,1,inspection);
            var cam=follow.transform;
            cam.SetPositionAndRotation(Vector3.Lerp(cam.position,eye,t),Quaternion.Slerp(cam.rotation,Quaternion.LookRotation(subject-eye),t));
        }
    }
}
