using System.Windows;
using System.Windows.Media;
using System.Windows.Shapes;
using static Bulba.Art;

namespace Bulba;

sealed partial class StoreWindow
{
    // Icons share a 24-unit view box so the rail stays aligned when collapsed.
    static FrameworkElement Mark(string name, double size=18, string color=Dim)
    {
        string path=name switch{
            "home"=>"M3 10 L12 2.8 21 10 V19 Q21 21 19 21 H15 V14 H9 V21 H5 Q3 21 3 19Z",
            "installed"=>"M3 4H10V11H3Z M14 4H21V11H14Z M3 15H10V22H3Z M14 18L17 21 22 15",
            "refresh"=>"M21 5V11H15 M3 19V13H9 M20.5 10A8.7 8.7 0 0 0 5 6.7 M3.5 14A8.7 8.7 0 0 0 19 17.3",
            "download"=>"M12 3V16 M6 10L12 16 18 10 M3 16V19Q3 21 5 21H19Q21 21 21 19V16",
            "code"=>"M7 6 L1.5 12 7 18 M17 6L22.5 12 17 18 M14 3L10 21",
            "release"=>"M3 4Q3 3 4 3H12L21 12Q22 13 21 14L14 21Q13 22 12 21L3 12Z M9 7.5A1.5 1.5 0 1 1 6 7.5A1.5 1.5 0 1 1 9 7.5",
            "search"=>"M17.5 10.5A7.5 7.5 0 1 1 2.5 10.5A7.5 7.5 0 1 1 17.5 10.5 M15.5 16L21 21.5",
            "clear"=>"M6 6L18 18 M6 18L18 6",
            "arrow"=>"M4 12H20 M14 6L20 12 14 18",
            "external"=>"M5 19L19 5 M6 5H19V18",
            "copy"=>"M9 9H21V21H9Z M5 15H3V3H15V5",
            "folder"=>"M2 5Q2 4 4 4H9L12 7H20Q22 7 22 9V18Q22 20 20 20H4Q2 20 2 18Z",
            "file"=>"M5 2H14L20 8V22H5Z M14 2V8H20 M9 13H16 M9 17H14",
            "windows"=>"M2 4L11 2.8V11H2Z M13 2.6L22 1.3V11H13Z M2 13H11V21.2L2 20Z M13 13H22V22.7L13 21.5Z",
            "android"=>"M1 18A11 10 0 0 1 23 18Z M8.5 13.5A1.15 1.15 0 1 1 6.2 13.5A1.15 1.15 0 1 1 8.5 13.5 M17.8 13.5A1.15 1.15 0 1 1 15.5 13.5A1.15 1.15 0 1 1 17.8 13.5 M7.5 10L4.5 4Q4 3 5.5 3.6L9 9 M16.5 10L19.5 4Q20 3 18.5 3.6L15 9",
            _=>throw new ArgumentOutOfRangeException(nameof(name))
        };
        bool solid=name is "windows" or "android";
        return new System.Windows.Controls.Viewbox{
            Width=size,Height=size,VerticalAlignment=VerticalAlignment.Center,
            Child=new Path{Data=Geometry.Parse(path),Width=24,Height=24,Fill=solid?Ink(color):null,
                Stroke=solid?null:Ink(color),StrokeThickness=1.85,StrokeLineJoin=PenLineJoin.Round,
                StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round}
        };
    }
}
