using UnityEngine;
using UnityEngine.UI;

namespace PCM.UI.Components
{
    // Coordinates are local UI pixels. No imported textures or materials.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class HudInk : MaskableGraphic
    {
        public enum Kind { Face, Heart, Bolt, Gauge, Pause, Radar, Capsule, Weapon, Mic, Wave, Experience, Divider, Fill }
        public Kind kind;
        [Range(0,1)] public float progress = 1;
        public string weapon = "칼";
        public bool paused;
        public Vector2[] contacts = new Vector2[0];
        public readonly float[] levels = new float[33];
        VertexHelper mesh;
        Color32 ink;
        float w,h;

        public void SetProgress(float value)
        {
            progress = Mathf.Clamp01(value);
            SetVerticesDirty();
        }

        void Tri(Vector2 a, Vector2 b, Vector2 c)
        {
            int i=mesh.currentVertCount;
            mesh.AddVert(a,ink,Vector2.zero);
            mesh.AddVert(b,ink,Vector2.zero);
            mesh.AddVert(c,ink,Vector2.zero);
            mesh.AddTriangle(i,i+1,i+2);
        }
        void Line(Vector2 a,Vector2 b,float thickness)
        {
            var n=Vector2.Perpendicular((b-a).normalized)*(.5f*thickness);
            Tri(a+n,b+n,b-n); Tri(a+n,b-n,a-n);
        }
        void Box(float x,float y,float width,float height)
        {
            Line(new Vector2(x-width/2,y),new Vector2(x+width/2,y),height);
        }
        void Arc(float x,float y,float r,float width,float start=0,float end=360)
        {
            Vector2 p=new Vector2(x,y);
            Vector2 Dir(float a)=>new Vector2(Mathf.Cos(a*Mathf.Deg2Rad),Mathf.Sin(a*Mathf.Deg2Rad));
            var last=Dir(start);
            for(int i=1;i<=64;i++)
            {
                var v=Dir(Mathf.Lerp(start,end,i/64f));
                Tri(p+last*r,p+v*r,p+last*(r-width));
                if(width<r)Tri(p+last*(r-width),p+v*r,p+v*(r-width));
                last=v;
            }
        }
        void Dot(float x,float y,float r)=>Arc(x,y,r,r);
        void Pill(float width,float height)
        {
            float r=height/2,d=width/2-r;
            Box(0,0,2*d,height); Dot(-d,0,r); Dot(d,0,r);
        }
        void Grain(float left,float right,float height,float gap)
        {
            ink=new Color(0,0,0,.16f);
            for(float x=left;x+height<right;x+=gap)
                Line(new Vector2(x,-height/2),new Vector2(x+height,height/2),.7f);
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();mesh=vh;ink=color;
            Rect r=rectTransform.rect;w=r.width;h=r.height;
            if(w<=0 || h<=0)return;
            switch(kind)
            {
                case Kind.Face:
                    Color outline = ink;
                    ink = new Color(.07f,.07f,.07f,.88f);
                    Dot(0,0,48);
                    ink = outline;
                    Arc(0,0,48,2);
                    break;
                case Kind.Heart:
                    Dot(-6,5,8);Dot(6,5,8);Tri(new(-13,2),new(13,2),new(0,-14));break;
                case Kind.Bolt:
                    Tri(new(6,16),new(-11,-2),new(1,-2));Tri(new(-6,-16),new(11,2),new(-1,2));break;
                case Kind.Gauge:
                    Pill(w,h);ink=Color.black;Pill(w-6,h-6);break;
                case Kind.Pause:
                    if(paused)Tri(new(-11,16),new(15,0),new(-11,-16));
                    else { Box(0,12,38,5); Box(0,0,38,5); Box(0,-12,38,5); }break;
                case Kind.Radar:
                    float radius=Mathf.Min(w,h)/2;
                    Dot(0,0,radius);ink=Color.white;Arc(0,0,radius,3);
                    Tri(new(0,12),new(-10,-9),new(10,-9));
                    foreach(var p in contacts) { var v=Vector2.ClampMagnitude(p,1)*(radius-9);Dot(v.x,v.y,4); }break;
                case Kind.Fill: Pill(w,h);Grain(-w/2+h/2,w/2-h/2,h-4,6);break;
                case Kind.Capsule:
                    Pill(w,h);Grain(-w/2+h/2,w/2-h/2,h-4,6);ink=color;
                    Tri(new(-21,h/2-1),new(0,h/2+34),new(21,h/2-1));break;
                case Kind.Weapon:
                    Pill(w,h);ink=Color.white;
                    switch(weapon)
                    {
                        case "총": case "기관총":
                            Box(0,9,weapon=="총"?46:64,14);Box(-13,-6,12,22);
                            if(weapon=="기관총")Box(6,-5,9,21);break;
                        case "주먹":
                            Box(0,-5,38,25);for(int i=0;i<4;i++)Box(-15+10*i,11,8,19);break;
                        case "소리지르기":
                            for(int i=0;i<3;i++)Arc(-18,0,14+12*i,5,-42,42);break;
                        case "":break;
                        default:
                            Box(0,-4,7,48);Box(0,-13,26,5);Tri(new(-4,19),new(4,19),new(0,31));break;
                    }break;
                case Kind.Mic:
                    Box(0,9,19,20);Dot(0,19,9.5f);Dot(0,-1,9.5f);
                    Arc(0,-1,18,4,180,360);Box(0,-23,4,10);Box(0,-28,19,4);break;
                case Kind.Wave:
                    for(int i=0;i<levels.Length;i++){
                        float x=(i-16)*w/33;
                        float a=Application.isPlaying?levels[i]:Mathf.Exp(-.025f*(i-16)*(i-16))*(.7f+.3f*Mathf.Cos(i*1.6f));
                        Box(x,6,7,5+a*(h-22));if(i%2==0)Box(x,-h/2+4,2,8);
                    }break;
                case Kind.Experience:
                    Box(0,0,w,h);Grain(-w/2,w/2,h-2,3);break;
                case Kind.Divider: Box(0,0,w,h);break;
            }
            mesh=null;
        }
    }
}


