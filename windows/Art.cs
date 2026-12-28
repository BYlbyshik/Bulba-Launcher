using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Globalization;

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
    static void Potato(DrawingContext d)
    {
        var outline=Edge("472C1F",5);
        var skin=new RadialGradientBrush(Color("FFEC9C"),Color("DD782D")){
            GradientOrigin=new(.30,.18),Center=new(.36,.3),RadiusX=.79,RadiusY=.8 };
        skin.GradientStops.Add(new(Color("FFBE4E"),.68));
        Shape(d,"M98 68 Q100 39 88 24",null,Edge("456624",7));
        Shape(d,"M99 48 C57 55 56 24 48 15 Q90 9 99 48 Z",Blend("CAEE77","518E38"),Edge("304623",4));
        Shape(d,"M99 47 C95 12 125 3 154 12 C147 44 131 53 99 47 Z",Blend("DCFF7B","589A38",85),Edge("304623",4));
        Shape(d,"M99 47 Q115 31 130 24 M98 47 Q84 33 73 30",null,Edge("52872E",3));
        Shape(d,"M56 172 Q39 196 70 192 Q79 189 83 178 M128 177 Q146 202 156 185 L150 169",Ink("B96D2D"),outline);
        Shape(d,"M94 45 C139 39 155 63 160 91 C163 108 180 119 177 144 C174 176 145 185 104 185 C44 186 21 161 26 124 C29 104 45 97 49 81 C54 61 67 49 94 45 Z",skin,outline);
        Shape(d,"M44 145 C64 179 143 185 166 144 Q158 176 104 178 Q53 176 44 145",Ink("799A401C"));
        Shape(d,"M64 82 Q70 64 92 59",null,Edge("FFF5BD",6));
        Disk(d,57,94,3,4,"FFF4BE");
        foreach(var (x,y,w) in new[]{(130,72,5),(138,81,3),(53,149,4),(63,156,3),(150,149,5),(157,141,2),(92,164,3)})
            Disk(d,x,y,w,w*.69,"B9C06D25");
        foreach(int x in new[]{78,128}){
            Disk(d,x,111,8,11,"442617");
            Disk(d,x-1,107,3,3,"FFF7C6");
            Disk(d,x==78?62:144,128,12,6,"ACF57953");
        }
        Shape(d,"M94 125 Q103 138 113 124",null,Edge("45251B",4));
        Shape(d,"M38 131 Q32 117 20 117 C-2 119 25 159 43 146 M167 126 Q180 124 181 106 C186 95 198 102 192 119 Q186 140 169 143",
            Blend("FFCC64","EE9337",90),outline);
    }
    static DrawingImage Picture(int w,int h,Action<DrawingContext> draw)
    {
        var group=new DrawingGroup { ClipGeometry=new RectangleGeometry(new Rect(0,0,w,h)) };
        using(var d=group.Open()){ d.DrawRectangle(Brushes.Transparent,null,new Rect(0,0,w,h));draw(d); }
        var result=new DrawingImage(group);result.Freeze();return result;
    }
    internal static readonly DrawingImage Mascot=Picture(200,200,Potato);
    internal static readonly DrawingImage Landscape=Picture(470,270,d=>
    {
        var glow=new RadialGradientBrush(Color("65FBE98C"),Color("00FBE98C"));
        d.DrawEllipse(glow,null,new Point(294,136),174,132);
        d.DrawEllipse(null,Edge("57EFEAA7",1.3),new(287,140),130,129);
        d.DrawEllipse(null,Edge("49EFEAA7",1.4),new(287,140),114,113);
        Shape(d,"M0 238 Q70 154 158 177 C321 227 357 79 470 119 L470 270 L0 270Z",Blend("939F4D","879549"));
        Shape(d,"M25 253 C196 143 269 247 469 158 L470 270 L15 270Z",Ink("607C43"));
        Shape(d,"M0 270 Q62 195 210 219 C370 259 400 151 470 189 L470 270Z",Blend("4C6436","385B38"));
        foreach(var (x,y,s) in new[]{(172,62,.85),(121,134,.64),(395,51,1.1),(418,120,.5),(93,78,.4),(368,18,.4),(66,192,.39)})
            Star(d,x,y,s);
        foreach(var (x,y) in new[]{(129,89),(361,41),(202,42),(422,83),(90,147),(158,158),(401,162),(297,11)})
            Disk(d,x,y,2.4,2.4,"F6E699");
        Disk(d,284,239,99,13,"6120351B");
        d.PushTransform(new TranslateTransform(166,12)); d.PushTransform(new RotateTransform(7,118,120));d.PushTransform(new ScaleTransform(1.2,1.2));
        Potato(d); d.Pop();d.Pop();d.Pop();
        foreach(var (x,y,angle) in new[]{(116,264,16),(420,253,-13),(420,232,4),(92,256,-33)})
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
        using var buffer=new MemoryStream();
        var drawing=new DrawingVisual();
        using(var d=drawing.RenderOpen()) d.DrawImage(Mascot,new Rect(0,0,256,256));
        var bitmap=new RenderTargetBitmap(256,256,96,96,PixelFormats.Pbgra32);
        bitmap.Render(drawing);
        var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bitmap));png.Save(buffer);
        using var writer=new BinaryWriter(File.Create(file));
        writer.Write(new byte[]{0,0,1,0,1,0,0,0,0,0,1,0,32,0});writer.Write((int)buffer.Length);writer.Write(22);writer.Write(buffer.ToArray());
    }
}
