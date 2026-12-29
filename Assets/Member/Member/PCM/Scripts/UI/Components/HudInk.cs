using UnityEngine;
using UnityEngine.UI;

namespace PCM.UI.Components
{
    // Coordinates are local UI pixels. No imported textures or materials.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class HudInk : MaskableGraphic
    {
        public const float PixelStep = 4f;

        public enum Kind { Face, Heart, Bolt, Gauge, Pause, Radar, Capsule, Weapon, Mic, Wave, Experience, Divider, Fill, Dash, HealthHearts }
        public Kind kind;
        [Range(0,1)] public float progress = 1;
        public string weapon = "칼";
        public bool paused;
        public Vector2[] contacts = new Vector2[0];
        public readonly float[] levels = new float[33];
        [SerializeField, Min(0)] private int heartSlots = 3;
        [SerializeField, Min(0)] private int filledHearts = 3;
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
        void SteppedBox(float width, float height, float step)
        {
            if (width <= 0f || height <= 0f) return;
            step = Mathf.Min(step, Mathf.Min(width, height) / 6f);
            Box(0f, 0f, width, height - 4f * step);
            for (int side = -1; side <= 1; side += 2)
            {
                Box(0f, side * (height / 2f - 1.5f * step), width - 2f * step, step);
                Box(0f, side * (height / 2f - 0.5f * step), width - 4f * step, step);
            }
        }

        void PixelFrame(float size)
        {
            const float stroke = 2f;
            const float step = PixelStep;
            float radius = size / 2f - stroke / 2f;
            Color32 outline = ink;
            ink = new Color(.07f, .07f, .07f, .88f);
            SteppedBox(size, size, step);
            ink = outline;

            var corner = new[]
            {
                new Vector2(0f, radius), new Vector2(radius - 2f * step, radius),
                new Vector2(radius - 2f * step, radius - step),
                new Vector2(radius - step, radius - step),
                new Vector2(radius - step, radius - 2f * step),
                new Vector2(radius, radius - 2f * step), new Vector2(radius, 0f)
            };
            for (int x = -1; x <= 1; x += 2)
            for (int y = -1; y <= 1; y += 2)
            {
                Vector2 mirror = new Vector2(x, y);
                for (int i = 1; i < corner.Length; i++)
                    Line(Vector2.Scale(corner[i - 1], mirror), Vector2.Scale(corner[i], mirror), stroke);
            }
        }

        static readonly string[] HeartPixels =
        {
            ".##...##.", "####.####", "#########", "#########",
            ".#######.", "..#####..", "...###...", "....#...."
        };

        void PixelHeart()
        {
            float pixel = Mathf.Min(PixelStep, Mathf.Min(w / 9f, h / 8f));
            for (int row = 0; row < HeartPixels.Length; row++)
            for (int column = 0; column < HeartPixels[row].Length; column++)
                if (HeartPixels[row][column] == '#')
                    Box((column - 4f) * pixel, (3.5f - row) * pixel, pixel, pixel);
        }
        public void SetHearts(int current, int maximum)
        {
            maximum = Mathf.Max(0, maximum);
            current = Mathf.Clamp(current, 0, maximum);
            if (filledHearts == current && heartSlots == maximum) return;
            filledHearts = current;
            heartSlots = maximum;
            SetVerticesDirty();
        }

        void DrawHealthHearts()
        {
            if (heartSlots <= 0) return;
            int columns = Mathf.Min(heartSlots, 10);
            int rows = (heartSlots + columns - 1) / columns;
            float pixel = Mathf.Min(PixelStep, w / (columns * 11f));
            float xStart = -w / 2f + 5.5f * pixel;
            float yStart = (rows - 1) * 5f * pixel;
            for (int slot = 0; slot < heartSlots; slot++)
            {
                float x = xStart + (slot % columns) * 11f * pixel;
                float y = yStart - (slot / columns) * 10f * pixel;
                if (slot < filledHearts)
                {
                    ink = color;
                    DrawHeartRuns(x, y, pixel, 0f);
                    continue;
                }

                ink = new Color32(150, 150, 150, 255);
                DrawHeartRuns(x, y, pixel, pixel * .18f);
                ink = new Color32(15, 15, 15, 255);
                DrawHeartRuns(x, y, pixel, 0f);
            }
        }

        void DrawHeartRuns(float x, float y, float pixel, float padding)
        {
            for (int row = 0; row < HeartPixels.Length; row++)
            {
                string pixels = HeartPixels[row];
                for (int column = 0; column < pixels.Length; column++)
                {
                    if (pixels[column] != '#') continue;
                    int start = column;
                    while (column + 1 < pixels.Length && pixels[column + 1] == '#') column++;
                    float center = (start + column) * .5f - 4f;
                    Box(x + center * pixel, y + (3.5f - row) * pixel,
                        (column - start + 1) * pixel + padding * 2f, pixel + padding * 2f);
                }
            }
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
                    PixelFrame(Mathf.Min(96f, Mathf.Min(w, h)));
                    break;
                case Kind.Dash:
                    PixelFrame(Mathf.Min(w, h));
                    break;
                case Kind.HealthHearts:
                    DrawHealthHearts();break;
                case Kind.Heart:
                    PixelHeart();break;
                case Kind.Bolt:
                    Tri(new(6,16),new(-11,-2),new(1,-2));Tri(new(-6,-16),new(11,2),new(-1,2));break;
                case Kind.Gauge:
                    SteppedBox(w,h,PixelStep);ink=Color.black;SteppedBox(w-6,h-6,3f);break;
                case Kind.Pause:
                    Color glyph = ink;
                    SteppedBox(w, h, PixelStep);
                    ink = new Color32(20, 20, 20, 255);
                    SteppedBox(w - 4f, h - 4f, PixelStep);
                    ink = glyph;
                    if (paused)
                    {
                        for (int row = -2; row <= 2; row++)
                        {
                            float width = (5 - 2 * Mathf.Abs(row)) * PixelStep;
                            Box(-8f + width / 2f, row * PixelStep, width, PixelStep);
                        }
                    }
                    else
                    {
                        for (int row = -1; row <= 1; row++)
                            Box(0f, row * PixelStep * 3f, PixelStep * 8f, PixelStep);
                    }
                    break;

                case Kind.Radar:
                    float radius=Mathf.Min(w,h)/2;
                    Dot(0,0,radius);ink=Color.white;Arc(0,0,radius,3);
                    Tri(new(0,12),new(-10,-9),new(10,-9));
                    foreach(var p in contacts) { var v=Vector2.ClampMagnitude(p,1)*(radius-9);Dot(v.x,v.y,4); }break;
                case Kind.Fill: SteppedBox(w,h,PixelStep);break;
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


