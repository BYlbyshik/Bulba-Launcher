using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Bulba;

static class Art
{
    internal static Color Color(string hex) => (Color)ColorConverter.ConvertFromString("#"+hex);
    internal static SolidColorBrush Ink(string hex) {var fill=new SolidColorBrush(Color(hex));fill.Freeze();return fill;}
    internal static LinearGradientBrush Blend(string a,string b,double angle=60) => new(Color(a),Color(b),angle);
    static Pen Edge(string color,double size) => new(Ink(color),size){LineJoin=PenLineJoin.Round,StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round};
    static void Shape(DrawingContext d,string path,Brush? fill,Pen? stroke=null) => d.DrawGeometry(fill,stroke,Geometry.Parse(path));
    static void Disk(DrawingContext d,double x,double y,double w,double h,string color) => d.DrawEllipse(Ink(color),null,new(x,y),w,h);
    static void Star(DrawingContext d,double x,double y,double scale,string color="FFF5C9")
    {
        d.PushTransform(new TranslateTransform(x,y));d.PushTransform(new ScaleTransform(scale,scale));
        Shape(d,"M 0 -12 Q 1 -1 10 0 Q 1 1 0 12 Q -1 1 -10 0 Q -1 -1 0 -12 Z",Ink(color));
        d.Pop();d.Pop();
    }
    static void Heart(DrawingContext d,double x,double y,double scale,double angle)
    {
        d.PushTransform(new TranslateTransform(x,y));
        d.PushTransform(new RotateTransform(angle));d.PushTransform(new ScaleTransform(scale,scale));
        Shape(d,"M0 -4 C-11 -22 -31 -4 0 15 C31 -4 11 -22 0 -4Z",Blend("FFA099","FF6678",75),Edge("8A432F",1.3));
        Shape(d,"M-9 -4 Q-8 -7 -6 -6",null,Edge("FFD9C9",2.4));
        d.Pop();d.Pop();d.Pop();
    }
    static void Kitten(DrawingContext d,double x,double y,double scale)
    {
        d.PushTransform(new TranslateTransform(x,y));d.PushTransform(new ScaleTransform(scale,scale));
        var stroke=Edge("502E22",4);
        var fur=Blend("FFFDF0","E3CCAB",90);
        var patch=Ink("BB957E");
        var milk=Ink("FFF1CD");
        Disk(d,83,147,76,10,"51203218");
        Shape(d,"M58 107 C12 148 24 104 15 98 Q4 92 3 107 C2 145 32 156 66 138Z",fur,stroke);
        Shape(d,"M6 110 Q13 115 19 109 L21 117 Q16 123 7 119Z",patch);
        Shape(d,"M16 132 Q22 134 27 127 L35 130 Q28 139 23 138Z",patch);
        Shape(d,"M54 85 Q22 139 62 146 H114 Q145 138 107 83Z",fur,stroke);
        Shape(d,"M53 109 Q77 90 102 109 L107 143 H59Z",milk);
        d.PushTransform(new RotateTransform(5,80,74));
        var head="M30 47 Q25 26 33 8 Q38 1 61 24 Q78 18 98 24 Q122 1 127 10 Q132 20 130 47 C163 105 112 112 80 112 C42 112 1 100 30 47Z";
        Shape(d,head,fur);
        Shape(d,"M36 39 Q34 24 37 16 Q44 18 52 28Z M108 28 Q123 11 123 20 L124 40Z",Ink("F88378"));
        Shape(d,"M62 24 Q69 48 73 23 L77 22 Q83 56 88 22 L93 23 Q95 42 100 24 M24 58 Q56 64 24 69 M22 75 Q46 74 25 83 M136 59 Q107 64 137 70 M137 74 Q113 75 134 82",patch);
        Shape(d,"M27 89 Q43 79 60 81 Q74 79 80 58 Q85 79 100 81 Q120 79 135 89 C124 115 44 122 27 89Z",milk);
        Shape(d,head,null,stroke);
        foreach(int px in new[]{56,104}){
            Disk(d,px==56?44:116,83,10,5,"DFFF9283");
        }
        Shape(d,"M47 68 Q56 78 65 68 M95 68 Q104 78 113 68",null,Edge("503223",4));
        Shape(d,"M68 85 Q75 92 80 83 Q86 92 92 85",null,Edge("552F23",3));
        Shape(d,"M75 77 Q80 74 85 77 Q86 79 80 83 Q73 79 75 77Z",Ink("AC523B"));
        Shape(d,"M41 79 L10 73 M42 86 L12 91 M118 79 L151 72 M118 86 L150 91",null,Edge("683A29",2.5));
        d.Pop();
        foreach(int px in new[]{58,101}){
            d.DrawEllipse(milk,stroke,new Point(px,139),16,10);
            Disk(d,px-4,143,1.4,3,"C68B69");Disk(d,px+4,143,1.4,3,"C68B69");
        }
        d.Pop();d.Pop();
    }
    internal static readonly DrawingImage Purr=Picture(240,175,d=>{
        Kitten(d,28,12,1);Heart(d,176,34,.81,12);Star(d,35,60,.55);Star(d,184,80,.48);
        Shape(d,"M172 150 Q197 162 226 152",null,Edge("DD8296",3));
        d.DrawEllipse(Blend("FFBDA9","D65C82"),Edge("572E35",3),new(177,139),20,20);
        Shape(d,"M157 135 Q181 135 184 121 M157 142 Q182 142 191 126 M161 149 Q184 150 196 132 M176 157 L170 149 M189 153 L182 145",null,Edge("A84563",2));
    });
    internal static readonly DrawingImage PopHeart=Picture(40,40,d=>Heart(d,20,19,1.18,0));
    // The scarf and sprout stay legible in a small taskbar icon.
    static void Potato(DrawingContext d)
    {
        var outline=Edge("583016",4);
        var skin=new RadialGradientBrush(Color("FFF0A3"),Color("CB6523")){
            GradientOrigin=new(.55,.23),Center=new(.51,.28),RadiusX=.63,RadiusY=.72 };
        skin.GradientStops.Add(new(Color("FFBE54"),.61));
        d.PushTransform(new RotateTransform(-7,100,110));
        Shape(d,"M104 58 Q103 32 82 22 M98 46 Q103 31 130 26",null,Edge("536916",8));
        Shape(d,"M91 32 Q64 -5 26 33 Q63 62 91 32Z",Blend("B0DC51","538524"),Edge("3F611D",3));
        Shape(d,"M105 37 Q118 -2 167 15 Q150 52 105 37Z",Blend("D9FC6A","61982A",85),Edge("3F611D",3));
        Shape(d,"M90 26 Q66 8 100 1 Q105 18 90 26Z",Blend("E9F864","86B12A",65),Edge("4B6D18",2));
        Shape(d,"M88 33 Q67 25 43 32 M106 37 Q126 26 148 21",null,Edge("698920",3));
        Shape(d,"M105 44 C153 44 179 82 179 126 Q180 185 104 185 Q21 187 21 128 C21 81 56 41 105 44Z",skin,outline);
        Shape(d,"M125 54 Q154 64 159 84",null,Edge("FFF5BD",5));
        foreach(var (x,y,w) in new[]{(60,65,4),(73,59,3),(46,76,2),(116,64,3),(144,75,2),(35,114,2),(167,115,3)})
            Disk(d,x,y,w,w*.69,"BAA95E1C");
        Shape(d,"M49 89 Q56 80 67 81 M135 81 Q145 80 151 89",null,Edge("552610",5));
        foreach(int x in new[]{66,134}){
            var cheek=x==66?51:149;
            d.DrawEllipse(new RadialGradientBrush(Color("FFFF7965"),Color("00FF7965")),null,new Point(cheek,133),26,14);
            d.DrawEllipse(Ink("FFF8DC"),Edge("532514",2),new Point(x,112),18,20);
            int iris=x==66?x+3:x-3;
            d.DrawEllipse(Blend("300F0A","BA5A13",90),null,new Point(iris,112),15,19);
            Disk(d,iris,109,12,14,"2D100A");
            Disk(d,iris+4,104,5,5,"FFFFFC");
            Disk(d,iris-6,110,2,2,"FFF2DE");
            Disk(d,iris-1,126,3,2,"FFBC55");
        }
        Shape(d,"M87 122 Q100 128 113 122 C113 146 87 146 87 122Z",Ink("6A1C17"),Edge("461C0D",3));
        Shape(d,"M92 134 Q100 129 108 134 Q101 144 92 134Z",Ink("FF8875"));
        var yarn=Blend("E73536","971121",90);
        var seam=Edge("77171C",4);
        Shape(d,"M46 156 Q33 168 5 169 L11 184 Q55 186 64 166Z",yarn,seam);
        Shape(d,"M21 168 L28 184 M34 164 L43 180",null,Edge("FFF0CE",6));
        Shape(d,"M6 169 L1 170 M8 179 L2 181 M10 184 L5 186",null,Edge("B81E21",5));
        Shape(d,"M24 136 Q95 170 176 135 Q191 135 183 158 C161 193 58 200 17 158 Q6 140 24 136Z",yarn,seam);
        Shape(d,"M21 143 Q96 178 179 142 M24 157 Q92 200 177 157",null,Edge("FFE6BE",4));
        foreach(int x in new[]{34,56,78,100,122,144,166}){
            var offset=(x-100)*.29;
            d.PushTransform(new TranslateTransform(x,170-offset*offset*.039));
            d.PushTransform(new RotateTransform(-offset*.98));
            Shape(d,"M0 -7 L7 0 0 7 -7 0Z",Ink("FFF0CE"));
            d.Pop();d.Pop();
        }
        d.Pop();
    }
    static DrawingImage Picture(int w,int h,Action<DrawingContext> draw)
    {
        var group=new DrawingGroup { ClipGeometry=new RectangleGeometry(new Rect(0,0,w,h)) };
        using(var d=group.Open()){ d.DrawRectangle(Brushes.Transparent,null,new Rect(0,0,w,h));draw(d); }
        var result=new DrawingImage(group);result.Freeze();return result;
    }
    internal static readonly DrawingImage Mascot=Picture(200,200,Potato);
    static BitmapSource Friends()
    {
        using var source=typeof(Art).Assembly.GetManifestResourceStream("Friends")!;
        var image=new BitmapImage();
        image.BeginInit();
        image.CacheOption=BitmapCacheOption.OnLoad;
        image.DecodePixelWidth=720;
        image.StreamSource=source;
        image.EndInit();
        image.Freeze();
        return image;
    }
    internal static readonly DrawingImage Landscape=Picture(470,270,d=>
    {
        var glow=new RadialGradientBrush(Color("FFFFDB87"),Color("00FACB52"));
        d.DrawEllipse(glow,null,new Point(303,148),240,188);
        // Keep the decorative lights away from the copy on the left.
        foreach(var (x,y,r) in new[]{(130,100,21),(101,150,9),(414,41,23),(394,23,9),(432,109,32),(192,48,31),(121,205,20),(146,67,10),(367,81,12),(324,249,51),(449,159,9)})
        {
            d.DrawEllipse(new RadialGradientBrush(Color("86FFF5B0"),Color("00FFAE4B")),null,new Point(x,y),r,r);
        }
        Shape(d,"M0 254 C193 142 288 255 479 166 L470 270 L0 270Z",Blend("6F8439","456332"));
        Shape(d,"M0 270 Q62 195 210 219 C370 259 400 151 470 204 L470 270Z",Blend("556C32","38522A"));
        foreach(var (x,y,s) in new[]{(151,57,.76),(102,143,.64),(395,51,1.1),(418,120,.5),(93,78,.4),(368,18,.4),(66,192,.39)})
            Star(d,x,y,s);
        foreach(var (x,y) in new[]{(129,89),(361,41),(202,42),(422,83),(90,147),(158,158),(401,162),(297,11)})
            Disk(d,x,y,2.4,2.4,"F6E699");
        d.DrawEllipse(new RadialGradientBrush(Color("B31D2B0D"),Color("0019290C")),null,new Point(274,247),183,22);
        Heart(d,192,69,.81,-18);Heart(d,398,89,.63,18);
        d.DrawImage(Friends(),new Rect(94,9,366,244));
        foreach(var (x,y,angle) in new[]{(87,264,7),(439,263,-13),(456,246,4),(40,269,-18)})
        {
            d.PushTransform(new TranslateTransform(x,y));d.PushTransform(new RotateTransform(angle));
            Shape(d,"M0 0 Q-34 -11 -34 -44 Q-4 -46 0 0 Q0 -42 25 -63 Q36 -22 0 0 Q23 -41 47 -25 Q36 -7 0 0 Z",Blend("CACE5C","577C32",90));
            d.Pop();d.Pop();
        }
    });
    static readonly Dictionary<string,DrawingImage> icons=new();
    internal static ImageSource Icon(string id)
    {
        if(id=="bulba")return Mascot;
        if(icons.TryGetValue(id,out var icon))return icon;
        return icons[id]=Picture(84,84,d=>{
            var (a,b)=id switch {"orbit"=>("B393FF","5843C5"),"aura"=>("543E86","191730"),"disk"=>("60E4D5","11649D"),"boxes"=>("FFCE71","DE653D"),"sigil"=>("9763C8","8C3A78"),_=>("80ECA1","138960")};
            d.DrawRoundedRectangle(Blend(a,b),Edge("19FFFFFF",1),new Rect(1,1,82,82),24,24);
            var pen=Edge("FFFFFF",4.4);
            switch(id)
            {
                case "orbit":
                    d.PushTransform(new RotateTransform(-30,42,42));
                    d.DrawEllipse(Ink("FFFFFF"),null,new Point(42,42),18,18);
                    d.DrawEllipse(null,Edge("8770E0",6),new(42,38),29,11);
                    d.DrawEllipse(null,Edge("FFFFFF",2.5),new(42,42),33,11);
                    Disk(d,70,37,4,4,"FFFFFF");d.Pop();break;
                case "aura":
                    Shape(d,"M18 61 C26 44 27 19 42 19 C57 19 59 47 66 61 M20 51 Q40 64 65 40",null,
                        new Pen(Blend("84FAFF","FF9BCD"),6){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round});break;
                case "disk":
                    d.DrawEllipse(null,Edge("76FFFFFF",10),new(42,42),23,23);
                    Shape(d,"M42 19 A23 23 0 1 1 19 42",null,Edge("FFFFFF",10));Disk(d,42,42,6,6,"FFFFFF");break;
                case "boxes":
                    Shape(d,"M17 29 L42 16 67 29 67 55 42 69 17 55Z M17 29 L42 43 67 29 M42 43 V69 M30 23 L55 36 V45",null,pen);break;
                default:
                    Shape(d,"M16 57V28L27 22L42 31L57 22L68 28V57L57 64V37L42 46L27 37V64Z",Ink("FFFFFF"));
                    Shape(d,"M36 50L42 54L48 50V59L42 63L36 59Z",Ink("BCFFD0"));break;
            }
        });
    }
    internal static void WriteIcon(string file)
    {
        int[] sizes=[16,20,24,32,40,48,64,96,128,256];
        using var writer=new BinaryWriter(File.Create(file));
        writer.Write((ushort)0);
        writer.Write((ushort)1);
        writer.Write((ushort)sizes.Length);
        int offset=6+16*sizes.Length;
        using var frames=new MemoryStream();
        foreach(int size in sizes){
            var drawing=new DrawingVisual();
            using(var d=drawing.RenderOpen())d.DrawImage(Mascot,new Rect(0,0,size,size));
            var bitmap=new RenderTargetBitmap(size,size,96,96,PixelFormats.Pbgra32);
            bitmap.Render(drawing);
            var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bitmap));
            using var frame=new MemoryStream();
            png.Save(frame);
            byte dimension=(byte)(size%256);
            writer.Write(new byte[]{dimension,dimension,0,0,1,0,32,0});
            writer.Write((int)frame.Length);
            writer.Write(offset+(int)frames.Length);
            frame.WriteTo(frames);
        }
        frames.WriteTo(writer.BaseStream);
    }
}
